# Registro de homologação funcional manual

**Situação:** homologada para entrega em 30/12/2026 por Rogério Lamarques, com parecer técnico favorável e as ressalvas de evidência descritas na seção 5; merge do PR #1 autorizado.  
**Executor:** Rogério Lamarques, responsável pelo projeto.  
**Data:** 29 e 30/12/2026.  
**Candidata de referência:** `9572915` (código em `f9b9f8e`). Em 30/12, o executor confirmou `git rev-parse HEAD` = `05e99cde4a2a4e38cd9c88f6e0d809524508b67c` e `git status --short` vazio. A comparação entre `9572915`, `05e99cd` e `72fd17f` mostrou alterações exclusivamente documentais e de evidências, sem alterações no código, infraestrutura ou testes automatizados.  
**Ambiente:** Linux, Docker Compose, projeto separado `cash-flow-demonstracao`, Swagger UI em navegador.

Este é o registro dos testes executados pessoalmente pelo responsável, a partir das saídas do terminal e das capturas fornecidas por ele. Não substitui o [roteiro funcional](homologacao-no-navegador.md), os [testes automatizados e de carga](testes-e-resultados.md) nem o [registro de validação local da versão anterior](validacao-local.md). Os cenários sem comprovação direta ou parcial são identificados separadamente; as evidências fundamentam o aceite formal registrado na seção 5, sem substituir a decisão do responsável.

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

As cinco requisições foram executadas pelo Swagger contra os endereços locais das APIs. As capturas mostram o comando curl sem cabeçalho Authorization, a **resposta do servidor** (não apenas o exemplo OpenAPI), corpo com status 401, Content-Type application/problem+json e cabeçalho WWW-Authenticate: Bearer. São cinco rejeições observadas de acesso sem credencial. O lote não prova, por si só, isolamento entre comerciantes autenticados, comportamento de token inválido/expirado ou ausência de gravação no banco: a massa válida e os saldos observados nos lotes seguintes são compatíveis com o saldo anterior zero, sem comprovação direta do histórico vazio antes da primeira escrita.

## 3. Lote 2 — Regras de negócio e consistência (29/12/2026)

A massa foi registrada pelo comerciante A. Foram utilizadas chaves de idempotência distintas das sugestões do roteiro para crédito e débito; a chave real do crédito é `f5cd9dc9-dc9b-424e-a506-acb7ea648efc`. O estorno mantém a data efetiva original e o histórico, sem reativar o lançamento.

| ID | Passos do roteiro | Observado | Resultado | Evidência |
| --- | --- | --- | --- | --- |
| MAN-009 | 2 | A autenticado: consulta HTTP 200 após o primeiro registro. Saldo anterior 0 na primeira consolidação, antes do retroativo; não há captura da lista vazia nem do consolidado integralmente zerado anterior à primeira escrita. | Parcial (autenticação aprovada; estado inicial sem evidência direta) | [Consulta](resultados/homologacao-manual/09-consulta-apos-credito.webp); [Consolidado](resultados/homologacao-manual/15-saldo-120.webp) |
| MAN-010 | 3, 6, 9 | Crédito de 150,00 e débito de 30,00 confirmados (201); lista apresenta os registros; consolidado: 150 − 30 = 120,00. | Aprovado | [Crédito](resultados/homologacao-manual/08-credito-150.webp); [Débito](resultados/homologacao-manual/11-debito-30.webp); [Lista](resultados/homologacao-manual/14-consulta-apos-rejeicoes.webp); [Saldo](resultados/homologacao-manual/15-saldo-120.webp) |
| MAN-011 | 4, 5, 17 | Mesma chave com valor 151: 409, CONFLITO_DE_OPERACAO. Após o estorno, reenvio do crédito original: 201 com mesmo id, registro original e situação ATIVO na resposta histórica. Consulta posterior em 30/12 ainda mostra o original ESTORNADO e apenas quatro registros anteriores ao ensaio de queda. Reenvio adicional em 30/12 (mesma chave e corpo original, inclusive data omitida): 201, Idempotency-Replayed: true, mesmo identificador, data efetiva e data de registro; saldo continuou em 150,00, sem nova movimentação. Não há captura distinta do passo 4 pré-estorno; o comportamento de reenvio está comprovado após o estorno. | Aprovado (reenvio, conflito e não duplicação; passo 4 não capturado separadamente) | [Conflito](resultados/homologacao-manual/10-conflito-idempotencia.webp); [Reenvio](resultados/homologacao-manual/25-reenvio-apos-estorno.webp); [Consulta posterior](resultados/homologacao-manual/31-ensaio-manual-e-recuperacao.txt) |
| MAN-012 | 7, 8 | Valor 10,005 rejeitado com 400, VALOR_COM_PRECISAO_EXCESSIVA; data 2099-01-01 rejeitada com 400, DATA_FUTURA. Consulta do dia mostrou somente os dois registros válidos. | Aprovado | [Precisão](resultados/homologacao-manual/12-precisao-excessiva.webp); [Data](resultados/homologacao-manual/13-data-futura.webp); [Lista](resultados/homologacao-manual/14-consulta-apos-rejeicoes.webp) |
| MAN-013 | 10, 11 | Crédito retroativo de 100,00, data efetiva 01/12, confirmado 201; saldo de 01/12 = 100,00; em 29/12 saldo anterior = 100,00, resultado diário = 120,00 e acumulado = 220,00. | Aprovado | [Registro](resultados/homologacao-manual/16-credito-retroativo.webp); [01/12](resultados/homologacao-manual/17-saldo-dia-retroativo.webp); [29/12](resultados/homologacao-manual/18-saldo-220.webp) |
| MAN-014 | 12–16 | Estorno integral de crédito de 150,00: 201, DEBITO, LANCAMENTO_DE_ESTORNO, mesma data e referência ao original. Segundo estorno: 409, LANCAMENTO_JA_ESTORNADO; estorno do estorno: 409, ESTORNO_NAO_PODE_SER_ESTORNADO. Histórico vincula ambas as operações; original ESTORNADO; débito de 30,00 ATIVO; totais efetivos em 29/12 excluem original e estorno, saldo acumulado = 70,00. | Aprovado | [Estorno](resultados/homologacao-manual/19-estorno-integral.webp); [Rejeição 1](resultados/homologacao-manual/20-segundo-estorno-rejeitado.webp); [Rejeição 2](resultados/homologacao-manual/21-estorno-de-estorno-rejeitado.webp); [Saldo](resultados/homologacao-manual/22-saldo-70.webp); [Histórico 1](resultados/homologacao-manual/23-historico-estorno-parte-1.webp); [Histórico 2](resultados/homologacao-manual/24-historico-estorno-parte-2.webp) |

