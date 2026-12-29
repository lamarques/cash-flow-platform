# Registro de homologação funcional manual

**Situação:** em andamento — lote 1, acesso sem credencial.  
**Executor:** Rogério Lamarques, responsável pelo projeto.  
**Data:** 29/12/2026.  
**Candidata de referência:** `9572915` (código em `f9b9f8e`); o log de inicialização não inclui a saída de `git rev-parse HEAD`, portanto o hash local deverá ser confirmado.  
**Ambiente:** Linux, Docker Compose, projeto separado `cash-flow-demonstracao`, Swagger UI em navegador.

Este é o registro dos testes executados pessoalmente pelo responsável, a partir das saídas do terminal e das capturas fornecidas por ele. Não substitui o [roteiro funcional](homologacao-no-navegador.md), os [testes automatizados e de carga](testes-e-resultados.md) nem o [registro de validação local da versão anterior](validacao-local.md). Os cenários não executados são identificados como pendentes; as evidências não constituem aprovação formal da solução.

## 1. Preparação do ambiente

O projeto comum `cash-flow` foi parado, sem remoção de volumes. No projeto `cash-flow-demonstracao`, as duas APIs foram compiladas, a rede e os dois volumes de dados foram criados, e os cinco contêineres ficaram saudáveis. Como o Compose utilizou nomes próprios para os volumes da demonstração, não reutilizou os volumes de dados do ambiente comum nesta execução. A leitura dos dados antigos após retomada do projeto comum não foi verificada neste lote.

- [Evidência de inicialização — excertos do terminal](resultados/homologacao-manual/00-inicializacao.txt)
- [Swagger — Lançamentos](resultados/homologacao-manual/01-swagger-lancamentos.webp)
- [Swagger — Consolidado](resultados/homologacao-manual/02-swagger-consolidado.webp)

## 2. Lote 1 — Disponibilidade da interface e rejeição de acesso sem autenticação

Referência: seção de acesso do [roteiro funcional](homologacao-no-navegador.md#acesso), ampliada para os cinco endpoints de negócio; [ADR de identidade](adr/0008-oauth-jwt-e-keycloak-local.md). A documentação Swagger abre localmente, mas não concede acesso às operações.

| ID | Cenário executado | Esperado | Observado | Resultado | Evidência |
| --- | --- | --- | --- | --- | --- |
| MAN-001 | Subir a demonstração em projeto separado | Duas APIs compiladas; cinco contêineres saudáveis; volumes próprios | Build concluído; cinco saudáveis; rede e dois volumes criados | Aprovado | [Terminal](resultados/homologacao-manual/00-inicializacao.txt) |
| MAN-002 | Abrir Swagger de Lançamentos | Interface local e quatro operações de negócio | Interface aberta; quatro operações exibidas | Aprovado | [Captura](resultados/homologacao-manual/01-swagger-lancamentos.webp) |
| MAN-003 | Abrir Swagger do Consolidado | Interface local e operação de consulta diária | Interface aberta; operação exibida | Aprovado | [Captura](resultados/homologacao-manual/02-swagger-consolidado.webp) |
| MAN-004 | POST /v1/lancamentos sem token, com crédito de 150,00 e chave de operação | HTTP 401 | 401 Unauthorized | Aprovado | [Captura](resultados/homologacao-manual/03-post-lancamentos-sem-token.webp) |
| MAN-005 | GET /v1/lancamentos sem token, período de 29/12/2026 a 29/12/2026 | HTTP 401 | 401 Unauthorized | Aprovado | [Captura](resultados/homologacao-manual/04-get-lancamentos-sem-token.webp) |
| MAN-006 | GET /v1/lancamentos/{id} sem token | HTTP 401 | 401 Unauthorized | Aprovado | [Captura](resultados/homologacao-manual/05-get-lancamento-sem-token.webp) |
| MAN-007 | POST /v1/lancamentos/{id}/estorno sem token, com chave de operação | HTTP 401 | 401 Unauthorized | Aprovado | [Captura](resultados/homologacao-manual/06-post-estorno-sem-token.webp) |
| MAN-008 | GET /v1/consolidados/{data} sem token, para 29/12/2026 | HTTP 401 | 401 Unauthorized | Aprovado | [Captura](resultados/homologacao-manual/07-get-consolidado-sem-token.webp) |

As cinco requisições foram executadas pelo Swagger contra os endereços locais das APIs. As capturas mostram o comando curl sem cabeçalho Authorization, a **resposta do servidor** (não apenas o exemplo OpenAPI), corpo com status 401, Content-Type application/problem+json e cabeçalho WWW-Authenticate: Bearer. São cinco rejeições observadas de acesso sem credencial. O lote não prova, por si só, isolamento entre comerciantes autenticados, comportamento de token inválido/expirado ou ausência de gravação no banco: o estado inicial será conferido com token válido no próximo lote.

## 3. Próximos lotes — pendentes de execução manual

| ID | Cenário | Situação |
| --- | --- | --- |
| MAN-009 | Autenticar comerciante A, consultar histórico vazio e saldo inicial zero | Pendente |
| MAN-010 | Registrar crédito de 150,00, débito de 30,00, consultar histórico e resultado de 120,00 | Pendente |
| MAN-011 | Reenvio idempotente e conflito de mesma chave com outro valor | Pendente |
| MAN-012 | Recusar mais de duas casas decimais e data futura | Pendente |
| MAN-013 | Crédito retroativo de 100,00 e avaliação dos saldos por data | Pendente |
| MAN-014 | Estorno integral, histórico, totais, rejeição de segundo estorno e estorno de estorno | Pendente |
| MAN-015 | Autenticar comerciante B e verificar isolamento de acesso e de saldo | Pendente |
| MAN-016 | Indisponibilidade do Consolidado, registro em Lançamentos e recuperação; última sincronização | Pendente |

Os identificadores serão mantidos ao acrescentar os resultados dos próximos testes. Os valores da massa seguem o roteiro publicado, não representam dados de produção.

**Resultado parcial:** 8 verificações aprovadas (3 de preparação/interface e 5 de acesso sem credencial). Nenhum cenário pendente foi registrado como aprovado. Não foram realizados merge ou homologação funcional final neste lote.

## 4. Cuidados com as evidências

As sete capturas deste lote foram fornecidas pelo executor e preservadas sem edição. Não apresentam tokens Bearer ou credenciais reais. Em capturas dos próximos lotes, não publique o JWT, o cabeçalho Authorization ou o comando curl que o exibe. A saída de inicialização é uma transcrição selecionada do log fornecido, sem o caminho privado do clone nem o prompt de terminal.
