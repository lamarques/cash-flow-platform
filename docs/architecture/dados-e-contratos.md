# Dados e contratos

Status: Direcionamento homologado por Rogério Lamarques em 29/12/2026, após parecer favorável da revisão independente. A revisão independente da implementação foi favorável. Em 30/12/2026, Rogério Lamarques homologou a solução para entrega e autorizou a integração à branch main, com as ressalvas descritas no [registro de homologação](validacao-manual.md). Parte da [arquitetura](arquitetura.md).

## 1. Modelo de dados

Os bancos não têm ligação entre si. `comerciante_id` é a referência atribuída pelo cadastro externo, tratada como texto opaco.

~~~mermaid
erDiagram
    LANCAMENTO |o--o| LANCAMENTO : "estorno_de"
    LANCAMENTO {
        uuid id PK
        bigint sequencia UK "atribuída na inserção, nunca muda"
        text comerciante_id
        text tipo "CREDITO ou DEBITO"
        numeric valor "maior que zero, até 2 casas"
        date data_efetiva
        timestamptz registrado_em
        text descricao "opcional"
        uuid estorno_de UK "nulo se não for estorno"
        text chave_operacao "única por comerciante"
        bytea impressao_pedido "SHA-256 do pedido recebido"
    }
    CONTROLE_SEQUENCIA {
        smallint id PK "sempre 1"
        bigint ultima "metadado técnico"
    }
    TOTAL_DIARIO {
        text comerciante_id PK
        date dia PK
        numeric creditos "nunca negativo"
        numeric debitos "nunca negativo"
    }
    CONTROLE_PROJECAO {
        smallint id PK "sempre 1"
        bigint geracao "muda a cada reconstrução"
        bigint posicao
        uuid ultimo_movimento "id do movimento na posição"
        timestamptz ultima_sincronizacao "nulo antes da primeira"
        bigint limite_observado
        text estado "NORMAL ou BLOQUEADA"
        text codigo_bloqueio
        text motivo_bloqueio
        timestamptz bloqueada_desde
    }
~~~

`LANCAMENTO` e `CONTROLE_SEQUENCIA` ficam no banco de Lançamentos. `TOTAL_DIARIO` e `CONTROLE_PROJECAO`, no do Consolidado.

### Banco de Lançamentos

| Regra | Implementação | Invariante |
| --- | --- | --- |
| Dados imutáveis | O usuário da aplicação tem só `SELECT` e `INSERT` em `lancamento` | INV-01 |
| Reenvio não duplica | `UNIQUE (comerciante_id, chave_operacao)` | INV-02 |
| Um estorno por original | `UNIQUE (estorno_de)` | INV-03 |
| Estorno do mesmo comerciante | Chave estrangeira composta de `estorno_de` e `comerciante_id` | INV-05 |
| Valor exato | Tipo `numeric` sem escala, com restrição de valor positivo e de duas casas | INV-06 |
| Consulta por período | Índice em `comerciante_id`, `data_efetiva`, `sequencia` | Não se aplica |

`numeric(18,2)` não foi usado de propósito: o PostgreSQL arredondaria 10,005 em silêncio, o que RN-010 proíbe. A restrição recusa o valor, como verificado no experimento E3.

A **situação** não é coluna. `estorno_de` preenchido indica lançamento de estorno. Se outro registro aponta para ele, está estornado. Senão, está ativo.

### Numeração e gravação

~~~sql
WITH s AS (
  UPDATE controle_sequencia SET ultima = ultima + 1 WHERE id = 1 RETURNING ultima
)
INSERT INTO lancamento (sequencia, ...) SELECT ultima, ... FROM s RETURNING ...;
~~~

A instrução é a transação inteira. Entre a trava e a confirmação não há outra ida ao banco. Tudo que pode ser verificado antes acontece antes, para manter a trava curta. Tempos máximos por sessão limitam a espera e as transações ociosas.

### Banco do Consolidado

Efeito de cada movimento nos totais do dia da data efetiva:

| Movimento | Créditos | Débitos |
| --- | --- | --- |
| Lançamento de crédito | + valor | |
| Lançamento de débito | | + valor |
| Estorno de tipo `DEBITO`, isto é, de um crédito | − valor | |
| Estorno de tipo `CREDITO`, isto é, de um débito | | − valor |

O total nunca fica negativo se a ordem causal for respeitada. A restrição do banco transforma uma violação em bloqueio, e não em saldo errado.

O relatório usa uma única instrução, para que totais e `ultima_sincronizacao` pertençam à mesma visão dos dados:

- saldo anterior: soma de créditos menos débitos dos dias anteriores;
- créditos e débitos: linha do dia, ou zero;
- resultado do dia: créditos menos débitos;
- saldo acumulado: saldo anterior mais resultado.

