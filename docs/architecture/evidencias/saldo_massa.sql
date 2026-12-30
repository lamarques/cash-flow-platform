-- 200 comerciantes, 10 anos. dia: totais por dia. acum: acumulado guardado. razao: 20 lançamentos por dia, 20 comerciantes.
drop table if exists dia, acum, razao;
create table dia (c int, d date, cr numeric not null, db numeric not null, primary key (c, d));
insert into dia select c, date '2016-12-29' + g, (random() * 1000)::numeric(18,2), (random() * 900)::numeric(18,2)
  from generate_series(1, 200) c, generate_series(0, 3649) g;
create table acum (c int, d date, ac numeric not null, primary key (c, d));
insert into acum select c, d, sum(cr - db) over (partition by c order by d) from dia;
create table razao (id bigint generated always as identity primary key, c int, d date, tipo char(1), v numeric);
insert into razao (c, d, tipo, v)
  select c, date '2016-12-29' + g, case when random() < .5 then 'C' else 'D' end, (random() * 100)::numeric(18,2)
  from generate_series(1, 20) c, generate_series(0, 3649) g, generate_series(1, 20);
create index on razao (c, d) include (tipo, v);
vacuum analyze;
