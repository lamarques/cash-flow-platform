-- Banco de Lançamentos: o razão, que só recebe inserções, e o contador da sequência.

create table controle_sequencia (
  id     smallint primary key check (id = 1),
  ultima bigint   not null check (ultima >= 0)
);
insert into controle_sequencia (id, ultima) values (1, 0);

create table lancamento (
  id               uuid        primary key,
  sequencia        bigint      not null unique check (sequencia > 0),
  comerciante_id   text        not null check (comerciante_id <> ''),
  tipo             text        not null check (tipo in ('CREDITO', 'DEBITO')),
  -- numeric sem escala: numeric(18,2) arredondaria 10,005 em silêncio, o que RN-010 proíbe.
  valor            numeric     not null check (valor > 0 and valor = round(valor, 2)),
  data_efetiva     date        not null,
  registrado_em    timestamptz not null,
  descricao        text,
  estorno_de       uuid        unique,                  -- INV-03: um estorno por original
  chave_operacao   text        not null,
  impressao_pedido bytea       not null check (length(impressao_pedido) = 32),
  unique (comerciante_id, chave_operacao),              -- INV-02: reenvio não duplica
  unique (id, comerciante_id),
  foreign key (estorno_de, comerciante_id) references lancamento (id, comerciante_id)  -- INV-05
);

create index lancamento_por_periodo on lancamento (comerciante_id, data_efetiva, sequencia);