## 2. APIs para o comerciante

JSON em UTF-8, datas `AAAA-MM-DD`, instantes em UTC, valores como número decimal com até duas casas. Toda rota exige `Authorization: Bearer`.

| Rota | Serviço | Permissão | Requisito |
| --- | --- | --- | --- |
| `POST /v1/lancamentos` | Lançamentos | `lancamentos:escrever` | RF-001 |
| `POST /v1/lancamentos/{id}/estorno` | Lançamentos | `lancamentos:escrever` | RF-005 |
| `GET /v1/lancamentos?inicio=&fim=&limite=&cursor=` | Lançamentos | `lancamentos:ler` | RF-006 |
| `GET /v1/lancamentos/{id}` | Lançamentos | `lancamentos:ler` | RF-006, CA-025 |
| `GET /v1/consolidados/{data}` | Consolidado | `consolidado:ler` | RF-002 |

### Registrar

~~~http
POST /v1/lancamentos
Idempotency-Key: 5f1c2b1e-0d53-4a57-9a55-0c1c6f7f2f11

{ "tipo": "CREDITO", "valor": 150.00, "dataEfetiva": "2026-12-28", "descricao": "Venda no balcão" }
~~~

~~~http
201 Created
Location: /v1/lancamentos/0199...

{ "id": "0199...", "tipo": "CREDITO", "valor": 150.00, "dataEfetiva": "2026-12-28",
  "descricao": "Venda no balcão", "registradoEm": "2026-12-28T20:15:03.120456Z",
  "situacao": "ATIVO", "estornoDe": null }
~~~

- `dataEfetiva` e `descricao` são opcionais.
- Campo desconhecido ou repetido é recusado. Um nome digitado errado não pode ser ignorado em silêncio em um registro financeiro.
- Limites técnicos, que não são regras de negócio: valor até 999.999.999.999,99 e descrição até 500 caracteres.

**Situação e reenvio.** RF-001 pede que a situação esteja sempre presente, e DEC-023 pede que o reenvio receba o resultado original. As duas exigências se encontram quando o lançamento é estornado antes de um reenvio:

| Onde | `situacao` significa | Muda? |
| --- | --- | --- |
| Resposta do registro ou do estorno, e de todo reenvio | A situação **no momento da confirmação**: `ATIVO` ou `LANCAMENTO_DE_ESTORNO` | Nunca. O reenvio devolve o mesmo corpo e o mesmo 201 |
| Consulta, no endereço do cabeçalho `Location` ou por período | A situação **atual** | Sim, de `ATIVO` para `ESTORNADO` |

O reenvio traz o cabeçalho `Idempotency-Replayed: true`. Ele avisa que a resposta é a original e que a situação atual deve ser consultada.

### Estornar

O pedido leva só `Idempotency-Key`, sem corpo. A resposta tem o mesmo formato, com `estornoDe` preenchido, o tipo oposto, e o valor e a data efetiva do original.

### Reconhecimento da operação

1. A chave tem de 1 a 100 caracteres. É única por comerciante, somando lançamentos e estornos, e não expira.
2. A impressão do pedido cobre a operação, o id do original (no estorno), o tipo, o valor, a data **como enviada** (inclusive ausente) e a descrição. `10.0` e `10.00` são o mesmo valor.
3. A ordem é: credencial, formato mínimo, chave já usada, demais regras. Antes de recusar por uma regra, a chave é procurada de novo, porque um reenvio simultâneo pode ter sido confirmado no intervalo. Assim, o reenvio de um estorno confirmado sempre recebe o resultado original.
4. Pedido recusado não ocupa a chave.

### Consultar lançamentos

`inicio` e `fim` são obrigatórios e inclusivos; um dia é `inicio = fim`. A ordem é por data efetiva e sequência. `limite` vai de 1 a 200, com padrão 50. `proximoCursor` é um texto opaco e vem nulo na última página. Ele contém o id do último item, e não a sequência, que é global e revelaria o volume dos outros comerciantes.

~~~json
{ "itens": [ { "id": "0199...", "tipo": "CREDITO", "valor": 50.00, "dataEfetiva": "2026-12-01",
    "descricao": null, "registradoEm": "2026-12-01T13:00:00Z",
    "situacao": "ESTORNADO", "estornoDe": null, "estornadoPor": "019a..." } ],
  "proximoCursor": null }
~~~

`situacao` é `ATIVO`, `ESTORNADO` ou `LANCAMENTO_DE_ESTORNO`. Um lançamento retroativo registrado durante a navegação pode cair em uma página já lida. Uma nova consulta o mostra.

### Consultar o consolidado

