# Homologação funcional no navegador

Roteiro para conferir as regras de negócio nas APIs reais, com Swagger UI. Leva cerca de 20 minutos. Os valores esperados supõem um ambiente de demonstração novo e os passos na ordem. Se ele já foi usado, [recomece do zero](#4-encerrar).

Este roteiro apoia a homologação, que é um ato do responsável pelo projeto. Executá-lo não a substitui.

A execução pessoal do responsável está documentada no [registro de validação manual](validacao-manual.md).

**HOJE** é a data atual em São Paulo, no formato `AAAA-MM-DD`. O roteiro não funciona como escrito em 01/12/2026, que ele usa como data passada.

## 1. Preparar

O ambiente de demonstração tem contêineres e volumes próprios, com o nome `cash-flow-demonstracao`. Os dados do ambiente comum, inclusive os dos ensaios, não são tocados. Os dois usam as mesmas portas, por isso só um fica no ar por vez.

Na pasta do repositório, com Docker e Compose v2:

~~~sh
docker compose stop     # libera as portas e preserva os volumes do ambiente comum
docker compose -f docker-compose.yml -f docker-compose.demonstracao.yml up -d --build --wait
~~~

O segundo comando termina quando os cinco contêineres estão prontos. Para conferir que os volumes dos dois ambientes são separados: `docker volume ls --filter name=cash-flow`.

Abra as duas páginas:

- Lançamentos: http://localhost:5001/swagger
- Consolidado: http://localhost:5002/swagger

## 2. Obter os tokens

Cada token vale 15 minutos. Se uma resposta voltar a ser 401, obtenha outro.

Bash, em Linux, WSL ou Git Bash. O comando mostra o token no terminal, para copiar:

~~~sh
token() {
  curl -s http://localhost:8080/realms/cash-flow/protocol/openid-connect/token \
    -d grant_type=client_credentials -d client_id=$1 -d client_secret=segredo-local-$1 |
    sed 's/.*"access_token":"\([^"]*\)".*/\1/'
}
token comerciante-a
~~~

PowerShell, que copia o token para a área de transferência:

~~~powershell
function Token($cliente) {
  (Invoke-RestMethod -Method Post http://localhost:8080/realms/cash-flow/protocol/openid-connect/token -Body @{
    grant_type = 'client_credentials'; client_id = $cliente; client_secret = "segredo-local-$cliente" }).access_token
}
Token comerciante-a | Set-Clipboard
~~~

Para o comerciante B, no passo 18, troque `comerciante-a` por `comerciante-b`.

**Informar o token:** clique em **Authorize**, cole só o token, sem `Bearer`, clique em **Authorize** e depois em **Close**. Faça isso nas duas páginas.

**Trocar de comerciante:** clique em **Authorize**, em **Logout** e cole o outro token. Também nas duas páginas.

O token fica só na memória da página, e recarregar a página o apaga. O comando `curl` que o Swagger mostra contém o token. Não o inclua em capturas de tela públicas.

## 3. Executar

Em cada operação, clique em **Try it out**, preencha e clique em **Execute**. O resultado fica em **Server response**. Abaixo dele, em **Responses**, estão só os exemplos da documentação.

O navegador mostra `150.00` como `150`. A API devolve sempre duas casas.

### Acesso

| # | Ação | Resultado esperado |
| --- | --- | --- |
| 1 | Antes de informar o token, consulte lançamentos com `inicio` e `fim` iguais a HOJE | 401 |
| 2 | Informe o token do comerciante A nas duas páginas e repita | 200, com `itens` vazio |

### Registro e reenvio

`POST /v1/lancamentos`. A lista **Examples** traz os pedidos prontos.

| # | `Idempotency-Key` | Pedido | Resultado esperado |
| --- | --- | --- | --- |
| 3 | `venda-1` | Crédito na data atual, 150,00 | 201, `situacao` `ATIVO`. **Guarde o `id`** |
| 4 | `venda-1` | O mesmo, sem mudar nada | 201, com o mesmo `id` e o cabeçalho `idempotency-replayed: true` |
| 5 | `venda-1` | Mude o valor para 151 | 409, `CONFLITO_DE_OPERACAO` |
| 6 | `compra-1` | Débito na data atual, 30,00 | 201 |
| 7 | `erro-1` | Três casas decimais | 400, `VALOR_COM_PRECISAO_EXCESSIVA` |
| 8 | `erro-2` | Data futura | 400, `DATA_FUTURA` |

### Saldo e retroativo

`GET /v1/consolidados/{data}`, na página do Consolidado. Aguarde uns 2 segundos depois de cada registro.

| # | Ação | Anterior | Créditos | Débitos | Resultado | Acumulado |
| --- | --- | --- | --- | --- | --- | --- |
| 9 | Consulte HOJE | 0 | 150 | 30 | 120 | 120 |
| 10 | Registre o exemplo "Crédito em data passada", 100,00 em 2026-12-01, com a chave `retro-1`. Consulte 2026-12-01 | 0 | 100 | 0 | 100 | 100 |
| 11 | Consulte HOJE de novo | 100 | 150 | 30 | 120 | 220 |

### Estorno

`POST /v1/lancamentos/{id}/estorno`, com o `id` do passo 3.

