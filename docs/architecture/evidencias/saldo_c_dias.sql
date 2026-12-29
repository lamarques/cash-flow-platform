\set c random(1, 20)
\set d random(3300, 3649)
select coalesce(sum(cr - db) filter (where d < date '2016-12-29' + :d), 0),
       coalesce(sum(cr) filter (where d = date '2016-12-29' + :d), 0),
       coalesce(sum(db) filter (where d = date '2016-12-29' + :d), 0)
from dia where c = :c and d <= date '2016-12-29' + :d;
