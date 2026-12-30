\set c random(1, 100)
\set d random(0, 27)
begin;
-- comparação: sequência comum, sem trava
insert into lanc.lancamento (sequencia, comerciante_id, tipo, valor, data_efetiva, chave_operacao)
select nextval('lanc.seq_comum'), 'c' || :c, 'CREDITO', 10.50, date '2026-12-01' + :d, gen_random_uuid()::text;
commit;