### Confirmação final de idempotência e versão (30/12/2026)

A [saída de encerramento](resultados/homologacao-manual/31-ensaio-manual-e-recuperacao.txt) registra o HEAD local e a árvore de trabalho limpa, o reenvio posterior à virada de data com `Idempotency-Replayed: true` e a consulta com saldo acumulado inalterado de 150,00. O reenvio devolveu a resposta original com situação ATIVO e não reativou o lançamento estornado: a consulta anterior mostrou ESTORNADO, e o saldo posterior permaneceu inalterado.

### Reconciliação dos saldos observados

| Data / momento | Saldo anterior | Créditos efetivos | Débitos efetivos | Resultado diário | Saldo acumulado |
| --- | ---: | ---: | ---: | ---: | ---: |
| 29/12 antes do retroativo | 0,00 | 150,00 | 30,00 | 120,00 | 120,00 |
| 01/12 após o retroativo | 0,00 | 100,00 | 0,00 | 100,00 | 100,00 |
| 29/12 após o retroativo | 100,00 | 150,00 | 30,00 | 120,00 | 220,00 |
| 29/12 após o estorno | 100,00 | 0,00 | 30,00 | -30,00 | 70,00 |
| 30/12 após a recuperação | 70,00 | 80,00 | 0,00 | 80,00 | 150,00 |

## 4. Lote 3 — Isolamento, diagnóstico e resiliência (30/12/2026)

| ID | Passos do roteiro | Observado | Resultado | Evidência |
| --- | --- | --- | --- | --- |
| MAN-015 | 18–20 | B autenticado: consulta e tentativa de estorno do id de A retornaram 404, LANCAMENTO_NAO_ENCONTRADO; consulta de 01/12 a 30/12 via curl e consulta de 29/12 via Swagger retornaram 200 e lista vazia; saldo de 29/12 retornou 200 com valores financeiros zero. A voltou a consultar seus quatro registros, confirmando que estes não haviam sido apagados. | Aprovado após recuperação do ambiente de identidade | [Consulta alheia](resultados/homologacao-manual/28-consulta-alheia.webp); [Estorno alheio](resultados/homologacao-manual/27-estorno-alheio.webp); [Lista](resultados/homologacao-manual/29-lista-b-vazia.webp); [Saldo](resultados/homologacao-manual/30-saldo-b-zero.webp); [Terminal](resultados/homologacao-manual/31-ensaio-manual-e-recuperacao.txt) |
| MAN-016 | 21–24 | Após kill do Consolidado e seu banco, registro de crédito de 80,00 em Lançamentos retornou 201; consulta ao Consolidado falhou por conexão recusada. Após start --wait, ambos contêineres saudáveis e consulta em 30/12 retornou 200, saldo anterior 70,00, créditos 80,00, débitos 0,00, resultado 80,00 e acumulado 150,00, com última sincronização e aviso. | Aprovado | [Terminal](resultados/homologacao-manual/31-ensaio-manual-e-recuperacao.txt) |

