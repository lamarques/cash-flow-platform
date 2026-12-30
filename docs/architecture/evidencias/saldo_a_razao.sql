\set c random(1, 20)
\set d random(3300, 3649)
select coalesce(sum(case tipo when 'C' then v else -v end) filter (where d < date '2016-12-29' + :d), 0),
       coalesce(sum(v) filter (where tipo = 'C' and d = date '2016-12-29' + :d), 0),
       coalesce(sum(v) filter (where tipo = 'D' and d = date '2016-12-29' + :d), 0)
from razao where c = :c and d <= date '2016-12-29' + :d;
