# Cash Flow Platform

Controle de fluxo de caixa para comerciantes: registro de créditos e débitos e relatório do saldo diário consolidado. É a solução do desafio técnico de arquitetura de software da Verity, em C#.

- [Como funciona](#como-funciona)
- [Executar localmente](#executar-localmente)
- [Experimentar](#experimentar)
- [Testes](#testes)
- [Operação](#operação)
- [Limites e evoluções](#limites-e-evoluções)
- [Documentação](#documentação)

## Como funciona

~~~mermaid
flowchart LR
    C([Comerciante]) -->|registra, estorna, consulta| L[Serviço de Lançamentos]
    C -->|consulta o saldo do dia| D[Serviço do Consolidado]
    D -->|busca movimentos novos, a cada 1 s| L
    L --> LB[(Banco de<br/>Lançamentos)]
    D --> DB[(Banco do<br/>Consolidado)]
    I[Provedor de identidade] -.->|credenciais| C
    K[Cadastro de comerciantes<br/>domínio externo, não implementado] -.-> I
~~~

1. O **Serviço de Lançamentos** grava cada crédito, débito ou estorno em um razão que só recebe inserções. Todo registro ganha um número de sequência, na ordem em que foi confirmado e sem lacunas.
2. O **Serviço do Consolidado** busca os movimentos novos, em ordem, e soma nos totais de cada dia. Os totais e a posição lida mudam na mesma transação. Por isso, uma queda não perde nem repete nada.
3. O relatório calcula o saldo a partir dos totais: saldo anterior, créditos, débitos, resultado do dia e saldo acumulado.

**Se o Consolidado cair, os lançamentos continuam.** O Serviço de Lançamentos nem sabe que ele existe. Quando volta, o Consolidado retoma da posição em que parou.

Três comportamentos que podem surpreender:

- **O saldo tem um pequeno atraso.** O relatório informa a última sincronização e avisa que movimentos confirmados podem ainda não constar.
- **O saldo de um dia passado pode mudar.** Um lançamento retroativo ou um estorno conta na data efetiva e altera o saldo acumulado dos dias seguintes.
- **A soma do histórico não é igual aos totais quando há estornos.** O lançamento estornado e o seu estorno continuam no histórico, mas nenhum dos dois entra nos totais.

O motivo de cada escolha, com as alternativas descartadas, está nos [ADRs](docs/architecture/adr/README.md).

## Executar localmente

**Requisito:** Docker com Compose v2 e cerca de 2 GB de memória livres. O .NET não é necessário. As portas 5001, 5002 e 8080 precisam estar livres.

~~~sh
git clone https://github.com/lamarques/cash-flow-platform.git
cd cash-flow-platform
docker compose up -d --build --wait
~~~

O comando termina quando os cinco contêineres estão prontos. A primeira vez baixa as imagens e compila, o que leva alguns minutos.

| Endereço | O que é |
| --- | --- |
| http://localhost:5001 | Serviço de Lançamentos |
| http://localhost:5002 | Serviço do Consolidado |
| http://localhost:8080 | Keycloak, o provedor de identidade (`admin` / `admin-local`) |

Para parar: `docker compose down`. Para apagar também os dados: `docker compose --profile teste down -v`.

> As senhas e os segredos deste repositório são exemplos públicos, e o ambiente usa HTTP. Servem só para demonstração local.

## Experimentar

Os comandos usam um terminal Bash. No Windows, use o Git Bash ou o WSL. Há dois comerciantes de exemplo, `comerciante-a` e `comerciante-b`.

**1. Obter a credencial.** Ela vale 15 minutos.

~~~sh
credencial() {
  curl -s http://localhost:8080/realms/cash-flow/protocol/openid-connect/token \
    -d grant_type=client_credentials -d client_id=$1 -d client_secret=segredo-local-$1 |
    sed 's/.*"access_token":"\([^"]*\)".*/\1/'
}
A=$(credencial comerciante-a)
~~~

**2. Registrar um crédito e um débito.** `Idempotency-Key` identifica a operação: repetir o comando com a mesma chave devolve o mesmo resultado, sem registrar de novo. Sem `dataEfetiva`, vale a data atual em São Paulo.

~~~sh
curl -i http://localhost:5001/v1/lancamentos -H "Authorization: Bearer $A" \
  -H "Content-Type: application/json" -H "Idempotency-Key: venda-1" \
  -d '{"tipo":"CREDITO","valor":150.00,"descricao":"Venda no balcao"}'

curl -i http://localhost:5001/v1/lancamentos -H "Authorization: Bearer $A" \
  -H "Content-Type: application/json" -H "Idempotency-Key: compra-1" \
  -d '{"tipo":"DEBITO","valor":30.00}'
~~~

**3. Consultar o saldo do dia.** O total mostra 150,00 de créditos, 30,00 de débitos e resultado de 120,00. Logo depois de subir o ambiente, a primeira sincronização leva alguns segundos, e até lá a resposta é 503.

~~~sh
HOJE=$(TZ=America/Sao_Paulo date +%F)
sleep 5
curl -s http://localhost:5002/v1/consolidados/$HOJE -H "Authorization: Bearer $A"
~~~

**4. Estornar o crédito e ver o histórico.** O estorno não apaga nada: o original passa a `ESTORNADO`, e o estorno aparece ao lado dele.

~~~sh
ID=$(curl -s "http://localhost:5001/v1/lancamentos?inicio=$HOJE&fim=$HOJE" -H "Authorization: Bearer $A" |
  sed 's/.*"itens":\[{"id":"\([^"]*\)".*/\1/')
curl -i -X POST http://localhost:5001/v1/lancamentos/$ID/estorno -H "Authorization: Bearer $A" -H "Idempotency-Key: estorno-1"
curl -s "http://localhost:5001/v1/lancamentos?inicio=$HOJE&fim=$HOJE" -H "Authorization: Bearer $A"
~~~

**5. Tentar ver o lançamento como outro comerciante.** A resposta é 404, igual à de um lançamento que não existe.

~~~sh
curl -i http://localhost:5001/v1/lancamentos/$ID -H "Authorization: Bearer $(credencial comerciante-b)"
~~~

**6. Derrubar o Consolidado e continuar registrando.**

~~~sh
docker compose kill consolidado-api consolidado-db
curl -i http://localhost:5001/v1/lancamentos -H "Authorization: Bearer $A" \
  -H "Content-Type: application/json" -H "Idempotency-Key: venda-2" -d '{"tipo":"CREDITO","valor":80.00}'
docker compose up -d --wait
sleep 2
curl -s http://localhost:5002/v1/consolidados/$HOJE -H "Authorization: Bearer $A"
~~~

### No navegador, com Swagger UI

O ambiente de demonstração acrescenta uma página para usar cada API. Ele tem volumes próprios, e os dados do ambiente comum são preservados.

~~~sh
docker compose stop
docker compose -f docker-compose.yml -f docker-compose.demonstracao.yml up -d --build --wait
~~~

- http://localhost:5001/swagger: registrar, estornar e consultar lançamentos
- http://localhost:5002/swagger: consultar o saldo do dia

Obtenha o token como no passo 1, clique em **Authorize** e cole-o. O [roteiro de homologação](docs/architecture/homologacao-no-navegador.md) traz os comandos para Bash e PowerShell, a troca de comerciante e o resultado esperado de cada passo. No ambiente comum, o Swagger UI fica desligado.

O formato completo dos pedidos, das respostas e dos erros está em [dados e contratos](docs/architecture/dados-e-contratos.md).

## Testes

~~~sh
docker compose --profile teste run --rm --build testes
~~~

São 147 testes automatizados, contra PostgreSQL real. Com o SDK do .NET 10 e o Docker, `dotnet test` faz o mesmo.

| Suíte | O que verifica |
| --- | --- |
| `Lancamentos.Testes` | Regras, idempotência, estorno, consulta e concorrência |
| `Consolidado.Testes` | Relatório, páginas incompletas, falhas, disputa entre instâncias e reconstrução |
| `Sistema.Testes` | Os dois serviços juntos: cenário de integridade, quedas, credenciais, isolamento e Swagger UI |

Testes de carga e de queda, com o ambiente no ar:

~~~sh
docker compose --profile teste run --rm carga                    # pico: 50 consultas/s por 5 minutos
docker compose --profile teste run --rm -e SEGUNDOS=30 carga     # o mesmo, mais curto
infra/ensaios/queda.sh                                           # mata o Consolidado, registra e mede a volta
docker compose --profile teste run --rm conferencia              # procura cada operação confirmada e refaz os saldos
~~~

Resultado de 29/12/2026, em uma máquina virtual de 4 núcleos com todos os componentes juntos:

| Medida | Resultado | Meta |
| --- | --- | --- |
| Consultas perdidas no pico, em 15.000 oferecidas | 0 | Até 5%, da Verity |
| Saldos incorretos | 0 | 0 |
| Lançamentos confirmados na carga e ausentes ou diferentes no banco, em 10.544 | 0 | 0 |
| Maior atraso do consolidado, em 285 medidas por amostragem | 1,1 s | 5 s, do projeto |
| Falhas em Lançamentos com o Consolidado morto por 10 minutos | 0 | 0 |
| Recuperação de 6.074 movimentos | 5,0 s | 60 s, do projeto |

O responsável pelo projeto repetiu os testes automatizados, o pico e a queda na própria máquina, também sem perdas nem diferenças. Lá, o maior atraso foi de 2,5 s, a consulta mais lenta levou 1,6 s e a recuperação, 8,2 s. O registro está em [validação local](docs/architecture/validacao-local.md).

As duas medições são anteriores ao Swagger UI. Na versão atual, os testes foram repetidos com ele desligado, com as mesmas metas atingidas: [seção 8 dos resultados](docs/architecture/testes-e-resultados.md#8-repetição-na-versão-com-swagger-ui).

As condições e o que **não** foi verificado estão em [testes e resultados](docs/architecture/testes-e-resultados.md).

## Operação

A situação da consolidação mostra a posição, o atraso e um eventual bloqueio. Ela exige a credencial de operação:

~~~sh
curl -s http://localhost:5002/interno/v1/consolidacao -H "Authorization: Bearer $(credencial operacao)"
~~~

Se um movimento não puder ser aplicado, a consolidação **para** e informa o motivo, em vez de seguir com um saldo errado. Ela tenta de novo a cada 30 segundos.

Para refazer os totais a partir do razão:

~~~sh
docker compose exec consolidado-api dotnet Consolidado.Api.dll reconstruir
~~~

O relatório responde 503 até a releitura terminar. **Reconstruir não recupera lançamentos perdidos.** Se o banco de Lançamentos foi restaurado de uma cópia, leia antes a [seção 6.4 da arquitetura](docs/architecture/arquitetura.md#64-restauração-do-banco-de-lançamentos).

## Limites e evoluções

O que esta entrega não faz:

- **Uma instância de cada componente.** Redundância, réplica de banco, cópia de segurança, TLS e cofre de segredos estão desenhados, mas não implementados.
- **Sem revogação imediata.** Uma credencial emitida continua aceita por até 15 minutos.
- **Um movimento defeituoso atrasa o saldo de todos os comerciantes.** Nenhum saldo fica errado, mas todos envelhecem até a correção.
- **Sem exportação de métricas.** O atraso está na consulta de situação e nos registros técnicos.
- **Cadastro de comerciantes fora do escopo.** Os comerciantes de exemplo já vêm no Keycloak, e cada um usa uma credencial de aplicação, sem tela de login.

Evoluções previstas: consolidação isolada por comerciante, métricas e alertas em formato padrão, limite de uso na borda, fechamento mensal intermediário se o histórico crescer e um broker se surgir outro consumidor. As de produto estão no [PRD](docs/product/prd.md#evoluções-futuras).

## Documentação

| Documento | Para quê |
| --- | --- |
| [Produto](docs/product/README.md) | Problema, requisitos, regras e critérios de aceite |
| [Arquitetura](docs/architecture/arquitetura.md) | Desenho da solução, fluxos, segurança, falhas e riscos |
| [Decisões (ADRs)](docs/architecture/adr/README.md) | As dez decisões, com alternativas e consequências |
| [Drivers e alternativas](docs/architecture/drivers-e-alternativas.md) | A avaliação completa que levou às decisões e as metas |
| [Dados e contratos](docs/architecture/dados-e-contratos.md) | Modelo de dados, APIs e contrato de integração |
| [Rastreabilidade](docs/architecture/rastreabilidade.md) | Do requisito ao teste |
| [Homologação no navegador](docs/architecture/homologacao-no-navegador.md) | Roteiro com Swagger UI e resultados esperados |
| [Validação manual e homologação](docs/architecture/validacao-manual.md) | Evidências, limites e aceite formal de 30/12/2026 |
| [Testes e resultados](docs/architecture/testes-e-resultados.md) | O que foi medido, em que condições e com que limites |
| [Validação local](docs/architecture/validacao-local.md) | A repetição dos testes pelo responsável, em outra máquina |

~~~text
src/Lancamentos.Api/    Dominio, Aplicacao, Infraestrutura, Api
src/Consolidado.Api/    Dominio, Aplicacao, Infraestrutura, Api
src/Plataforma.Web/     credenciais, erros e saúde, iguais nos dois serviços
tests/                  testes automatizados
infra/                  SQL dos bancos, identidade, carga, ensaio e conferência
~~~