O roteiro foi adaptado à virada de data: o crédito de 80,00 ocorreu em 30/12, portanto seu saldo anterior foi 70,00 e seu resultado diário 80,00. O acumulado final de 150,00 é o mesmo previsto no roteiro de um único dia. A recuperação foi observada em uma consulta bem-sucedida depois do start; os tempos de 4,4 s e 5,7 s são de saúde dos contêineres, não uma medição isolada do atraso de consolidação ou do RTO. Os ensaios automatizados de carga e resiliência permanecem a evidência das metas quantitativas.

### Ocorrência operacional — identidade após retomada da máquina

- **Sintoma:** 401, `invalid_token`, `The signature key was not found`, mesmo com token recém-emitido e após restart das APIs. O curl reproduziu a falha, descartando o Swagger como causa desse primeiro incidente.
- **Diagnóstico:** a chave identificada pelo `kid` do token constava do JWKS acessível no host. Dentro do contêiner de Lançamentos, a resolução de `identidade` falhou. O inventário Docker mostrou o Keycloak do projeto comum com a porta 8080 publicada, enquanto o do projeto de demonstração aparecia sem publicação da porta. As APIs usadas pertenciam à demonstração.
- **Recuperação:** parar apenas o Keycloak do projeto comum; executar `up -d --wait identidade` com os dois arquivos Compose da demonstração; reiniciar as duas APIs; gerar novas credenciais. Confirmou-se a porta publicada e o DNS interno; A e B voltaram a obter 200. O cenário de isolamento foi reexecutado com sucesso. Não se apagaram os volumes nem se desabilitou a autenticação.
- **Limite:** não foi reproduzida de forma controlada a origem do estado observado após a retomada; não se atribui a falha exclusivamente a rotação ou cache de chaves. Recomenda-se evitar execução simultânea dos ambientes que compartilham portas, revisar política de retorno e diagnóstico do IdP e verificar a recuperação após reinício do host.
- **Ocorrência distinta:** ao voltar para A, uma chamada Swagger retornou 401 `The signature is invalid`. Um token novamente gerado e usado diretamente pelo curl retornou 200; a consulta via Swagger também voltou a 200. A causa exata não foi comprovada; o problema é compatível com credencial copiada incorretamente, não com falha de regra de negócio.

[Captura sanitizada do primeiro 401](resultados/homologacao-manual/26-falha-identidade.webp) · [Excertos do diagnóstico e recuperação](resultados/homologacao-manual/31-ensaio-manual-e-recuperacao.txt).

## 5. Parecer e limites da comprovação

- 15 dos 16 grupos MAN têm comprovação direta dos resultados registrados. MAN-009 permanece parcial: não há evidência direta da lista vazia e saldo integralmente zerado de A antes da primeira escrita. MAN-011 foi completado por reenvio adicional em 30/12; não há captura separada do reenvio pré-estorno (passo 4). A aprovação pelos testes automatizados não substitui a evidência manual não capturada.
- O bloqueio de acesso sem token, os créditos e débitos, a rejeição de conflitos e dados inválidos, a retroatividade, o estorno, a separação entre comerciantes e o registro durante a falha seguido de recuperação foram verificados pessoalmente no ambiente local.
- O hash local foi confirmado no encerramento, sem arquivos modificados. A equivalência das árvores de código, configuração e testes com a candidata de referência foi conferida pela comparação dos commits. As observações são de um ambiente, de uma execução manual e da massa descrita, não uma prova de segurança exaustiva nem de desempenho sob carga.
- O parecer técnico é favorável à homologação da candidata, com a ressalva de evidência inicial descrita.

### Aceite formal — 30/12/2026

Rogério Lamarques, arquiteto responsável e executor da homologação manual, autorizou a integração do [PR #1](https://github.com/lamarques/cash-flow-platform/pull/1) à branch `main` após o parecer favorável e a apresentação das ressalvas. A solução está homologada para entrega no escopo do desafio, com 15 dos 16 grupos MAN aprovados e MAN-009 parcialmente evidenciado; permanece a ausência de captura separada do passo 4. O aceite refere-se à implementação revisada e à massa de testes descrita, não a uma certificação de produção ou a uma aprovação pela Verity. O commit imediatamente anterior a esta formalização é `1e1a5630e8ff7c4a52533e7e001ad1cb6bb7d0f6`. A formalização altera somente documentação; não houve nova execução de testes pelo revisor nesta etapa.

## 6. Cuidados com as evidências

As capturas 01–07 do primeiro lote foram preservadas sem edição. As capturas 08–30 são recortes das imagens originais fornecidas por Rogério, removendo integralmente a área do comando curl (que exibia parte do JWT) e mantendo a URL de requisição e a resposta observada. Os recortes não simulam respostas, nem alteram os resultados. As solicitações relevantes, dados de teste e chaves de operação constam no registro textual, sem credenciais. O arquivo 31 contém excertos/transcrições selecionadas do terminal informado pelo executor, com credenciais e caminhos privados omitidos; não é um log integral. Os originais que contêm tokens permanecem privados. As capturas e excertos não foram gerados por nova execução do ChatGPT.
