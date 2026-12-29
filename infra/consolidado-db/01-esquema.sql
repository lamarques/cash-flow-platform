-- Banco do Consolidado: uma projeção. Tudo aqui pode ser refeito a partir do razão de Lançamentos.

create table controle_projecao (
  id                   smallint primary key check (id = 1),
  -- Muda a cada reconstrução. Quem leu a posição antes dela não consegue mais gravar.
  geracao              bigint   not null default 1,
  posicao              bigint   not null default 0 check (posicao >= 0),
  -- Id do movimento que está na posição. Serve para reconhecer que o histórico de origem mudou.
  ultimo_movimento     uuid,
  limite_observado     bigint   not null default 0,
  ultima_sincronizacao timestamptz,
  estado               text     not null default 'NORMAL' check (estado in ('NORMAL', 'BLOQUEADA')),
  codigo_bloqueio      text,
  motivo_bloqueio      text,
  bloqueada_desde      timestamptz,
  check ((posicao = 0) = (ultimo_movimento is null)),
  check ((estado = 'BLOQUEADA') = (codigo_bloqueio is not null and motivo_bloqueio is not null and bloqueada_desde is not null))
);
insert into controle_projecao (id) values (1);

create table total_diario (
  comerciante_id text    not null,
  dia            date    not null,
  -- Total negativo indicaria efeito fora de ordem ou repetido: a consolidação para em vez de gravar.
  creditos       numeric not null default 0 constraint creditos_nao_negativos check (creditos >= 0),
  debitos        numeric not null default 0 constraint debitos_nao_negativos check (debitos >= 0),
  primary key (comerciante_id, dia) include (creditos, debitos)
);
