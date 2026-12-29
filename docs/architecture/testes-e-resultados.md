# Testes e resultados

Carga e queda medidas em 29/12/2026, no código do commit `c291b63`. Depois dele mudaram só o formato da resposta a pedidos ilegíveis e o teto da espera entre tentativas após falha, de 30 para 5 segundos. O ensaio curto de queda foi repetido no código final. As metas estão em [QST-011](drivers-e-alternativas.md#61-qst-011-metas-e-medição).

**Ambiente:** uma máquina virtual com 4 núcleos (Xeon 2,1 GHz), 15 GB de memória, Linux e Docker 29.10. Serviços, bancos, Keycloak e gerador de carga dividiram a mesma máquina.

**Como ler:** estes números são evidência para a revisão. Valem para esta máquina e estas condições, e não são garantia de comportamento em produção.

## 1. Testes automatizados

140 testes, todos aprovados, com o comando `docker compose --profile teste run --rm --build testes`.

| Suíte | Testes | Banco | Identidade |
| --- | --- | --- | --- |
| Lancamentos.Testes | 74 | PostgreSQL 18 real, com o usuário restrito | Credenciais assinadas por chave de teste |
| Consolidado.Testes | 44 | Idem | Idem |
| Sistema.Testes | 22 | Idem, um por serviço | Idem |

O Keycloak real é usado nos testes de carga, no ensaio de queda e nos exemplos do README.

## 2. Pico do consolidado

`docker compose --profile teste run --rm carga`: 50 consultas por segundo por 5 minutos, com 10 registros por segundo ao mesmo tempo.

| Medida | Resultado | Meta | Origem da meta |
| --- | --- | --- | --- |
| Consultas oferecidas | 15.000 | 15.000 | Verity, com DEC-025 |
| Perdidas | **0** (nenhuma não iniciada, com tempo esgotado, recusada ou com erro) | Até 750, ou 5% | Verity, com DEC-025 |
| Saldos incorretos | **0** | 0 | Baseline, RNF-004 |
| Atraso de consolidação | mediana 503 ms, **maior 1.053 ms**, em 285 medidas | Até 5.000 ms em todas | Projeto, DEC-013 |
| Tempo de consulta | **p95 2,5 ms**, p99 3,6 ms, maior 14,8 ms | p95 até 300 ms | Projeto |
| Tempo de registro | **p95 4,3 ms**, p99 6,7 ms, maior 29,3 ms | p95 até 500 ms | Projeto |
| Registros com falha | **0** | 0 | Baseline, RNF-001 |

Saída completa: [pico-50.txt](resultados/pico-50.txt).

**Como a perda é contada.** O total oferecido é taxa vezes duração, e não o que o gerador conseguiu enviar. Consulta não iniciada, tempo esgotado, recusa e erro são perdas.

**Como a incorreção é separada do atraso.** Quatro em cada cinco consultas leem um comerciante com 120 dias de dados fixos, e cada parcela é comparada com o valor exato. As demais leem o comerciante que está recebendo registros, e só a coerência entre as parcelas é verificada. Uma sonda, com um terceiro comerciante, registra uma operação por vez, alternando lançamento atual, retroativo e estorno. Para ela só existem dois saldos corretos: o anterior, que conta como atraso, e o novo.

**O medidor também foi testado.** Em um ensaio de 20 segundos, o serviço foi pausado por 5 segundos, e o gerador, limitado a 20 consultas simultâneas:

| Oferecidas | Atendidas | Não iniciadas | Tempo esgotado | Perda | Saldos incorretos | Maior atraso | Meta de perda |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1.000 | 767 | 193 | 40 | 23,3% | 0 | 5.670 ms | Não atingida, como esperado |

Sem contar as não iniciadas, a perda pareceria ser de 5%.

## 3. Queda e recuperação

`TAXA=10 SEGUNDOS=600 infra/ensaios/queda.sh`: serviço e banco do Consolidado mortos com SIGKILL, 10 minutos de operações em Lançamentos e religamento com 10 registros por segundo chegando.

| Medida | Resultado | Meta | Origem da meta |
| --- | --- | --- | --- |
| Operações em Lançamentos com o Consolidado morto | 6.601 certas, **0 com falha**, p95 4,4 ms | Nenhuma falha | Verity, RNF-001 |
| Movimentos consolidados na volta | 6.076 | | |
| Tempo de recuperação | **5,0 segundos** | Até 60 segundos | Projeto |
| Diferenças na conferência | **0** | 0 | Baseline, RNF-004 |

Saída completa: [queda.txt](resultados/queda.txt).

O tempo conta do comando de religar até uma sincronização nova alcançar o limite seguro. Inclui a subida do banco e do serviço.

## 4. Crescimento

O teste de pico com 100 consultas por segundo, por 1 minuto:

6.001 consultas oferecidas, nenhuma perdida, nenhum saldo incorreto, p95 de 2,0 ms e maior atraso de 1.027 ms. As mesmas metas foram atingidas. Saída completa: [pico-100.txt](resultados/pico-100.txt).

A duração foi menor que a do pico oficial. O resultado indica folga, e não o limite do sistema, que não foi procurado.

## 5. Conferência independente

Depois de cada teste, `docker compose --profile teste run --rm conferencia` refaz créditos, débitos, resultado e saldo acumulado a partir do razão, só com SQL, e compara com o Consolidado dia a dia.

| Depois de | Registros no razão | Estornos | Lacunas | Dias comparados | Diferenças |
| --- | --- | --- | --- | --- | --- |
| Pico a 50/s | 7.326 | 468 | 0 | 151 | 0 |
| Queda | 13.627 | 1.098 | 0 | 151 | 0 |
| Pico a 100/s | 14.288 | 1.118 | 0 | 151 | 0 |

## 6. O que não foi verificado

- **Volume grande.** A massa tem 120 dias por comerciante e poucos milhares de lançamentos. O efeito de 10 anos de histórico só foi medido no [experimento preliminar](evidencias/README.md), direto no banco.
- **Várias instâncias de cada serviço** com balanceador. A disputa entre consolidadores foi testada com quatro no mesmo processo.
- **Restauração real do banco de Lançamentos.** A percepção e a recusa foram testadas com uma origem simulada. O procedimento da [seção 6.4](arquitetura.md#64-restauração-do-banco-de-lançamentos) não foi ensaiado.
- **Falha do disco ou da máquina**, rede lenta e duração maior que alguns minutos.
- **Disponibilidade mensal**, que só faz sentido em produção.
- **Teste de invasão.** A segurança foi verificada pelos testes de credencial e isolamento.
