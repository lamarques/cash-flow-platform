# Testes e resultados

As seções 1 a 5 trazem medições de 29/12/2026, na versão `ea1bd93`, em um clone limpo, com as imagens compiladas sem cache e os bancos vazios. As metas estão em [QST-011](drivers-e-alternativas.md#61-qst-011-metas-e-medição).

**Ambiente:** uma máquina virtual com 4 núcleos (Xeon 2,1 GHz), 15 GB de memória, Linux e Docker 29.10. Serviços, bancos, Keycloak e gerador de carga dividiram a mesma máquina.

**Como ler:** estes números são evidência para a revisão. Valem para esta máquina e estas condições, e não são garantia de comportamento em produção.

**Validação local:** o responsável pelo projeto repetiu os testes automatizados, o pico e a queda em outra máquina. Os resultados estão em um [registro separado](validacao-local.md) e não alteram os desta página.

**Versão atual:** as seções 1 a 6 são da versão anterior ao Swagger UI e foram preservadas. A repetição na versão atual está na [seção 8](#8-repetição-na-versão-com-swagger-ui).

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
| Consultas perdidas | **0** (nenhuma não iniciada, com tempo esgotado, recusada ou com erro) | Até 750, ou 5% | Verity, com DEC-025 |
| Saldos incorretos | **0** | 0 | Baseline, RNF-004 |
| Registros oferecidos | 3.001, **todos confirmados** (nenhum não iniciado, com falha ou interrompido) | Todos | Baseline, RNF-001 |
| Medidas de atraso | 285 iniciadas, **285 concluídas** | Todas concluídas, no mínimo 50 | Projeto |
| Atraso de consolidação | mediana 495 ms, p95 991 ms, **maior 1.056 ms** | Até 5.000 ms em todas as medidas | Projeto, DEC-013 |
| Tempo de consulta | **p95 2,6 ms**, p99 3,7 ms, maior 14,6 ms | p95 até 300 ms | Projeto |
| Tempo de registro | **p95 4,6 ms**, p99 6,3 ms, maior 40,6 ms | p95 até 500 ms | Projeto |

Saída completa: [pico-50.txt](resultados/pico-50.txt). Todas as medidas de atraso: [medidas-50.csv](resultados/medidas-50.csv).

**Como a perda é contada.** O total oferecido é taxa vezes duração, e não o que o gerador conseguiu enviar. Consulta não iniciada, tempo esgotado, recusa e erro são perdas. O gerador pode iniciar uma operação a mais no limite do tempo, e ela também entra na conta.

**Como os registros são contados.** Do mesmo modo, com tolerância zero. Confirmado é o que recebeu 201 com os mesmos dados do pedido. Os tempos de resposta só existem para operações iniciadas. Por isso, devem ser lidos junto com a linha das não iniciadas.

**Como a incorreção é separada do atraso.** Quatro em cada cinco consultas leem um comerciante com 120 dias de dados fixos, e cada parcela é comparada com o valor exato. As demais leem o comerciante que está recebendo registros, e só a coerência entre as parcelas é verificada. Uma sonda, com um terceiro comerciante, registra uma operação por vez, alternando lançamento atual, retroativo e estorno. Para ela só existem dois saldos corretos: o anterior, que conta como atraso, e o novo.

### Alcance da amostra de atraso

O atraso é uma **amostra**, e não a medida de todos os movimentos.

| Aspecto | O que a amostra cobre |
| --- | --- |
| Quais movimentos | Só os da sonda: 285, de 3.286 registrados durante o pico (8,7%). O atraso dos outros 3.001 não foi medido um a um |
| Tipos de operação | 95 lançamentos atuais, 95 retroativos de 10 dias e 95 estornos |
| Comerciantes | Um, com uma operação por vez |
| Quando | Ao longo dos 5 minutos, em operação normal. Um intervalo aleatório de até 1 segundo entre as medidas evita coincidir sempre com o mesmo ponto da busca |
| Início e fim | Da resposta 201 recebida pela sonda até o relatório mostrar o efeito. Os dias consultados são o do lançamento e o atual, primeiro e último dos afetados |
| Resolução | A sonda consulta a cada 50 ms, mais o tempo das consultas. Por isso, o valor medido inclui um pequeno excesso |

O que ela **não** cobre: os dias intermediários, que saem da mesma linha de totais, mas não foram consultados; outros comerciantes; cargas maiores que a deste teste; e movimentos acumulados durante uma queda, cujo atraso inclui o tempo parado.

A sonda representa bem os demais movimentos por construção: todos passam pela mesma sequência e são aplicados em ordem, de modo que o movimento da sonda só aparece depois dos anteriores a ele, de qualquer comerciante. Isso é uma dedução a partir do desenho, e não uma medida. Pela amostra sozinha, nenhum caso acima de 5 segundos em 285 ainda é compatível com até cerca de 1% de casos acima, com 95% de confiança e supondo medidas independentes.

**Nenhuma medida é descartada.** Toda medida iniciada termina como concluída, não concluída (sem confirmação, saldo incorreto ou mais de 30 segundos) ou interrompida pelo fim do teste. As duas últimas, ou menos medidas que o mínimo, impedem a meta. O mínimo é uma a cada 6 segundos: 5 da meta e até 1 de intervalo.

## 3. Queda e recuperação

`TAXA=10 SEGUNDOS=600 infra/ensaios/queda.sh`: serviço e banco do Consolidado mortos com SIGKILL, 10 minutos de operações em Lançamentos e religamento com 10 registros por segundo chegando.

| Medida | Resultado | Meta | Origem da meta |
| --- | --- | --- | --- |
| Operações em Lançamentos com o Consolidado morto | 6.600 oferecidas, **6.600 certas**, nenhuma não iniciada, p95 4,5 ms | Nenhuma falha | Verity, RNF-001 |
| Movimentos consolidados na volta | 6.074 | | |
| Tempo de recuperação | **5,0 segundos** | Até 60 segundos | Projeto |
| Operações durante a volta | 331 oferecidas, **331 certas** | Nenhuma falha | Verity, RNF-001 |
| Diferenças na conferência | **0** | 0 | Baseline, RNF-004 |

Saída completa: [queda.txt](resultados/queda.txt).

As 6.600 operações são registros, estornos e consultas de lançamentos. O tempo de recuperação conta do comando de religar até uma sincronização nova alcançar o limite seguro. Inclui a subida do banco e do serviço. Foi medido uma vez nesta condição.

## 4. Crescimento

O teste de pico com 100 consultas por segundo, por 1 minuto:

6.001 consultas oferecidas, nenhuma perdida, nenhum saldo incorreto e p95 de 2,0 ms. Os 600 registros oferecidos foram confirmados. Nas 57 medidas de atraso, todas concluídas, a maior foi de 1.037 ms. As mesmas metas foram atingidas. Saída completa: [pico-100.txt](resultados/pico-100.txt).

A duração foi menor que a do pico oficial. O resultado indica folga, e não o limite do sistema, que não foi procurado.

## 5. Conferência independente

Depois de cada teste, `docker compose --profile teste run --rm conferencia` verifica a integridade só com SQL, sem código dos serviços, em duas partes:

1. **Operação por operação.** A carga anota cada confirmação recebida, com os dados enviados, o identificador e o horário devolvidos. A conferência procura cada uma no razão pelo identificador e compara comerciante, chave, tipo, valor, data, descrição, vínculo do estorno e horário. Também aponta registros que nenhuma confirmação explica.
2. **Totais.** Refaz créditos, débitos, resultado e saldo acumulado a partir do razão e compara com o Consolidado, dia a dia.

| Depois de | Lançamentos confirmados | Ausentes | Com dados diferentes | Sem confirmação | Registros no razão | Lacunas | Dias comparados | Diferenças |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Pico a 50/s | 3.586 | 0 | 0 | 0 | 3.586 | 0 | 151 | 0 |
| Queda | 9.887 | 0 | 0 | 0 | 9.887 | 0 | 151 | 0 |
| Pico a 100/s | 10.544 | 0 | 0 | 0 | 10.544 | 0 | 151 | 0 |

Os números se acumulam, porque os três testes usaram os mesmos bancos. A primeira parte cobre as operações da carga. Um registro feito à mão só entra na segunda.

## 6. Verificação dos medidores

Um medidor que nunca acusa não é evidência. Cada um foi testado com um defeito provocado. Os ensaios têm 20 segundos e foram feitos durante a construção dos roteiros, exceto o primeiro, repetido na versão medida.

| Defeito provocado | O que foi acusado |
| --- | --- |
| Consolidado pausado por 5 s, com 20 consultas simultâneas no máximo | 197 de 1.000 consultas não iniciadas e 40 com tempo esgotado: perda de 23,7%. Meta não atingida. Sem contar as não iniciadas, a perda pareceria ser de 5% |
| Lançamentos pausado por 5 s, com 5 registros simultâneos no máximo | 45 de 200 registros não iniciados, nenhum com falha. Meta não atingida |
| Lançamentos pausado por 3 s, no roteiro usado durante a queda | 63 de 440 operações não iniciadas, nenhuma com falha. Meta não atingida |
| Consolidado parado no meio do teste | 1 medida de atraso não concluída. Meta não atingida |
| O mesmo, com o encerramento do gerador reduzido a 1 s | 1 medida de atraso interrompida. Meta não atingida |
| Valores trocados no banco entre dois lançamentos do mesmo dia | 2 lançamentos com dados diferentes. Os totais continuavam iguais |
| Um lançamento substituído no banco por outro igual, com outro id | 1 ausente e 1 sem confirmação. Os totais continuavam iguais |

## 7. O que não foi verificado

- **Atraso de cada movimento.** Foi medida uma amostra, com o alcance descrito na [seção 2](#alcance-da-amostra-de-atraso).
- **Repetição estatística.** Os testes oficiais foram executados uma vez na versão final. Uma execução anterior, antes de dois pequenos ajustes nos serviços, deu resultados próximos. A [validação local](validacao-local.md) acrescenta uma execução em outra máquina, com máximos maiores.
- **Volume grande.** A massa tem 120 dias por comerciante e poucos milhares de lançamentos. O efeito de 10 anos de histórico só foi medido no [experimento preliminar](evidencias/README.md), direto no banco.
- **Várias instâncias de cada serviço** com balanceador. A disputa entre consolidadores foi testada com quatro no mesmo processo.
- **Restauração real do banco de Lançamentos.** A percepção e a recusa foram testadas com uma origem simulada. O procedimento da [seção 6.4](arquitetura.md#64-restauração-do-banco-de-lançamentos) não foi ensaiado.
- **Falha do disco ou da máquina**, rede lenta e duração maior que alguns minutos.
- **Disponibilidade mensal**, que só faz sentido em produção.
- **Teste de invasão.** A segurança foi verificada pelos testes de credencial e isolamento.

## 8. Repetição na versão com Swagger UI

Depois das medições acima, os serviços ganharam a página de demonstração com [Swagger UI](homologacao-no-navegador.md), desligada por padrão. Como o código mudou, os testes foram repetidos no mesmo dia, em uma máquina virtual semelhante (4 núcleos Xeon 2,3 GHz, 15 GB), com o ambiente comum e o recurso desligado.

**Candidata avaliada:** commit `f9b9f8e`. Os ensaios foram executados pouco antes do commit, sobre os mesmos arquivos. O Git confirma: `git rev-parse f9b9f8e:src f9b9f8e:infra f9b9f8e:tests` devolve os identificadores anotados na execução, que começam por `f9af15a1`, `3fd0fcf7` e `90db84f4`. Depois dela mudou só a documentação.

**A carga foi medida com o Swagger UI desligado**, que é a configuração padrão. Não há medição de carga com ele ligado.

| Medida | Resultado | Meta |
| --- | --- | --- |
| Testes automatizados | **147 aprovados**: os 140 anteriores e 7 sobre o Swagger UI | Todos |
| Consultas no pico | 15.001 oferecidas, **0 perdidas**, p95 2,1 ms, maior 9,8 ms | Perda até 5% (Verity), p95 até 300 ms (projeto) |
| Saldos incorretos | **0** | 0 |
| Registros no pico | 3.000 oferecidos, **todos confirmados**, p95 3,5 ms, maior 44,9 ms | Todos, p95 até 500 ms (projeto) |
| Atraso de consolidação | 287 medidas, todas concluídas: mediana 575 ms, p95 1.003 ms, **maior 1.055 ms** | Até 5.000 ms (projeto) |
| Consolidado morto por 10 minutos | 6.601 operações oferecidas, **todas certas** | Nenhuma falha |
| Recuperação | 6.073 movimentos em **4,5 segundos** | Até 60 segundos (projeto) |
| Pico a 100/s por 1 minuto | 6.000 oferecidas, **0 perdidas**, maior atraso 1.032 ms | As mesmas |
| Conferência, ao fim de tudo | 10.547 lançamentos confirmados: **0 ausentes, 0 diferentes**, 0 lacunas, 152 dias sem diferença | 0 |

Saídas completas: [pico-50.txt](resultados/com-swagger/pico-50.txt), [medidas-50.csv](resultados/com-swagger/medidas-50.csv), [queda.txt](resultados/com-swagger/queda.txt) e [pico-100.txt](resultados/com-swagger/pico-100.txt).

O [alcance da amostra](#alcance-da-amostra-de-atraso) e as [limitações](#7-o-que-não-foi-verificado) valem também aqui. A [validação local](validacao-local.md) do responsável foi feita na versão anterior ao Swagger UI.

### Verificação no navegador

O [roteiro](homologacao-no-navegador.md) também foi executado de forma automatizada, em um Chrome real, com cliques e preenchimento nas duas páginas e contra as APIs reais: 27 verificações, nenhuma falha. A página não acessou nenhum endereço externo. Os comandos de PowerShell foram testados em Linux, e não no Windows. Isso não é a homologação funcional, que cabe ao responsável.
