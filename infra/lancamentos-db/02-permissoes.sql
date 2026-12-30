-- O serviço não usa o dono das tabelas. Ele não consegue alterar nem excluir um lançamento (INV-01).
do $$ begin
  if not exists (select from pg_roles where rolname = 'lancamentos_app') then
    create role lancamentos_app login;
  end if;
end $$;

grant select, insert on lancamento to lancamentos_app;
grant select on controle_sequencia to lancamentos_app;
grant update (ultima) on controle_sequencia to lancamentos_app;

-- Uma conexão travada não pode reter a sequência de todos.
alter role lancamentos_app set lock_timeout = '3s';
alter role lancamentos_app set statement_timeout = '5s';
alter role lancamentos_app set idle_in_transaction_session_timeout = '5s';
