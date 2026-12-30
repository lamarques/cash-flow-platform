"""Experimentos E1 a E3: ordem, integridade, falhas e concorrência da integração.

Uso: python integridade.py "host=localhost port=5544 user=postgres password=exp"
O banco apontado é apagado e recriado pelos experimentos. Use um banco descartável.
"""
import datetime as dt
import pathlib
import random
import sys
import threading
import time
from decimal import Decimal

import psycopg
from psycopg import errors

DSN = sys.argv[1]
SEMENTE = 20261228
PAGINA = 500
SQL = (pathlib.Path(__file__).parent / "esquema.sql").read_text(encoding="utf-8")
DIA0 = dt.date(2026, 12, 1)
falhas = []


def confere(nome, ok, detalhe=""):
    print(f"  [{'ok' if ok else 'FALHOU'}] {nome}{': ' + str(detalhe) if detalhe != '' else ''}")
    if not ok:
        falhas.append(nome)


def conecta(**kw):
    return psycopg.connect(DSN, **kw)


def recria():
    with conecta(autocommit=True) as c:
        c.execute(SQL)


# ---------- escrita: a sequência é obtida e gravada na mesma instrução ----------
INSERE = """
with s as (update lanc.controle_sequencia set ultima = ultima + 1 where id = 1 returning ultima)
insert into lanc.lancamento (sequencia, comerciante_id, tipo, valor, data_efetiva, estorno_de, chave_operacao)
select ultima, %s, %s, %s, %s, %s, %s from s returning id, sequencia"""


def registra(c, comerciante, tipo, valor, dia, chave, estorno_de=None):
    return c.execute(INSERE, (comerciante, tipo, valor, dia, estorno_de, chave)).fetchone()


# ---------- leitura e aplicação ----------
def le_pagina(c, depois_de, limite):
    """Limite seguro e movimentos vêm da mesma instrução, portanto da mesma visão dos dados."""
    linhas = c.execute(
        """select s.ultima, now(), m.sequencia, m.comerciante_id, m.tipo, m.valor,
                  m.data_efetiva, m.estorno_de is not null
           from lanc.controle_sequencia s
           left join lateral (select * from lanc.lancamento where sequencia > %s
                              order by sequencia limit %s) m on true
           order by m.sequencia""", (depois_de, limite)).fetchall()
    return linhas[0][0], linhas[0][1], [l[2:] for l in linhas if l[2] is not None]


def aplica(c, posicao, movimentos, limite_seguro, lido_em, falha=None):
    """Aplica uma página. Retorna False se outro consumidor já avançou o cursor."""
    esperado = posicao
    for m in movimentos:
        esperado += 1
        if m[0] != esperado:
            raise RuntimeError(f"lacuna: esperado {esperado}, recebido {m[0]}")
    nova = posicao + len(movimentos)
    with c.transaction():
        n = c.execute(
            """update cons.controle_projecao
               set posicao = %s, ultima_sincronizacao = case when %s then %s else ultima_sincronizacao end
               where id = 1 and posicao = %s""",
            (nova, nova == limite_seguro, lido_em, posicao)).rowcount
        if n == 0:
            return False
        soma = {}
        for _, com, tipo, valor, dia, estorno in movimentos:
            t = soma.setdefault((com, dia), [Decimal(0), Decimal(0)])
            if estorno:  # retira o valor do lado do original, que é o oposto do tipo do estorno
                t[1 if tipo == "CREDITO" else 0] -= valor
            else:
                t[0 if tipo == "CREDITO" else 1] += valor
        for (com, dia), (cr, db) in sorted(soma.items()):
            c.execute("insert into cons.total_diario values (%s, %s, 0, 0) on conflict do nothing", (com, dia))
            c.execute("""update cons.total_diario set creditos = creditos + %s, debitos = debitos + %s
                         where comerciante_id = %s and dia = %s""", (cr, db, com, dia))
        if falha == "antes":
            raise ConnectionError("queda simulada antes do commit")
    if falha == "depois":
        raise ConnectionError("queda simulada depois do commit")
    return True


def posicao(c):
    return c.execute("select posicao from cons.controle_projecao").fetchone()[0]


def diferencas(c):
    """Compara a projeção com um recálculo independente, só com os lançamentos ativos."""
    return c.execute(
        """with ativo as (
             select l.* from lanc.lancamento l
             where l.estorno_de is null
               and not exists (select 1 from lanc.lancamento e where e.estorno_de = l.id)),
           esperado as (
             select comerciante_id, data_efetiva dia,
                    coalesce(sum(valor) filter (where tipo = 'CREDITO'), 0) creditos,
                    coalesce(sum(valor) filter (where tipo = 'DEBITO'), 0) debitos
             from ativo group by 1, 2)
           select count(*) from esperado e full join cons.total_diario t using (comerciante_id, dia)
           where coalesce(e.creditos, 0) <> coalesce(t.creditos, 0)
              or coalesce(e.debitos, 0) <> coalesce(t.debitos, 0)""").fetchone()[0]


