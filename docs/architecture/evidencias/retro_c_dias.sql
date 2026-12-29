\set c random(1, 200)
\set d random(0, 30)
insert into dia values (:c, date '2016-12-29' + :d, 1, 0) on conflict (c, d) do update set cr = dia.cr + 1;