| # | Ação | Resultado esperado |
| --- | --- | --- |
| 12 | Estorne com a chave `estorno-1` | 201, `DEBITO` de 150, `LANCAMENTO_DE_ESTORNO`, `estornoDe` igual ao `id` do passo 3. **Guarde o `id` do estorno** |
| 13 | Estorne o mesmo lançamento com a chave `estorno-2` | 409, `LANCAMENTO_JA_ESTORNADO` |
| 14 | Estorne o estorno com a chave `estorno-3` | 409, `ESTORNO_NAO_PODE_SER_ESTORNADO` |
| 15 | Consulte o saldo de HOJE | Anterior 100, créditos 0, débitos 30, resultado -30, acumulado 70 |
| 16 | Consulte lançamentos com `inicio` e `fim` iguais a HOJE | Três itens: `ESTORNADO`, `ATIVO` e `LANCAMENTO_DE_ESTORNO` |
| 17 | Repita o passo 3, com a chave `venda-1` | 201, ainda `ATIVO`: o reenvio devolve a resposta original. A situação atual está na consulta |

### Isolamento

| # | Ação | Resultado esperado |
| --- | --- | --- |
| 18 | Troque para o comerciante B nas duas páginas. Consulte o `id` do passo 3 | 404, `LANCAMENTO_NAO_ENCONTRADO`, igual a um `id` inexistente |
| 19 | Tente estornar o mesmo `id`, com a chave `b-1` | 404 |
| 20 | Consulte os lançamentos de 2026-12-01 a HOJE e o saldo de HOJE | Lista vazia e saldo zerado |

### Consolidado fora do ar

| # | Ação | Resultado esperado |
| --- | --- | --- |
| 21 | Volte ao comerciante A. No terminal: `docker compose -p cash-flow-demonstracao kill consolidado-api consolidado-db` | Os dois contêineres param |
| 22 | Registre um crédito de 80,00 na data atual, com a chave `venda-2` | 201. O registro não depende do Consolidado |
| 23 | Consulte o saldo de HOJE, sem recarregar a página | `Failed to fetch`, porque o serviço está parado |
| 24 | No terminal: `docker compose -p cash-flow-demonstracao start --wait consolidado-db consolidado-api`. Aguarde alguns segundos e consulte de novo | Anterior 100, créditos 80, débitos 30, resultado 50, acumulado 150 |

## 4. Encerrar

~~~sh
docker compose -p cash-flow-demonstracao stop     # para e guarda os dados da demonstração
docker compose start                              # volta ao ambiente comum, com os dados de antes
~~~

Para recomeçar do zero, apague **só** a demonstração. Confira o nome do projeto antes: sem `-p cash-flow-demonstracao`, o comando apagaria os dados do ambiente comum.

~~~sh
docker compose -p cash-flow-demonstracao down -v
~~~

## 5. Alternativa com curl

Com a função `token` da seção 2, em Bash (Git Bash ou WSL no Windows):

~~~sh
A=$(token comerciante-a); B=$(token comerciante-b); HOJE=$(TZ=America/Sao_Paulo date +%F)
L=http://localhost:5001/v1/lancamentos; C=http://localhost:5002/v1/consolidados

registrar() { curl -si $L -H "Authorization: Bearer $A" -H "Content-Type: application/json" -H "Idempotency-Key: $1" -d "$2"; echo; }
estornar()  { curl -si -X POST $L/$1/estorno -H "Authorization: Bearer $A" -H "Idempotency-Key: $2"; echo; }
saldo()     { sleep 2; curl -s $C/$1 -H "Authorization: Bearer $A"; echo; }

curl -si "$L?inicio=$HOJE&fim=$HOJE"                                                   # passo 1
registrar venda-1  '{"tipo":"CREDITO","valor":150.00,"descricao":"Venda no balcao"}'    # 3, e de novo para 4 e 17
registrar venda-1  '{"tipo":"CREDITO","valor":151.00,"descricao":"Venda no balcao"}'    # 5
registrar compra-1 '{"tipo":"DEBITO","valor":30.00,"descricao":"Compra de material"}'   # 6
registrar erro-1   '{"tipo":"CREDITO","valor":10.005}'                                  # 7
registrar erro-2   '{"tipo":"CREDITO","valor":10.00,"dataEfetiva":"2099-01-01"}'        # 8
saldo $HOJE                                                                             # 9
registrar retro-1  '{"tipo":"CREDITO","valor":100.00,"dataEfetiva":"2026-12-01"}'       # 10
saldo 2026-12-01; saldo $HOJE                                                           # 10 e 11

ID=cole-aqui-o-id-do-passo-3
estornar $ID estorno-1; estornar $ID estorno-2                                          # 12 e 13
estornar cole-aqui-o-id-do-estorno estorno-3                                            # 14
saldo $HOJE; curl -s "$L?inicio=$HOJE&fim=$HOJE" -H "Authorization: Bearer $A"          # 15 e 16
curl -si $L/$ID -H "Authorization: Bearer $B"                                           # 18
~~~

Dois casos só podem ser vistos com curl. O Swagger não envia um pedido sem a chave obrigatória e não mostra as rotas internas:

~~~sh
curl -si $L -H "Authorization: Bearer $A" -H "Content-Type: application/json" -d '{"tipo":"CREDITO","valor":1}'   # 400, CHAVE_OPERACAO_AUSENTE
curl -si "http://localhost:5001/interno/v1/movimentos?depoisDe=0" -H "Authorization: Bearer $A"                  # 403
~~~

## 6. O que este roteiro não cobre

Concorrência, carga, reconstrução e movimentos defeituosos são verificados pelos testes automatizados e pelos ensaios. Veja [testes e resultados](testes-e-resultados.md).
