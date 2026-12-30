#!/bin/sh
# Experimentos E4 e E5. Uso: sh desempenho.sh <container-postgres>
# Mede só o banco. Não comprova as metas da solução.
set -eu
C=$1
cd "$(dirname "$0")"
docker exec "$C" sh -c 'rm -rf /tmp/exp && mkdir -p /tmp/exp'
docker cp . "$C":/tmp/exp >/dev/null
sql() { docker exec "$C" psql -U postgres -q -v ON_ERROR_STOP=1 "$@"; }
taxa() { # arquivo, conexões: vazão máxima
  docker exec "$C" pgbench -U postgres -n -f "/tmp/exp/$1" -c "$2" -j 2 -T 8 postgres |
    awk -v n="$1 conexoes=$2" '/latency average/{l=$4} /^tps/{printf "%-40s %6.0f/s  media %.1f ms\n", n, $3, l}'
}
lat() { # arquivo, taxa por segundo: percentis
  docker exec "$C" sh -c "cd /tmp/exp && rm -f L.* && pgbench -U postgres -n -f $1 -c 8 -j 2 -R $2 -T 20 -l --log-prefix=L postgres >/dev/null &&
    cat L.* | awk '{print \$3/1000}' | sort -n" |
    awk -v n="$1 a $2/s" '{a[NR]=$1} END{printf "%-30s n=%d p50=%.1f p95=%.1f max=%.1f ms\n", n, NR, a[int(NR*.5)], a[int(NR*.95)], a[NR]}'
}
sql -c 'show server_version' -At | sed 's/^/PostgreSQL /'
echo "E4. Custo da sequência controlada (commit síncrono)"
sql -f /tmp/exp/esquema.sql -c 'create sequence lanc.seq_comum' 2>/dev/null
for n in 1 8 32; do taxa registro_seq.sql $n; done
sql -f /tmp/exp/esquema.sql -c 'create sequence lanc.seq_comum' 2>/dev/null
for n in 1 8 32; do taxa registro_comum.sql $n; done
echo "E5. Saldo acumulado: A soma o razão, B guarda o acumulado, C soma os totais por dia"
sql -f /tmp/exp/saldo_massa.sql 2>/dev/null
lat saldo_a_razao.sql 50
lat saldo_c_dias.sql 50
lat saldo_c_dias.sql 100
lat retro_b_acumulado.sql 10
lat retro_c_dias.sql 10
