#!/usr/bin/env bash
# Queda e recuperação do Consolidado, com os contêineres reais.
#
# 1. Mata o serviço e o banco do Consolidado (SIGKILL, sem encerramento ordenado).
# 2. Registra, estorna e consulta lançamentos. Nenhuma falha é aceita (RNF-001, CA-005).
# 3. Religa e mede o tempo até alcançar o razão, com novos registros chegando.
# 4. Confere cada operação confirmada, os totais e os saldos a partir do razão (CA-006).
#
# Uma falha na carga não interrompe o ensaio: o Consolidado é religado e conferido, e o código de saída acusa a falha.
#
# Uso: infra/ensaios/queda.sh            6.000 operações em 1 minuto
#      TAXA=10 SEGUNDOS=600 infra/ensaios/queda.sh     a condição da meta: 10 minutos parado
set -euo pipefail
cd "$(dirname "$0")/../.."
COMPOSE=${COMPOSE:-docker compose}
TAXA=${TAXA:-100} SEGUNDOS=${SEGUNDOS:-60}

situacao() {
  local credencial
  credencial=$(curl -sf localhost:8080/realms/cash-flow/protocol/openid-connect/token -d grant_type=client_credentials \
    -d client_id=operacao -d client_secret=segredo-local-operacao | sed 's/.*"access_token":"\([^"]*\)".*/\1/')
  curl -sf -H "Authorization: Bearer $credencial" localhost:5002/interno/v1/consolidacao
}
campo() { sed "s/.*\"$1\":\"\{0,1\}\([^,\"}]*\).*/\1/"; }
k6() { $COMPOSE --profile teste run --rm -T -e TAXA="$1" -e SEGUNDOS="$2" carga registro.js; }

falhou=0
antes=$(situacao | campo posicaoProcessada)
echo "== Matando consolidado-api e consolidado-db na posição $antes"
$COMPOSE kill consolidado-api consolidado-db 2>/dev/null

echo "== Lançamentos em uso, com o Consolidado parado"
k6 "$TAXA" "$SEGUNDOS" || falhou=1

echo "== Religando, com 10 registros por segundo chegando"
k6 10 30 & registros=$!
sleep 3
inicio=$(date +%s%3N)
momento=$(date -u +%Y-%m-%dT%H:%M:%S)
$COMPOSE start consolidado-db consolidado-api 2>/dev/null
while :; do
  atual=$(situacao 2>/dev/null || true)
  sincronizada=$(echo "$atual" | campo ultimaSincronizacao)
  # Alcançou quando uma leitura feita depois da volta chegou ao limite seguro.
  [[ -n "$atual" && "$sincronizada" > "$momento" ]] && break
  (( $(date +%s%3N) - inicio < 300000 )) || { echo "FALHOU: não recuperou em 5 minutos. $atual"; exit 1; }
  sleep 0.2
done
echo "Recuperado em $(( $(date +%s%3N) - inicio )) ms após o comando de volta. $(( $(echo "$atual" | campo posicaoProcessada) - antes )) movimentos consolidados."
wait $registros || falhou=1

echo "== Conferência independente"
$COMPOSE --profile teste run --rm -T conferencia || falhou=1
exit $falhou