# ---------- E1 ----------
def e1():
    print("E1. Ordem de confirmação")
    with conecta(autocommit=True) as a:
        a.execute("drop table if exists ingenua; create table ingenua (pos bigint generated always as identity, v int)")
        t1, t2 = conecta(), conecta()
        t1.execute("insert into ingenua (v) values (1)")   # recebe pos 1, ainda sem commit
        t2.execute("insert into ingenua (v) values (2)")
        t2.commit()                                         # pos 2 confirma primeiro
        cursor = a.execute("select max(pos) from ingenua").fetchone()[0]
        t1.commit()
        lidos = a.execute("select count(*) from ingenua where pos > %s", (cursor,)).fetchone()[0]
        confere("controle: a sequência comum perde o registro atrasado", cursor == 2 and lidos == 0)
        a.execute("drop table ingenua")
        t1.close(); t2.close()

        recria()
        t1, t2 = conecta(), conecta()
        registra(t1, "a", "CREDITO", 10, DIA0, "k1")        # obtém 1 e segura a trava
        t2.execute("set lock_timeout = '300ms'")
        try:
            registra(t2, "b", "CREDITO", 10, DIA0, "k2")
            esperou = False
        except errors.LockNotAvailable:
            esperou = True
        t2.rollback()
        confere("com a sequência controlada, o segundo registro espera o primeiro", esperou)
        confere("o leitor não vê o registro ainda não confirmado", le_pagina(a, 0, 10)[0] == 0)
        t1.rollback()                                       # o primeiro desiste
        _, seq = registra(t2, "b", "CREDITO", 10, DIA0, "k2")
        t2.commit()
        confere("desistência não deixa lacuna", seq == 1, f"sequência {seq}")
        t1.close(); t2.close()


# ---------- E2 ----------
def e2(segundos=30, escritores=8):
    print("E2. Escrita concorrente, dois consumidores e quedas simuladas")
    recria()
    parar, ritmo_normal = threading.Event(), threading.Event()
    trava = threading.Lock()
    cont = dict(confirmados=0, reenvios=0, estornos_recusados=0, desistencias=0,
                antes=0, depois=0, descartadas=0, paginas=0)
    originais, erros = [], []

    def soma(k, n=1):
        with trava:
            cont[k] += n

    def escreve(i):
        r = random.Random(SEMENTE + i)
        try:
            with conecta() as c:
                n = 0
                while not parar.is_set():
                    n += 1
                    if ritmo_normal.is_set():               # ~100 por segundo no total
                        time.sleep(escritores / 100)
                    com, chave = f"c{r.randrange(5)}", f"{i}-{n}"
                    if originais and r.random() < 0.25:     # estorno, às vezes disputado
                        with trava:
                            o = r.choice(originais[-60:])
                        try:
                            registra(c, o[1], "DEBITO" if o[2] == "CREDITO" else "CREDITO", o[3], o[4], chave, o[0])
                            c.commit(); soma("confirmados")
                        except errors.UniqueViolation:
                            c.rollback(); soma("estornos_recusados")
                        continue
                    dados = (com, r.choice(["CREDITO", "DEBITO"]), Decimal(r.randrange(1, 100000)) / 100,
                             DIA0 + dt.timedelta(days=r.randrange(28)))
                    id_, _ = registra(c, *dados, chave)
                    if r.random() < 0.05:
                        c.rollback(); soma("desistencias"); continue
                    c.commit(); soma("confirmados")
                    with trava:
                        originais.append((id_, *dados))
                    if r.random() < 0.1:                    # reenvio da mesma operação
                        try:
                            registra(c, *dados, chave); c.commit()
                            erros.append("reenvio duplicou")
                        except errors.UniqueViolation:
                            c.rollback(); soma("reenvios")
                    time.sleep(r.random() / 100)
        except Exception as e:
            erros.append(repr(e))

    def consome(i, fim):
        r = random.Random(SEMENTE + 100 + i)
        while not fim.is_set():
            try:                                            # cada queda reinicia o consumidor do zero
                with conecta(autocommit=True) as c:
                    while not fim.is_set():
                        p = posicao(c)
                        lim, em, movs = le_pagina(c, p, PAGINA)
                        x = r.random()
                        falha = "antes" if x < 0.1 else "depois" if x < 0.2 else None
                        if movs:
                            time.sleep(0.02)                # amplia a chance de disputa entre os dois
                        try:
                            if aplica(c, p, movs, lim, em, falha if movs else None):
                                soma("paginas")
                            else:
                                soma("descartadas")
                        except ConnectionError:
                            soma(falha); raise
                        if not movs:
                            time.sleep(0.05)
            except ConnectionError:
                continue
            except Exception as e:
                erros.append(repr(e)); return

    ts = [threading.Thread(target=escreve, args=(i,)) for i in range(escritores)]
    [t.start() for t in ts]
    time.sleep(segundos / 3)                                # o consolidado começa atrasado
    ritmo_normal.set()
    with conecta(autocommit=True) as c:
        atraso = le_pagina(c, 0, 1)[0]
        fim = threading.Event()
        cs = [threading.Thread(target=consome, args=(i, fim)) for i in range(2)]
        inicio, base = time.monotonic(), cont["confirmados"]
        [t.start() for t in cs]
        alcancou = None
        while time.monotonic() - inicio < segundos * 2 / 3:
            time.sleep(0.02)
            if alcancou is None:
                lim = le_pagina(c, 0, 1)[0]
                if posicao(c) >= lim - 5:
                    alcancou = time.monotonic() - inicio
        ritmo = (cont["confirmados"] - base) / (time.monotonic() - inicio)
        confere("recuperou o atraso com a escrita em andamento", alcancou is not None,
                f"{atraso} acumulados, escrita a {ritmo:.0f}/s, "
                + (f"{alcancou:.1f} s" if alcancou else "não alcançou"))
        parar.set(); [t.join() for t in ts]
        limite = time.monotonic() + 20
        while posicao(c) < le_pagina(c, 0, 1)[0] and time.monotonic() < limite:
            time.sleep(0.05)
        fim.set(); [t.join() for t in cs]

        q = lambda s: c.execute(s).fetchone()[0]
        total = q("select count(*) from lanc.lancamento")
        confere("nenhum erro inesperado", not erros, erros[:3] if erros else "")
        confere("todo registro confirmado está no histórico, uma vez", total == cont["confirmados"], total)
        confere("sequência sem lacunas", q("select max(sequencia) from lanc.lancamento") == total)
        confere("estorno sempre depois do original",
                q("select count(*) from lanc.lancamento e join lanc.lancamento o on o.id = e.estorno_de where e.sequencia <= o.sequencia") == 0,
                f"{q('select count(*) from lanc.lancamento where estorno_de is not null')} estornos")
        confere("cursor no limite seguro", posicao(c) == total)
        confere("totais iguais ao recálculo independente", diferencas(c) == 0,
                f"{q('select count(*) from cons.total_diario')} dias conferidos")
        for k in ("antes", "depois", "descartadas", "reenvios", "estornos_recusados", "desistencias"):
            confere(f"a situação '{k}' ocorreu", cont[k] > 0, cont[k])