~~~json
{ "data": "2026-12-28", "saldoAnterior": 200.00, "totalCreditos": 150.00, "totalDebitos": 30.00,
  "resultadoDoDia": 120.00, "saldoAcumulado": 320.00,
  "ultimaSincronizacao": "2026-12-28T20:15:04.002Z",
  "aviso": "Movimentos confirmados podem ainda não constar deste saldo." }
~~~

Dia sem movimento responde 200, com totais zerados e o saldo anterior. Uma data futura recebe a mesma resposta: a baseline só proíbe *lançamentos* futuros, e nenhuma regra nova foi criada.

### Erros

Formato `application/problem+json`, com `codigo` estável para uso por programas.

| HTTP | `codigo` | Quando |
| --- | --- | --- |
| 400 | `CHAVE_OPERACAO_AUSENTE`, `TIPO_INVALIDO`, `VALOR_INVALIDO`, `VALOR_COM_PRECISAO_EXCESSIVA`, `DATA_FUTURA`, `PERIODO_INVALIDO` | Pedido que uma regra recusa |
| 400 | `DATA_INVALIDA` | Data fora do formato na consulta do consolidado |
| 400 | `PEDIDO_INVALIDO` | Corpo ilegível, campo desconhecido, `dataEfetiva` fora do formato, descrição ou paginação fora do limite |
| 401 | | Sem credencial válida |
| 403 | | Sem permissão ou sem `comerciante_id` |
| 404 | `LANCAMENTO_NAO_ENCONTRADO` | Não existe **ou** pertence a outro comerciante |
| 409 | `CONFLITO_DE_OPERACAO` | Mesma chave com pedido diferente |
| 409 | `LANCAMENTO_JA_ESTORNADO`, `ESTORNO_NAO_PODE_SER_ESTORNADO` | Regra de estorno |
| 503 | `CONSOLIDADO_EM_CONSTRUCAO` | Primeira sincronização ou reconstrução em andamento |
| 503 | `SERVICO_INDISPONIVEL` | Banco fora do ar ou espera esgotada. Um registro pode ter sido confirmado: repita com a mesma chave |
| 500 | `ERRO_INTERNO` | Falha inesperada. Vale a mesma orientação |

## 3. Contrato de integração

~~~http
GET /interno/v1/movimentos?depoisDe=100&limite=500
Authorization: Bearer <credencial do Consolidado, permissão movimentos:ler>
~~~

~~~json
{ "versao": 1, "idAnterior": "0199...", "limiteSeguro": 102, "lidoEm": "2026-12-28T20:15:04.002Z",
  "movimentos": [
    { "sequencia": 101, "id": "0199...", "comercianteId": "comerciante-a", "tipo": "CREDITO",
      "valor": 50.00, "dataEfetiva": "2026-12-01", "estornoDe": null },
    { "sequencia": 102, "id": "019a...", "comercianteId": "comerciante-a", "tipo": "DEBITO",
      "valor": 50.00, "dataEfetiva": "2026-12-01", "estornoDe": "0199..." } ] }
~~~

**O Lançamentos garante:**

1. `limiteSeguro` é a maior sequência confirmada, lida na mesma visão dos dados que os movimentos.
2. Todos os movimentos até `limiteSeguro` estão confirmados e podem ser lidos. Não há lacunas.
3. Um movimento entregue nunca muda.
4. `lidoEm` é o início da leitura, pelo relógio do banco de Lançamentos.
5. `idAnterior` é o id do movimento na posição `depoisDe`, ou nulo se ela não existir. Permite reconhecer um razão restaurado.
6. Uma página só vem vazia se `limiteSeguro` for igual a `depoisDe`. O limite de movimentos por página vai até 500.

**O Consolidado garante:** não supõe entrega única, confere a continuidade e a completude de cada página e nunca pula um movimento. As conferências estão na [seção 3.3 da arquitetura](arquitetura.md#33-consolidar).

**Evolução:** campo opcional novo não muda a versão. Mudança de significado ou remoção cria `/interno/v2`. O Consolidado bloqueia diante de versão que não conhece.

## 4. Situação da consolidação

`GET /interno/v1/consolidacao`, com permissão `operacao:ler`:

~~~json
{ "estado": "NORMAL", "posicaoProcessada": 102, "limiteObservado": 102, "movimentosPendentes": 0,
  "ultimaSincronizacao": "2026-12-28T20:15:04.002Z", "segundosDesdeSincronizacao": 0.8, "bloqueio": null }
~~~

Com bloqueio, `bloqueio` traz a posição, o código, o motivo e o horário. Os códigos estão na [seção 3.3 da arquitetura](arquitetura.md#33-consolidar). `movimentosPendentes` usa o último limite conhecido. Se a busca estiver falhando, o número pode estar defasado, e `segundosDesdeSincronizacao` é o sinal confiável.
