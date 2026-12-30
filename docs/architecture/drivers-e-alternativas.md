# Drivers arquiteturais e avaliação de alternativas

Status: Direcionamento homologado por Rogério Lamarques em 29/12/2026, após parecer favorável da revisão independente. A revisão independente da implementação foi favorável. Em 30/12/2026, Rogério Lamarques homologou a solução para entrega e autorizou a integração à branch main, com as ressalvas descritas no [registro de homologação](validacao-manual.md).
Este documento registra a avaliação que levou às decisões, feita antes da implementação. A solução está em [arquitetura.md](arquitetura.md), e o que foi medido nela, em [testes e resultados](testes-e-resultados.md).
Fonte: [baseline de produto 1.0](../product/README.md) e o enunciado da Verity.

Prefixos novos: `DRV` (driver), `INV` (invariante), `RAR` (risco arquitetural) e `DA` (decisão arquitetural). Os demais códigos são os da documentação de produto. As DA estão detalhadas nos [ADRs](adr/README.md).

## 1. Resumo da recomendação

Dois serviços em C#, cada um com seu próprio PostgreSQL. O Lançamentos grava um razão que só recebe inserções. O Consolidado busca os movimentos novos no Lançamentos, em ordem, e mantém os totais de cada dia. O Lançamentos não conhece nem chama o Consolidado.

~~~mermaid
flowchart LR
    C[Comerciante] -->|registra, estorna, consulta| L[Serviço de Lançamentos]
    C -->|consulta o saldo diário| D[Serviço do Consolidado]
    D -->|busca movimentos novos, em ordem| L
    L --> LB[(Banco de Lançamentos)]
    D --> DB[(Banco do Consolidado)]
    I[Provedor de identidade] -.->|chaves públicas| L
    I -.->|chaves públicas| D
    K[Cadastro de comerciantes<br/>domínio externo] -.->|referência do comerciante| I
~~~