# ---------- E3 ----------
def e3():
    print("E3. Movimento defeituoso e reconstrução")
    with conecta(autocommit=True) as c:
        antes = c.execute("select * from cons.total_diario order by 1, 2").fetchall()
        p = posicao(c)
        registra(c, "c0", "CREDITO", 10, DIA0, "e3-1")
        registra(c, "c0", "CREDITO", 10, DIA0, "e3-2")
        lim, em, movs = le_pagina(c, p, 10)
        try:
            aplica(c, p, movs[1:], lim, em)
            recusou = False
        except RuntimeError:
            recusou = True
        confere("página com lacuna é recusada, sem alterar cursor nem totais",
                recusou and posicao(c) == p and antes == c.execute("select * from cons.total_diario order by 1, 2").fetchall())
        confere("a retomada aplica os dois movimentos", aplica(c, p, movs, lim, em) and diferencas(c) == 0)
        with c.transaction():
            c.execute("delete from cons.total_diario")
            c.execute("update cons.controle_projecao set posicao = 0, ultima_sincronizacao = null")
        t = time.monotonic()
        while posicao(c) < lim:
            pos = posicao(c)
            l, e, m = le_pagina(c, pos, 1000)
            aplica(c, pos, m, l, e)
        confere("a reconstrução do zero chega aos mesmos totais", diferencas(c) == 0,
                f"{lim} movimentos em {time.monotonic() - t:.1f} s")
        for v, ok in (("10.005", False), ("0", False), ("-1", False), ("10.00", True)):
            try:
                registra(c, "x", "CREDITO", Decimal(v), DIA0, f"v{v}"); aceito = True
            except errors.CheckViolation:
                aceito = False
            confere(f"valor {v} {'aceito' if ok else 'recusado sem arredondar'} pelo banco", aceito == ok)


with conecta(autocommit=True) as c:
    print("PostgreSQL", c.execute("show server_version").fetchone()[0], "| semente", SEMENTE)
e1(); e2(); e3()
print("RESULTADO:", "tudo ok" if not falhas else f"falhas: {falhas}")
sys.exit(bool(falhas))
