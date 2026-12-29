#!/bin/sh
# Executa um roteiro de carga e guarda cada operação confirmada em /confirmacoes, para a conferência independente.
# Uso: executar.sh pico.js | registro.js
set -u
ARQUIVO=/confirmacoes/$(date +%s)-$1
export ARQUIVO
codigo=0
k6 run --quiet --log-format raw --log-output "file=$ARQUIVO.log" "/carga/$1" || codigo=$?
# O que não é anotação é aviso ou erro do teste, e precisa aparecer. Mensagens iguais são agrupadas.
grep -vE '^(CONFIRMADA|MEDIDA),' "$ARQUIVO.log" | sort | uniq -c | sort -rn | head -30 >&2
exit $codigo