A figura é um esboço. Os diagramas C4 estão em [arquitetura.md](arquitetura.md#2-visão-c4).

## 2. Drivers arquiteturais

### 2.1 Requisitos arquiteturalmente significativos

Prioridade: **A** define a estrutura, **B** influencia decisões, **C** é atendida dentro da estrutura escolhida.

| ID | Driver | Produto | Prioridade | O que obriga |
| --- | --- | --- | --- | --- |
| DRV-01 | O registro, o estorno e a consulta de lançamentos funcionam com o consolidado parado | RNF-001, OBJ-003, CA-005 | A | Nenhuma chamada do Lançamentos ao Consolidado e nenhum recurso compartilhado que caia junto |
| DRV-02 | Zero perda e zero repetição, no histórico e nos totais | RNF-004, RN-004, CA-006, CA-031 | A | Gravação atômica, integração sem lacunas e efeito único na consolidação |
| DRV-03 | O consolidado se recupera sozinho e reflete tudo o que foi confirmado durante a falha | RF-004, CA-006, CA-031 | A | Os movimentos precisam ficar guardados até serem consolidados |
| DRV-04 | 50 consultas por segundo por 5 minutos, com até 5% de perda | RNF-002, RNF-003, DEC-025, CA-007 | A | Leitura barata, sem recalcular o histórico a cada consulta |
| DRV-05 | Movimentos retroativos e estornos mudam o saldo acumulado de todos os dias seguintes | RN-006, RN-020, CA-016, CA-017, CA-027 | A | A escolha entre guardar ou calcular o saldo acumulado |
| DRV-06 | Efeito visível em até 5 segundos, em operação normal | RNF-008, DEC-024, CA-018 | B | Consolidação contínua, não em lote diário |
| DRV-07 | Reenvio devolve o resultado original; dados diferentes geram conflito | RN-013, DEC-023, CA-014, CA-030, CA-032 | A | Identificação de operação gravada junto com o lançamento |
| DRV-08 | Dados isolados por comerciante e acesso só para quem se identifica | RNF-005, RNF-009, RN-011, CA-008, CA-015, CA-025 | A | O comerciante vem de uma credencial verificada, nunca do que o pedido informa |
| DRV-09 | O cadastro externo não pode parar o registro | DEP-001, RIS-009, QST-015 | B | Nenhuma consulta ao cadastro a cada lançamento |
| DRV-10 | Suportar crescimento, recuperar-se e ser monitorado | RNF-006, RNF-007, QST-011 | B | Serviços sem estado local, sinais de saúde e métrica do atraso |
| DRV-11 | O relatório informa a última atualização, sem prometer completude | RN-012, DEC-028, CA-013 | C | O Consolidado precisa saber até onde leu |
| DRV-12 | Execução local completa, só com o README e sem contratar serviços | DEC-029, ENT-005 | A | Poucos componentes, todos gratuitos e em contêiner |
| DRV-13 | Entrega em 30/12/2026, com itens eliminatórios | RES-003, RES-004, RIS-006 | A | Cada componente adicional disputa tempo com testes e README |

### 2.2 Restrições

| Restrição | Natureza | Origem |
| --- | --- | --- |
| C#; repositório público no GitHub; testes, desenho e README | Técnica, eliminatória | RES-001, RES-002, RES-004 |
| Serviço de lançamentos e serviço do consolidado | Técnica, explícita | RES-005 |
| Prazo de 30/12/2026 | Projeto | RES-003 |
| Tudo local, sem serviço contratado | Projeto | DEC-029 |
| Só BRL com duas casas; dia de negócio em America/Sao_Paulo | Negócio | DEC-020, DEC-021 |
| Sem interface visual, sem cadastro de comerciantes, sem fechamento de caixa | Negócio | DEC-027, DEC-009, DEC-011 |

### 2.3 Dependências externas

| Dependência | Uso | Se parar |
| --- | --- | --- |
| Cadastro de comerciantes (DEP-001) | Atribui a referência do comerciante | Ver DA-09. O registro continua para quem já é reconhecido |
| Provedor de identidade (criado por DA-08) | Emite as credenciais | Quem já tem credencial válida continua. Novas credenciais não são emitidas |

### 2.4 Invariantes do domínio financeiro

São condições que nenhum caminho do sistema pode violar, inclusive com concorrência e falha.

| ID | Invariante | Produto | Onde será garantida |
| --- | --- | --- | --- |
| INV-01 | Os dados originais de um lançamento confirmado nunca mudam nem são apagados | RN-008, RN-021 | Banco: o usuário da aplicação só pode inserir e ler |
| INV-02 | Uma operação identificada gera no máximo um registro por comerciante | RN-013 | Banco: unicidade de comerciante e identificação |
| INV-03 | Um lançamento tem no máximo um estorno, mesmo com pedidos simultâneos | RN-016, CA-019 | Banco: unicidade da referência ao original |
| INV-04 | Um estorno não é estornado | RN-017 | Domínio |
| INV-05 | O estorno tem o comerciante, o valor e a data efetiva do original, e o tipo oposto | RN-008, RN-015, RN-022 | Domínio: os dados são copiados, nunca informados |
| INV-06 | Valor maior que zero, em BRL, com até duas casas, sem arredondamento | RN-005, RN-010 | Domínio e tipo decimal exato no banco |
| INV-07 | A data efetiva nunca é futura em America/Sao_Paulo | RN-009 | Domínio, com relógio substituível nos testes |
| INV-08 | Cada movimento altera os totais uma única vez | RN-004 | Consolidado: totais e posição de leitura gravados na mesma transação |
| INV-09 | Total do dia é a soma dos ativos. O estorno retira o valor original e nada soma no lado oposto | RN-003, RN-018 | Consolidado |
| INV-10 | Saldo acumulado do dia é a soma dos resultados até aquele dia | RN-006, RN-014 | Consolidado: calculado, não digitado nem ajustado |
| INV-11 | Nenhum dado de um comerciante compõe resposta ou cálculo de outro | RN-011 | Filtro obrigatório vindo da credencial |

INV-02 e INV-03 ficam no banco porque uma verificação só no código falha quando dois pedidos chegam juntos.

## 3. Atributos de qualidade

### 3.1 Cenários

Cada cenário diz o que acontece e como se comprova. As metas marcadas como "projeto" são propostas de [QST-011](#61-qst-011-metas-e-medição).

| Atributo | Estímulo | Resposta esperada | Medida |
| --- | --- | --- | --- |
| Integridade | O Consolidado cai no meio da aplicação de um grupo de movimentos | Ao voltar, retoma do último ponto confirmado | Zero diferenças nas seis condições de RNF-004 |
| Integridade | Dois pedidos de estorno do mesmo lançamento ao mesmo tempo | Um é confirmado, o outro é recusado | CA-019 com pedidos concorrentes |
| Disponibilidade | O Consolidado e o banco dele são desligados | Registro, estorno e consulta continuam | CA-005, CA-031 |
| Desempenho | 50 consultas por segundo por 5 minutos | Respostas corretas | Perda de até 5% (Verity). p95 de até 300 ms (projeto) |
| Atualidade | Um lançamento é confirmado | O efeito aparece em todos os dias afetados | Até 5 segundos (DEC-013) |
| Recuperação | O Consolidado volta depois de 10 minutos parado | Processa o acumulado sem intervenção | Até 60 segundos (projeto) |
| Segurança | Um comerciante tenta alcançar dados de outro | Acesso negado, sem revelar que o dado existe | CA-008, CA-025 |
| Executabilidade | Um avaliador clona o repositório em máquina limpa | O sistema sobe só com o README | ENT-005 |

Ordem de prioridade proposta quando houver conflito: integridade, disponibilidade do registro, segurança e isolamento, simplicidade, desempenho do consolidado, atualidade do saldo.

### 3.2 Conflitos entre atributos

| Conflito | Posição proposta | Consequência aceita |
| --- | --- | --- |
| Disponibilidade do registro e saldo sempre atual | Prevalece o registro (HIP-002, OBJ-003) | O saldo pode atrasar, e o relatório informa a última atualização |
| Integridade e disponibilidade do consolidado: um movimento que não pode ser aplicado | A consolidação para e alerta, em vez de pular o movimento | O saldo envelhece até a correção, mas nunca fica errado em silêncio |
| Proteção contra excesso de uso e limite de perda | Recusar consulta válida conta como perda (DEC-025) | O limite por comerciante fica desenhado, fora desta entrega |
| Validação local da credencial e revogação imediata | Validação local, com duração de 15 minutos | Uma credencial já emitida continua aceita até expirar. É um risco do modelo (RAR-08), não uma garantia de revogação |
| Leitura rápida e custo de um movimento retroativo | Guardar totais por dia e somar na leitura (DA-04) | A leitura cresce com o número de dias, de forma limitada e medida |
| Alta disponibilidade e execução local simples | Uma instância de cada componente no ambiente local | A redundância fica representada na arquitetura, sem demonstração |

### 3.3 Riscos arquiteturais

| ID | Risco | Prob. | Impacto | Resposta |
| --- | --- | --- | --- | --- |
| RAR-01 | A leitura dos movimentos pular um registro que confirmou fora de ordem | Alta, se não tratada | Alto | Sequência controlada na transação (DA-03). O leitor também recusa página com lacuna. Verificado em experimento |
| RAR-02 | Um movimento defeituoso parar a atualização do saldo de **todos** os comerciantes | Baixa | Alto | Bloquear em vez de pular: saldo antigo é preferível a saldo errado. Identificação da posição, alerta, retomada automática e reconstrução ([ADR-0010](adr/0010-bloqueio-diante-de-movimento-defeituoso.md)) |
| RAR-03 | O Consolidado sobrecarregar o Lançamentos ao recuperar atraso | Baixa | Alto | Um leitor por vez e páginas de até 500 movimentos |
| RAR-04 | O reenvio depois da meia-noite, sem data informada, parecer um pedido diferente | Média | Médio | Comparar o pedido como foi enviado, antes de preencher a data (DA-06) |
| RAR-05 | A máquina do avaliador não suportar todos os contêineres | Média | Alto | Limitar o número de contêineres e testar em máquina limpa |
| RAR-06 | Prazo insuficiente | Alta | Alto | Alcance fechado na [seção 7](#7-o-que-entra-nesta-entrega) |
| RAR-07 | Restaurar o banco de Lançamentos para um ponto anterior ao que o Consolidado já leu | Baixa | Alto | O Consolidado percebe pelo limite ou pelo id do último movimento, e bloqueia. Reconstruir não recupera o que a origem perdeu ([seção 6.4](arquitetura.md#64-restauração-do-banco-de-lançamentos)) |
| RAR-08 | Credencial emitida antes da desativação continuar aceita por até 15 minutos | Média | Médio | Risco aceito e declarado do modelo de validação local (DA-09) |
| RAR-09 | Provedor de identidade fora do ar por mais de 15 minutos parar a consolidação, porque o Consolidado não renova a própria credencial | Baixa | Médio | O registro segue para quem tem credencial válida. A consolidação retoma sozinha |
| RAR-10 | A seção crítica da sequência limitar a vazão de registro | Baixa | Médio | Medida em 1.200 a 1.700 registros por segundo no experimento, contra 10 por segundo da carga de referência. Gatilho de revisão em DA-03 |

## 4. Quadro das decisões

Direcionamento homologado por Rogério em 29/12/2026.

| ID | Decisão | Recomendação | Confiança | Custo de mudar depois |
| --- | --- | --- | --- | --- |
| DA-01 | Organização dos serviços | Dois serviços independentes, em um só repositório | Alta | Alto |
| DA-02 | Propriedade dos dados | Um banco por serviço, em instâncias separadas | Alta | Médio |
| DA-03 | Integração | O Consolidado busca os movimentos por HTTP, em sequência controlada, sem broker | Alta | Médio |
| DA-04 | Cálculo do saldo acumulado | Totais por dia guardados e acumulado somado na leitura | Alta, com medição | Baixo |
| DA-05 | Razão e situação do lançamento | Só inserções. A situação é deduzida da existência do estorno | Alta | Alto |
| DA-06 | Idempotência | Identificação obrigatória, gravada no próprio lançamento, sem prazo | Alta | Médio |
| DA-07 | Plataforma e banco | .NET 10 e PostgreSQL | Alta | Médio |
| DA-08 | Identidade (QST-010) | OAuth 2.0 com token JWT. Keycloak no ambiente local | Média-alta | Baixo |
| DA-09 | Cadastro indisponível (QST-015) | Confiar na referência que vem na credencial | Alta | Baixo |
| DA-10 | Metas e medição (QST-011) | Quadro da [seção 6.1](#61-qst-011-metas-e-medição) | Média | Baixo |
| DA-11 | Alcance da entrega | Quadro da [seção 7](#7-o-que-entra-nesta-entrega) | Média-alta | Baixo |

## 5. Avaliação das alternativas

### DA-01: organização dos serviços

Drivers: DRV-01, DRV-04, DRV-12, DRV-13, RES-005.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| A. Um processo com dois módulos | Mais simples de rodar e testar. Consistência imediata | Uma falha de memória ou de processo no consolidado derruba o registro. Não demonstra RNF-001. Contraria a leitura natural de RES-005 |
| **B. Dois serviços** | Falham, escalam e são publicados em separado. Corresponde às duas responsabilidades do enunciado | Exige integração e consistência eventual |
| C. Três ou mais: registro, consulta, consolidação e relatório | Escala cada parte em separado | Nenhum requisito pede isso. Mais componentes para operar e entregar |

**Recomendação: B.** RNF-001 é um requisito de isolamento de falha, e só o processo separado o garante por construção. Dentro do Consolidado, a consolidação e o relatório ficam no mesmo processo: a 50 consultas por segundo não há disputa que justifique separá-los. Eles serão módulos distintos, para permitir a separação depois.

### DA-02: propriedade dos dados

Drivers: DRV-01, DRV-02, DRV-04.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| A. O Consolidado lê as tabelas do Lançamentos | A mais simples de todas. Sem atraso e sem integração | O pico de consultas pesa no banco do registro. Mudar uma tabela quebra o outro serviço. O banco vira ponto de falha comum |
| B. Uma instância, dois bancos lógicos | Economiza um contêiner. Separa o acesso | Carga, manutenção e queda da instância atingem os dois serviços |
| **C. Uma instância por serviço** | Falha e carga isoladas. Permite desligar o Consolidado inteiro no teste | Um contêiner a mais. Dados repetidos de forma controlada |

**Recomendação: C.** A opção A merece resposta direta, porque resolve quase tudo com menos código. Ela falha em DRV-01: o consumo do relatório passaria a competir com o registro no mesmo banco, justamente no pico. O custo extra de C sobre B é um contêiner.

### DA-03: integração entre os serviços

Drivers: DRV-01, DRV-02, DRV-03, DRV-06, DRV-12, DRV-13. É a decisão com mais efeito sobre a complexidade.

| Alternativa | Lançamentos independente? | Perda e repetição | Recuperação | Componentes |
| --- | --- | --- | --- | --- |
| A. Lançamentos chama o Consolidado ao registrar | Não, ou perde o aviso quando o Consolidado cai | Depende de reenvio próprio | Manual | Nenhum a mais |
| B. Consolidado pergunta ao Lançamentos a cada consulta | Sim, mas recebe a carga do pico | Não há cópia | Imediata | Nenhum a mais |
| **C. Consolidado busca os movimentos novos periodicamente e guarda até onde leu** | Sim. O Lançamentos nem sabe que o Consolidado existe | Posição e totais na mesma transação: efeito único | Continua da posição salva. É o mesmo caminho da operação normal | Nenhum a mais |
| D. Mensageria: tabela de saída, publicador e broker (RabbitMQ ou Kafka) | Sim, com a tabela de saída | Entrega ao menos uma vez. Exige controle de repetição e de ordem no consumidor | Esvazia a fila. Reconstruir do zero exige outro caminho | Broker, publicador, fila de erros |

**Recomendação: C.** Há um só consumidor, o volume é baixo e a meta é de 5 segundos. Buscar a cada segundo cabe na meta com folga.

Por que não D agora:

- Para não perder movimentos, D também precisa da tabela de saída no Lançamentos. O broker entra *além* dela, não no lugar.
- O próprio RabbitMQ avisa que a entrega confirmada admite duplicidade e recomenda consumidores idempotentes ([guia de confiabilidade](https://www.rabbitmq.com/docs/4.3/reliability)). Em C, a posição de leitura resolve isso sem estrutura adicional.
- São mais um componente para o avaliador executar e mais modos de falha para testar em dois dias.

O que se perde com C, e quando D passa a valer:

- A busca periódica acrescenta até um segundo de atraso e gera uma leitura por segundo, mesmo sem movimento.
- Durante uma queda do Lançamentos, o Consolidado não avança. Nesse caso também não há lançamento novo; só o que restava buscar espera.
- **Gatilhos para adotar um broker:** segundo consumidor dos movimentos, consumidor de outra equipe, meta abaixo de um segundo ou volume que um único leitor não acompanhe. A sequência de movimentos já existirá, e o publicador poderá ser acrescentado sem mudar o registro.

**Cuidado obrigatório com a ordem.** Uma sequência comum do banco atribui o número antes da confirmação. Se o registro 2 confirmar antes do 1, um leitor que já passou do 2 nunca verá o 1. O experimento E1 reproduz essa perda.

| Alternativa | Como evita a perda | Desvantagens |
| --- | --- | --- |
| **C1. Sequência controlada na transação** | Um contador em uma linha própria é incrementado na mesma instrução que grava o lançamento. A trava dura até a confirmação, então a ordem dos números é a ordem de confirmação | Os registros passam um por vez pelo trecho final |
| C2. Identificador da transação do PostgreSQL | O leitor só lê abaixo da transação mais antiga em andamento | Uma transação longa, mesmo alheia, atrasa a leitura. Depende de detalhe interno do banco. Deixa lacunas, que o leitor não distingue de perda |
| C3. Numerar depois, em outro processo | Um só processo atribui a ordem | Altera a linha do lançamento já confirmado e acrescenta um processo |

**Recomendação: C1.** A primeira versão deste documento propunha C2. A troca atende à condição de Rogério e traz um ganho: como desistências desfazem o contador, a sequência não tem lacunas. Assim, o leitor detecta qualquer falta. O mecanismo e as provas estão no [ADR-0003](adr/0003-sequencia-controlada.md).

**Formato:** HTTP com JSON e versão no endereço. gRPC traria menos volume na rede, sem ganho perceptível nesse tamanho, e tornaria a inspeção manual mais difícil.

### DA-04: cálculo do saldo acumulado

Drivers: DRV-04, DRV-05.

| Alternativa | Consulta | Movimento retroativo | Risco |
| --- | --- | --- | --- |
| A. Somar os lançamentos a cada consulta | Cresce com o número de lançamentos | Nada a fazer | Custo da leitura sem limite prático |
| B. Guardar o acumulado de cada dia | Uma linha | Atualiza todos os dias seguintes | Escrita longa, com disputa entre atualizações |
| **C. Guardar créditos e débitos por dia e somar os dias na consulta** | Cresce com o número de dias | Atualiza uma linha | Leitura um pouco mais cara que B |
| D. C com fechamento mensal intermediário | Limitada | Atualiza o dia e os meses seguintes | Complexidade sem necessidade atual |

Medição isolada, só no banco (experimento E5: PostgreSQL 18, 4 núcleos, 10 anos de dados por comerciante):

| Operação | Carga | p50 | p95 | Máximo |
| --- | --- | --- | --- | --- |
| A: consulta, 20 lançamentos por dia | 50/s | 13,1 ms | 22,8 ms | 40,4 ms |
| C: consulta | 50/s | 1,8 ms | 2,3 ms | 5,1 ms |
| C: consulta | 100/s | 1,6 ms | 2,1 ms | 3,9 ms |
| B: movimento retroativo no início do histórico | 10/s | 15,5 ms | 27,4 ms | 37,4 ms |
| C: movimento retroativo | 10/s | 1,7 ms | 3,1 ms | 22,0 ms |

Os roteiros e o resultado completo estão em [evidencias](evidencias/README.md). Os números comparam alternativas. **Não comprovam CA-007**, que exige a aplicação completa.

**Recomendação: C.** O movimento retroativo e o estorno alteram só o dia deles, e os dias seguintes ficam certos por construção. INV-10 deixa de depender de propagação. D é a evolução natural se o histórico crescer muito.

**Cache:** não recomendado nesta entrega. A leitura já custa poucos milissegundos, e o cache traria invalidação de todos os dias seguintes a cada retroativo, com risco de saldo incorreto, que tem tolerância zero.

### DA-05: razão imutável e situação do lançamento

Drivers: DRV-02; INV-01, INV-03 a INV-05.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| A. Coluna de situação atualizada no original | Consulta direta | Altera uma linha que deveria ser imutável. A situação pode divergir do estorno |
| **B. Só inserções. O estorno é uma linha que aponta para o original, e a situação é deduzida** | A situação nunca diverge. Permite retirar do usuário da aplicação a permissão de alterar e excluir | A consulta precisa de uma junção |
| C. Event sourcing completo | Histórico de tudo | O lançamento já é, por si, um fato imutável. Acrescenta versões, reconstrução e conceitos sem requisito |

**Recomendação: B.** A mesma sequência de linhas serve de histórico para o comerciante e de fonte para o Consolidado, sem uma segunda tabela a manter em sincronia.

### DA-06: idempotência de lançamentos e estornos

Drivers: DRV-07; INV-02.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| A. Reconhecer dados iguais | Nada a informar | Impede duas vendas iguais, o que DEC-023 admite |
| B. Identificação em armazenamento separado, com prazo | Tabela principal menor | Duas gravações a coordenar. Depois do prazo, o reenvio duplica |
| **C. Identificação obrigatória no cabeçalho `Idempotency-Key`, gravada no lançamento** | Uma só transação e unicidade no banco. Sem prazo para expirar | Quem chama precisa gerar a identificação |

**Recomendação: C**, com estas regras:

1. A identificação é única por comerciante e vale para lançamento e estorno em conjunto. Usar a mesma nos dois é conflito.
2. A comparação usa o pedido **como foi enviado**. Um pedido sem data, reenviado depois da meia-noite, continua sendo o mesmo (RAR-04).
3. O reconhecimento do reenvio vem antes das demais validações. Assim, o reenvio de um estorno confirmado recebe o resultado original, e não "já estornado" (CA-030 e CA-019).
4. Pedido recusado não consome a identificação.
5. Pedido sem identificação é recusado, porque sem ela não há como cumprir CA-014.

### DA-07: plataforma e banco de dados

**Plataforma.** C# é restrição. Em 28/12/2026, a Microsoft mantém o .NET 10 (suporte longo) e o .NET 11 (suporte padrão), ambos com fim em 14/11/2028 ([política de suporte](https://dotnet.microsoft.com/en-us/platform/support/policy)). **Recomendação: .NET 10**, por ser a versão de suporte longo e estar há mais tempo em uso. Nenhum recurso exclusivo do .NET 11 é necessário.

**Banco.** Os drivers pedem transação, unicidade garantida, decimal exato, muitas conexões simultâneas e execução local gratuita.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| **A. PostgreSQL** | Atende a todos os pontos. Licença livre também em produção. Trava de linha até a confirmação, usada em DA-03 | Exige conhecer o comportamento de travas |
| B. SQL Server | Integração madura com .NET. Atende aos mesmos pontos | A edição gratuita completa não pode ser usada em produção. Imagem mais pesada |
| C. SQLite | Sem servidor | Uma escrita por vez. Não representa o ambiente de produção |
| D. Banco de documentos | Esquema flexível | O domínio é relacional e fixo. As garantias de INV-02 e INV-03 não ficam mais simples |

**Recomendação: A.**

### DA-08: identificação de quem acessa (QST-010)

Drivers: DRV-08, DRV-12.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| A. Chave fixa por comerciante | Muito simples | Sem expiração. Obriga a plataforma a guardar e trocar segredos |
| B. Emissão de token pela própria plataforma | Sem componente extra | A plataforma passa a cuidar de senhas. A Microsoft desaconselha gerar os próprios tokens fora de testes ([orientação](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication)) |
| **C. OAuth 2.0 com provedor externo. As APIs só validam o token** | Separa identidade de negócio. Trocar de provedor é configuração | Um contêiner pesado no ambiente local |

**Recomendação: C, com Keycloak no ambiente local**, por ser gratuito e carregar comerciantes de exemplo de um arquivo, sem código de autenticação nosso. Se o peso atrapalhar o avaliador (RAR-05), a troca fica restrita à configuração. Os testes automatizados não dependem dele.

| Aspecto | Previsto para esta entrega | Só na arquitetura |
| --- | --- | --- |
| Autenticação | Validação de assinatura, emissor, destinatário e validade. Sem credencial, acesso negado | Login interativo, quando houver interface |
| Autorização | Permissão por operação. A leitura dos movimentos exige uma credencial própria do Consolidado, negada a comerciantes | Perfis dentro do comerciante (DEC-018) |
| Isolamento | O comerciante vem só do token. O consolidado nem recebe esse parâmetro. Lançamento alheio responde "não encontrado", sem revelar que existe | Regra de acesso por linha no banco, como segunda barreira |
| Proteção dos dados | Consultas parametrizadas, usuário de banco com privilégio mínimo, sem dado financeiro nos registros técnicos | TLS em todo o tráfego, criptografia em repouso, cofre de segredos |
| Proteção contra ataques | Limite de tamanho de pedido e de página; validação de entrada | Limite de uso na borda, firewall de aplicação |

O ambiente local usará HTTP e segredos de exemplo. O README dirá que eles servem só para demonstração.

### DA-09: comerciante e cadastro indisponível (QST-015)

Drivers: DRV-01, DRV-09.

| Alternativa | Vantagens | Desvantagens e riscos |
| --- | --- | --- |
| A. Consultar o cadastro a cada lançamento | Sempre atual | O registro para quando o cadastro parar. É a falha que RIS-009 descreve |
| B. Manter uma cópia local dos comerciantes | Recusa comerciante inativo sem consulta | Outra integração e outra cópia para sincronizar, com um sistema que ainda não existe |
| **C. Confiar na referência que vem na credencial assinada** | Nenhuma consulta. O registro não depende do cadastro | Uma desativação só vale quando a credencial expira |
| D. Aceitar qualquer referência | Mais simples | Dados sem dono conhecido |

**Recomendação: C.** Só recebe credencial com a referência quem o cadastro já reconheceu. O comportamento fica assim:

| Situação | Resultado |
| --- | --- |
| Cadastro fora do ar, comerciante já reconhecido | Tudo funciona |
| Cadastro fora do ar, comerciante novo | Ele ainda não obtém credencial. Nada é registrado sem dono |
| Credencial sem referência de comerciante | Acesso negado |
| Comerciante desativado no cadastro | A integração externa entre cadastro e identidade impede emitir e renovar credenciais. A credencial já emitida segue aceita até expirar, em até 15 minutos |
| Provedor de identidade fora do ar | Credenciais válidas continuam aceitas. Não há emissão de novas |

Nesta entrega, o cadastro aparece no desenho, e os comerciantes de exemplo já vêm reconhecidos. Os 15 minutos são um **risco do modelo de validação local** (RAR-08), e não uma garantia de revogação. Bloqueio imediato exigiria consultar o provedor a cada chamada, o que recriaria a dependência que DA-09 evita. A regra de negócio para comerciante inativo permanece como evolução, como prevê o PRD.

### Pontos de projeto que decorrem das decisões

- **Última atualização (DEC-028).** É o momento da última sincronização bem-sucedida até o limite seguro de leitura, mesmo sem novidade. Não garante que todo movimento confirmado já foi processado. Posição processada e atraso são sinais distintos, de operação ([arquitetura.md](arquitetura.md#62-três-informações-que-não-se-confundem)).
- **Paginação (RF-006).** Por posição, e não por número de página, para não repetir nem pular itens quando chega um lançamento durante a consulta.
- **Recuperação.** Falha e operação normal usam o mesmo caminho. Reconstruir do zero é apagar os totais e a posição, e reler.
- **Observabilidade.** O sinal principal é o atraso de consolidação, em segundos e em movimentos. Ele revela problemas que a simples verificação de "serviço no ar" não mostra.

## 6. Propostas para as questões pendentes

QST-010 está em DA-08, e QST-015, em DA-09.

### 6.1 QST-011: metas e medição

Rogério aprovou os valores do projeto como referências iniciais. Este quadro define as metas. Os resultados estão em [testes e resultados](testes-e-resultados.md), para não misturar o que se quer com o que se mediu.

| Meta | Valor | Origem | Medida nesta entrega? |
| --- | --- | --- | --- |
| Perda no pico do consolidado | Até 5%, a 50/s por 5 minutos | Verity, com DEC-025 | Sim |
| Tempo de espera que caracteriza timeout | 2 segundos | Projeto | Sim |
| Consulta ao consolidado no pico | p95 de até 300 ms | Projeto | Sim |
| Registro de lançamento, a 10/s durante o pico de consultas | p95 de até 500 ms | Projeto | Sim |
| Atraso de consolidação | Até 5 segundos, sem percentil | DEC-013 | Sim |
| Recuperação depois de 10 minutos parado, com 6.000 movimentos acumulados | Até 60 segundos após voltar | Projeto | Sim |
| Crescimento (RNF-006) | Mesmas metas de perda e p95 com 100 consultas/s | Projeto | Sim, por 1 minuto |
| Disponibilidade mensal | Lançamentos 99,9%; Consolidado 99,5% | Projeto | Fora desta entrega. É alvo para produção |

Os 10 registros por segundo são uma escolha nossa para a carga de fundo, porque o enunciado não informa esse volume.

**Operação normal**, para RNF-008: todos os componentes no ar, sem movimentos acumulados no início e carga de até 50 consultas e 10 registros por segundo.

**Atraso:** contado da confirmação recebida por quem registrou até o efeito aparecer no relatório de todos os dias afetados. O resultado do teste traz todas as medidas e o maior valor. Uma única medida acima de 5 segundos, ou uma medida iniciada que não terminou, significa meta não atingida. As medidas são uma amostra, com o [alcance declarado](testes-e-resultados.md#alcance-da-amostra-de-atraso) junto do resultado.

**Integridade:** ao fim de cada teste de carga e de falha, uma conferência independente procura no histórico cada operação confirmada, compara os dados, recalcula os totais e compara com o Consolidado.

**Perda:** contada sobre as consultas **oferecidas**, isto é, taxa vezes duração. Uma consulta que o gerador de carga não conseguiu iniciar também é perda. Sem isso, um serviço lento esconderia as próprias falhas. Os registros oferecidos são contados do mesmo modo, com tolerância zero: não iniciado, interrompido ou sem confirmação impede a meta.

**Atraso não é incorreção:** um saldo igual ao anterior, que estava certo, é atraso. Um saldo que não é o anterior nem o novo é incorreção, com tolerância zero.

**Limite:** os números valem para a máquina em que foram medidos, descrita junto com o resultado.

## 7. O que entra nesta entrega

| A implementar e testar | Representado na arquitetura | Evolução futura |
| --- | --- | --- |
| Os dois serviços, com RF-001 a RF-006 | Várias instâncias de cada serviço, com balanceamento | Broker, pelos gatilhos de DA-03 |
| Um banco por serviço | Réplica e troca automática do banco | Fechamento mensal intermediário (DA-04, opção D) |
| Integração por busca, com recuperação e reconstrução | Cópias de segurança e retorno a um ponto no tempo | Interface visual |
| Idempotência, estorno e isolamento | TLS, cofre de segredos, limite de uso na borda | Cópia local do cadastro, com regra de inativo |
| Autenticação com provedor local | Painéis, alertas e rastreamento central | Consolidado por período e exportação |
| Verificação de saúde, registros estruturados e consulta do atraso | Publicação em nuvem, sem escolher fornecedor | Isolamento da consolidação por comerciante |
| Testes de domínio, integração, falha e carga | | |
| Execução local com um comando e README | | |

## 8. Alterações de produto

Nenhuma solicitação de alteração da baseline foi necessária. Rogério confirmou duas interpretações em 28/12/2026: responder 404 ao acesso a lançamento de outro comerciante (CA-025) e o sentido de "última atualização" (DEC-028), com a ressalva de não representar garantia de completude.
