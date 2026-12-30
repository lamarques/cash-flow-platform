#!/bin/sh
# Conferência independente. Não usa nenhum código dos serviços. Saldo final igual não basta (RNF-004).
#
# 1. Procura no razão cada operação que a carga recebeu como confirmada, pelo identificador, e compara os dados.
# 2. Refaz os totais a partir do razão, só com lançamentos ativos, e compara com o Consolidado, dia a dia.
#
# A segunda sozinha não veria um lançamento confirmado que sumiu dos dois lados, nem dados trocados entre lançamentos.
set -eu

razao()  { PGPASSWORD=$SENHA_LANCAMENTOS psql -h lancamentos-db -U postgres -d lancamentos -XqAt -F ' ' -v ON_ERROR_STOP=1 -c "$1"; }
projecao() { PGPASSWORD=$SENHA_CONSOLIDADO psql -h consolidado-db -U postgres -d consolidado -XqAt -F ' ' -v ON_ERROR_STOP=1 -c "$1"; }

# A comparação só vale com a escrita parada e a projeção em dia.
espera=0
while [ "$(razao 'select ultima from controle_sequencia')" != "$(projecao 'select posicao from controle_projecao')" ]; do
  espera=$((espera + 1))
  [ $espera -le 60 ] || { echo "FALHOU: a projeção não alcançou o razão em 60 s, ou ainda há registros chegando."; exit 1; }
  sleep 1
done

falhou=0

# ---------- 1. Operações confirmadas ----------
# "docker compose down -v" sem o perfil de teste apaga os bancos e deixa as anotações. As de um banco que já não existe
# não valem para este. O nome do arquivo começa pelo horário, e o identificador do PostgreSQL traz o da criação do banco.
criado=$(razao "select system_identifier >> 32 from pg_control_system()")
: > /tmp/confirmadas
esperadas=0 sem_confirmacao=0 interrompidas=0 anteriores=0
for log in /confirmacoes/*.log; do
  [ -e "$log" ] || continue
  momento=$(basename "$log"); momento=${momento%%-*}
  if [ "$momento" -lt "$criado" ]; then anteriores=$((anteriores + 1)); continue; fi
  grep '^CONFIRMADA,' "$log" >> /tmp/confirmadas || true
  if [ -e "${log%.log}.total" ]; then
    read -r c s < "${log%.log}.total"
    esperadas=$((esperadas + c)) sem_confirmacao=$((sem_confirmacao + s))
  else
    interrompidas=$((interrompidas + 1))
  fi
done

anotadas=$(wc -l < /tmp/confirmadas)
[ $anteriores = 0 ] || echo "AVISO: $anteriores execução(ões) de carga anterior(es) à criação deste banco, fora da comparação."

if [ "$anotadas" = 0 ] && [ "$esperadas" = 0 ]; then
  echo "Operações confirmadas: nenhuma carga foi executada, nada a comparar por identificador."
else
  razao_script() { PGPASSWORD=$SENHA_LANCAMENTOS psql -h lancamentos-db -U postgres -d lancamentos -XqAt -F ' ' -v ON_ERROR_STOP=1; }
  razao_script > /tmp/comparacao <<'SQL'
create temp table confirmada (marca text, comerciante text, chave text, id uuid, tipo text, valor numeric, data date,
                              descricao text, estorno_de uuid, registrado_em timestamptz);
\copy confirmada from '/tmp/confirmadas' csv
-- O reenvio da massa fixa confirma de novo o mesmo lançamento. Por isso, operações distintas.
create temp table situacao as
  select distinct c.*, case
    when l.id is null then 'AUSENTE'
    when (l.comerciante_id, l.chave_operacao, l.tipo, l.valor, l.data_efetiva, l.descricao, l.estorno_de, l.registrado_em)
         is distinct from (c.comerciante, c.chave, c.tipo, c.valor, c.data, c.descricao, c.estorno_de, c.registrado_em) then 'DIVERGENTE'
    else 'IGUAL' end resultado
  from confirmada c left join lancamento l on l.id = c.id;
select count(distinct id), count(*) filter (where resultado = 'AUSENTE'), count(*) filter (where resultado = 'DIVERGENTE'),
       -- Registros dos comerciantes da carga que nenhuma confirmação explica.
       (select count(*) from lancamento l where comerciante_id in (select comerciante from confirmada)
          and not exists (select from confirmada c where c.id = l.id))
from situacao;
select resultado, comerciante, chave, id from situacao where resultado <> 'IGUAL' order by 1, 2, 3 limit 20;
SQL
  read -r distintas ausentes divergentes inexplicados < /tmp/comparacao
  echo "Operações confirmadas: $anotadas confirmações, de $distintas lançamentos distintos."
  echo "  Ausentes no razão: $ausentes. Com dados diferentes: $divergentes. No razão sem confirmação: $inexplicados."
  sed 1d /tmp/comparacao
  [ "$ausentes" = 0 ] && [ "$divergentes" = 0 ] || falhou=1
  # Uma escrita sem resposta pode ter sido gravada. Além dessas, nenhum registro a mais é aceitável.
  [ "$inexplicados" -le "$sem_confirmacao" ] || [ $interrompidas -gt 0 ] || falhou=1
  [ $interrompidas = 0 ] || echo "  AVISO: $interrompidas execução(ões) de carga interrompida(s). Registros sem confirmação não puderam ser julgados."
  if [ "$anotadas" -lt "$esperadas" ]; then
    echo "  FALHOU: a carga contou $esperadas confirmações, e só $anotadas foram anotadas."
    falhou=1
  fi
fi

# ---------- 2. Totais e saldos ----------
colunas="comerciante_id, dia, trim_scale(creditos), trim_scale(debitos), trim_scale(creditos - debitos),
  trim_scale(sum(creditos - debitos) over (partition by comerciante_id order by dia))"
razao "with ativos as (
         select comerciante_id, data_efetiva dia,
                coalesce(sum(valor) filter (where tipo = 'CREDITO'), 0) creditos,
                coalesce(sum(valor) filter (where tipo = 'DEBITO'), 0) debitos
         from lancamento l
         where estorno_de is null and not exists (select from lancamento e where e.estorno_de = l.id)
         group by 1, 2)
       select $colunas from ativos order by comerciante_id collate \"C\", dia" > /tmp/razao
projecao "select $colunas from total_diario where creditos <> 0 or debitos <> 0 order by comerciante_id collate \"C\", dia" > /tmp/projecao

lacunas=$(razao "select count(*) from (select sequencia, row_number() over (order by sequencia) n from lancamento) s where sequencia <> n")
registros=$(razao "select count(*) from lancamento")
estornos=$(razao "select count(*) from lancamento where estorno_de is not null")
sequencia=$(razao "select ultima from controle_sequencia")

echo "Razão: $registros registros, dos quais $estornos estornos. Lacunas na sequência: $lacunas."
echo "Comparação de créditos, débitos, resultado e saldo acumulado em $(wc -l < /tmp/razao) dias com movimento."
[ "$lacunas" = 0 ] && [ "$registros" = "$sequencia" ] || falhou=1
diff /tmp/razao /tmp/projecao || { echo "Há diferenças entre o razão (<) e a projeção (>)."; falhou=1; }
if [ $falhou = 0 ]; then echo "OK: nenhuma diferença."; else echo "FALHOU: veja as diferenças acima."; fi
exit $falhou
