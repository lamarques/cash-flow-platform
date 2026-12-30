-- Esquema mínimo dos experimentos. Não é o código da solução.
-- Os dois serviços ficam em schemas de um só banco; na solução, são instâncias separadas.
drop schema if exists lanc cascade;
drop schema if exists cons cascade;
create schema lanc;
create schema cons;

create table lanc.controle_sequencia (
  id smallint primary key check (id = 1),
  ultima bigint not null
);
insert into lanc.controle_sequencia values (1, 0);

create table lanc.lancamento (
  id uuid primary key default gen_random_uuid(),
  sequencia bigint not null unique,
  comerciante_id text not null,
  tipo text not null check (tipo in ('CREDITO', 'DEBITO')),
  valor numeric not null check (valor > 0 and valor = round(valor, 2)),
  data_efetiva date not null,
  registrado_em timestamptz not null default clock_timestamp(),
  estorno_de uuid unique,
  chave_operacao text not null,
  unique (comerciante_id, chave_operacao),
  unique (id, comerciante_id),
  foreign key (estorno_de, comerciante_id) references lanc.lancamento (id, comerciante_id)
);

create table cons.controle_projecao (
  id smallint primary key check (id = 1),
  posicao bigint not null,
  ultima_sincronizacao timestamptz
);
insert into cons.controle_projecao values (1, 0, null);

create table cons.total_diario (
  comerciante_id text not null,
  dia date not null,
  creditos numeric not null check (creditos >= 0),
  debitos numeric not null check (debitos >= 0),
  primary key (comerciante_id, dia)
);
