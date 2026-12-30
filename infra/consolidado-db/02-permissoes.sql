do $$ begin
  if not exists (select from pg_roles where rolname = 'consolidado_app') then
    create role consolidado_app login;
  end if;
end $$;

grant select, update on controle_projecao to consolidado_app;
grant select, insert, update, delete on total_diario to consolidado_app;

alter role consolidado_app set lock_timeout = '3s';
alter role consolidado_app set statement_timeout = '5s';
alter role consolidado_app set idle_in_transaction_session_timeout = '5s';
