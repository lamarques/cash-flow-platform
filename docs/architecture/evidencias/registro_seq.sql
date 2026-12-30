\set c random(1, 100)
\set d random(0, 27)
begin;
with s as (update lanc.controle_sequencia set ultima = ultima + 1 where id = 1 returning ultima)
insert into lanc.lancamento (sequencia, comerciante_id, tipo, valor, data_efetiva, chave_operacao)
select ultima, 'c' || :c, 'CREDITO', 10.50, date '2026-12-01' + :d, gen_random_uuid()::text from s;
commit;
