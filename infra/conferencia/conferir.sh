#!/bin/sh
# Conferência independente: refaz os totais a partir do razão, só com lançamentos ativos, e compara com o
# Consolidado, dia a dia. Não usa nenhum código dos serviços. Saldo final igual não basta (RNF-004).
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
if [ "$lacunas" = 0 ] && [ "$registros" = "$sequencia" ] && diff /tmp/razao /tmp/projecao; then
  echo "OK: nenhuma diferença."
else
  echo "FALHOU: há diferenças entre o razão (<) e a projeção (>)."
  exit 1
fi
