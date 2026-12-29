\set c random(1, 200)
\set d random(0, 30)
update acum set ac = ac + 1 where c = :c and d >= date '2016-12-29' + :d;
