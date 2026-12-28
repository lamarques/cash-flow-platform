# PRD: requisitos do produto

Status: Homologado, versão 1.0, em 28/12/2026. Revisão técnica independente concluída e aprovação formal de Rogério Lamarques.

Os códigos de origem (ENU, EMAIL) estão no [README](README.md#5-fontes-de-informação). Os requisitos de entrega do desafio ficam em [delivery-requirements.md](delivery-requirements.md).

## Objetivos

O produto atende aos objetivos OBJ-001 a OBJ-004, descritos na [visão](product-vision.md#objetivos-de-negócio).

## Escopo

Dentro do escopo, pelo enunciado:

- controle de lançamentos de débito e crédito;
- relatório do saldo diário consolidado;
- independência do registro em relação ao consolidado;
- atendimento ao pico do consolidado.

Dentro do escopo, por decisão do projeto:

- vários comerciantes, com dados financeiros isolados (DEC-008);
- saldo anterior, totais, resultado do dia e saldo acumulado no relatório (DEC-007);
- lançamentos na data atual e em datas anteriores (DEC-011);
- correção por estorno integral e único, na data efetiva do original (DEC-010, DEC-015);
- consulta de lançamentos por período ou por dia, com o histórico dos estornos (DEC-014);
- totais que consideram só movimentações efetivas (DEC-016);
- tratamento de reenvio e de conflito de operação (DEC-023);
- indicação da última atualização no relatório (DEC-028).

### Fronteira com o cadastro de comerciantes

O cadastro pertence a um domínio externo, representado por um serviço específico de cadastro (DEC-009). Três assuntos diferentes não devem ser confundidos:

| Assunto | Pergunta que responde | Responsável |
| --- | --- | --- |
| Cadastro | Quem é o comerciante e quais são seus dados cadastrais? | Domínio externo de cadastro |
| Identidade | A qual comerciante este lançamento ou saldo pertence? | O cadastro atribui a referência. A Cash Flow Platform só a utiliza |
| Autenticação | Quem está acessando agora é quem diz ser? | Em aberto. A estratégia não foi definida |

A Cash Flow Platform não cria, altera nem gerencia comerciantes. O serviço de cadastro não será implementado nesta etapa, e a forma de integração ainda não foi definida.

## Requisitos funcionais

| ID | Requisito | Classe | Origem | Objetivo |
| --- | --- | --- | --- | --- |
| RF-001 | O comerciante registra um lançamento de débito ou de crédito | Explícito | ENU-DS, ENU-RN | OBJ-001 |
| RF-002 | O comerciante consulta um relatório com o saldo diário consolidado: saldo anterior, total de créditos, total de débitos, resultado do dia e saldo acumulado ao final do dia | Explícito quanto ao relatório. As parcelas são decisão aprovada | ENU-DS, ENU-RN, DEC-007 | OBJ-002 |
| RF-003 | O produto calcula o saldo diário a partir dos lançamentos ativos | Derivado. A exclusão dos estornados é decisão aprovada | ENU-DS: o saldo é "consolidado". DEC-016 | OBJ-002 |
| RF-004 | Depois de uma falha do consolidado, os saldos passam a refletir corretamente os efeitos de todos os lançamentos e estornos confirmados, inclusive durante a falha, considerando só as movimentações efetivas | Derivado. A regra dos totais é decisão aprovada | ENU-NF com ENU-DS: o registro continua, e o saldo precisa refletir o que foi registrado. DEC-016 | OBJ-002, OBJ-003 |
| RF-005 | O comerciante corrige um lançamento por meio de um estorno integral e único, que faz referência ao original e conta na data efetiva dele | Decisão aprovada | DEC-010, DEC-015. O enunciado não pede correção | OBJ-001, OBJ-002 |
| RF-006 | O comerciante consulta os próprios lançamentos por período ou de um único dia, em qualquer situação, inclusive os estornados | Decisão aprovada | DEC-014. O enunciado não pede a consulta | OBJ-001 |

RF-003, RF-004 e a medida de RNF-001 foram homologados em DEC-030 após a revisão independente ([item 9](assumptions.md#itens-submetidos-à-homologação)).

### RF-001: dados do lançamento

| Dado | Quem informa | Regra (DEC-020, DEC-021, DEC-022) |
| --- | --- | --- |
| Tipo | Comerciante | Obrigatório: crédito ou débito |
| Valor | Comerciante | Obrigatório, positivo, em BRL, com até duas casas decimais. Precisão superior é recusada |
| Data efetiva | Comerciante | Opcional ao informar. Sem ela, vale a data atual em America/Sao_Paulo |
| Descrição | Comerciante | Opcional |
| Identificador, momento do registro e situação | Produto | Sempre presentes |
| Referência ao original | Produto | Só no estorno |

O estorno mostra o mesmo valor e o tipo oposto ao do original. O tipo oposto é informação do histórico e não representa participação nos totais.

### RF-006: conteúdo da consulta de lançamentos

A consulta aceita um período ou um único dia e mostra, para cada lançamento (DEC-014):

- identificador;
- tipo da movimentação;
- valor;
- data efetiva;
- data e hora do registro;
- descrição, quando existir;
- situação: ativo, estornado ou lançamento de estorno;
- referência entre o original e o estorno, quando houver.

A paginação é recomendada para períodos com muitos registros. Os detalhes ficam para a arquitetura.

| | Consulta de lançamentos (RF-006) | Relatório consolidado (RF-002) |
| --- | --- | --- |
| Responde | O que foi registrado | Qual é o saldo |
| Alcance | Período ou um dia | Sempre um dia |
| Lançamento estornado e estorno | Aparecem, com a situação | Não entram nos totais |
| Pertence a | Controle de lançamentos | Consolidado diário |
| Limite de 5% de perda | Não se aplica | Aplica-se no pico (DEC-012) |

Logo após um lançamento ou estorno, a consulta e o relatório podem divergir pelo atraso de consolidação, com meta de até 5 segundos (RNF-008).

## Requisitos não funcionais

| ID | Requisito | Classe | Origem | Medida |
| --- | --- | --- | --- | --- |
| RNF-001 | O controle de lançamentos não fica indisponível se o consolidado diário cair | Explícito quanto ao controle; a extensão da medida a estorno e consulta é decisão do projeto | ENU-NF, DEC-030 | Registro, estorno e consulta de lançamentos funcionam com o consolidado parado |
| RNF-002 | Em dias de pico, o consolidado recebe 50 requisições por segundo | Explícito. A duração da medição é decisão aprovada | ENU-NF, DEC-025 | 50 consultas válidas por segundo, por 5 minutos |
| RNF-003 | Nesse pico, a perda máxima é de 5% das requisições. O projeto aplica o limite só às consultas ao consolidado | Explícito quanto ao número. A aplicação às consultas e a forma de contar são decisões aprovadas | ENU-NF, DEC-012, DEC-025 | Até 750 perdas em 15.000 consultas. Timeout, recusa indevida e erro do serviço são perdas |
| RNF-004 | Integridade financeira: nenhum lançamento ou estorno confirmado se perde ou se repete, e cada movimentação efetiva compõe totais e saldos exatamente uma vez | Derivado, formalizado por decisão aprovada | ENU-DS: o saldo depende dos lançamentos. ENU-PA cita integridade. DEC-012, DEC-016, DEC-023 | Zero diferenças no histórico, nos totais, no resultado e no saldo, conferidos em separado |
| RNF-005 | Dados e sistemas são protegidos contra acesso indevido e ataques | Explícito, sem medida | ENU-OD, Segurança | QST-010 |
| RNF-006 | A solução suporta aumento de carga sem degradação significativa | Explícito, sem medida | ENU-OD, Escalabilidade | QST-011 |
| RNF-007 | A solução se recupera de falhas e é monitorada | Explícito, sem medida | ENU-OD, Resiliência | QST-011 |
| RNF-008 | O efeito de um lançamento ou estorno confirmado aparece no saldo consolidado em até 5 segundos, em condições normais de operação | Decisão aprovada, meta inicial | DEC-013, DEC-024. Não é exigência da Verity | Até 5 segundos, sem percentil. As condições de medição serão definidas na arquitetura |
| RNF-009 | Os dados financeiros de um comerciante são isolados dos dados dos demais | Decisão aprovada | DEC-008 | Nenhum acesso ou cálculo cruzado |

RNF-005 a RNF-007 vêm do objetivo do desafio. O enunciado permite que apareçam só "nas decisões e representações arquiteturais", sem exigir tudo no código.

Tempo de resposta e disponibilidade mensal não têm número no enunciado. Qualquer meta desse tipo será uma decisão do projeto, não uma exigência do cliente (QST-011).

### Como verificar a integridade financeira

O saldo final igual ao esperado não comprova RNF-004. Se um crédito e um débito de mesmo valor se perderem, o saldo continua certo. A verificação exige todas estas condições:

1. Todo lançamento e estorno confirmado está no histórico, com os dados originais intactos.
2. Nenhum registro aparece duas vezes para a mesma solicitação.
3. Cada movimentação efetiva entra nos totais exatamente uma vez, no dia da sua data efetiva.
4. Lançamentos estornados e seus estornos não entram nos totais.
5. O total de créditos e o total de débitos conferem, cada um em separado.
6. O resultado do dia e o saldo acumulado conferem em todos os dias afetados.

CA-006 traz a regra geral, e CA-031 a exercita com números.

### Medidas que não se confundem

| Conceito | O que mede | Limite |
| --- | --- | --- |
| Perda de requisição | Consultas ao consolidado que não foram atendidas | Até 5% no pico (RNF-003) |
| Erro de resposta | Consultas válidas respondidas com indicação de falha do serviço | Conta como perda de requisição (DEC-025) |
| Timeout | Consultas sem resposta dentro do tempo de espera | Conta como perda de requisição (DEC-025) |
| Recusa indevida | Consultas válidas recusadas, por exemplo por excesso de carga | Conta como perda de requisição (DEC-025) |
| Perda de dados | Lançamentos e estornos confirmados ausentes do histórico, ou cujo efeito falta no saldo atualizado | Zero (RNF-004) |
| Duplicidade | Uma mesma solicitação registrada, ou uma mesma movimentação somada, mais de uma vez | Zero (RNF-004) |
| Saldo incorreto | Resposta entregue com valor errado, sem relação com o atraso de consolidação | Zero. É falha de integridade, não perda de requisição (DEC-025) |
| Atraso de consolidação | Tempo entre confirmar um lançamento ou estorno e o seu efeito aparecer no saldo | Até 5 segundos em operação normal (RNF-008) |
| Latência da consulta | Tempo entre pedir o relatório e receber a resposta | Sem meta (QST-011) |

O limite de 5% nunca autoriza perda de lançamentos. A meta de 5 segundos nada diz sobre a rapidez da consulta. Metas de recuperação após falha serão discutidas depois.

## Restrições

| ID | Restrição | Origem |
| --- | --- | --- |
| RES-001 | A solução deve ser feita em C# | ENU-RT, EMAIL |
| RES-002 | O projeto deve estar em repositório público no GitHub | ENU-RT, EMAIL |
| RES-003 | O material deve ser enviado até quarta-feira, 30/12/2026. O horário não foi informado | EMAIL |
| RES-004 | Se os requisitos técnicos obrigatórios não forem minimamente atendidos, o teste é descartado | ENU-RT |
| RES-005 | A solução deve ter um serviço de controle de lançamentos e um serviço do consolidado diário | ENU-RN |

RES-005 define duas responsabilidades. Como elas serão implantadas é assunto da arquitetura, que terá de atender a RNF-001.

## Critérios de aceite

Situação "Base" indica critério apoiado em requisito explícito ou derivado. "Decidido" indica apoio em decisão aprovada do projeto. "Condicional" indica que ele depende de uma questão ainda aberta. Hoje, só CA-015.

CA-016, CA-017, CA-021, CA-022 e CA-027 usam o [exemplo de cálculo](business-rules.md#exemplo) das regras de negócio.

| ID | Dado | Quando | Então | Verifica | Situação |
| --- | --- | --- | --- | --- | --- |
| CA-001 | Um comerciante com um lançamento válido | Ele registra um crédito ou um débito | O registro é confirmado, aparece no histórico e passa a compor o saldo da data efetiva | RF-001, RF-003 | Base |
| CA-002 | Um lançamento sem tipo, sem valor, ou com tipo diferente de débito e crédito | Ele tenta registrar | O registro é recusado com o motivo, e o saldo não muda | RF-001, RN-001 | Base, com DEC-022 |
| CA-003 | Um dia com créditos de 100,00 e 50,00 e débito de 30,00 | Ele consulta o consolidado do dia | Os créditos somam 150,00, os débitos somam 30,00 e o resultado do dia é 120,00 | RF-002, RF-003, RN-002, RN-003 | Decidido (DEC-007, DEC-018) |
| CA-004 | Lançamentos em dois dias diferentes | Ele consulta um dos dias | O resultado do dia considera só os lançamentos daquele dia | RF-003, RN-003 | Base |
| CA-005 | O consolidado fora do ar | Ele registra, estorna ou consulta lançamentos | A operação funciona normalmente | RNF-001 | Base |
| CA-006 | Lançamentos e estornos confirmados antes e durante uma falha do consolidado | O consolidado volta e se atualiza | O histórico tem todos os registros confirmados, sem falta nem repetição. Totais, resultado e saldo acumulado de cada dia afetado correspondem às movimentações efetivas | RF-004, RNF-004, RN-004, RN-018 | Base, com DEC-016 |
| CA-007 | 50 consultas válidas ao consolidado por segundo, durante 5 minutos | O teste termina | No máximo 5% das consultas terminam em timeout, recusa indevida ou erro do serviço: até 750 em 15.000. Nenhuma resposta traz valor incorreto | RNF-002, RNF-003, RNF-004 | Decidido (DEC-012, DEC-025) |
| CA-008 | Dois comerciantes com lançamentos no mesmo dia | Um deles consulta o consolidado, ou tenta alcançar o consolidado do outro | O saldo considera só os lançamentos dele, e o acesso aos dados do outro é negado | RF-002, RNF-009, RN-011 | Decidido (DEC-008) |
| CA-009 | Saldo anterior de 200,00 e resultado do dia de 120,00 | Ele consulta o consolidado do dia | O relatório mostra o saldo anterior de 200,00 e o saldo acumulado de 320,00 | RF-002, RN-006 | Decidido (DEC-007) |
| CA-010 | Um lançamento registrado por engano em um dia anterior | Ele o estorna hoje | Os dados originais do lançamento permanecem iguais, e só a situação passa a estornado. O estorno tem o mesmo valor, faz referência ao original, conta na data efetiva dele e guarda o próprio momento do registro | RF-005, RN-008, RN-015, RN-021 | Decidido (DEC-010, DEC-015) |
| CA-011 | Hoje é o dia D em America/Sao_Paulo | Ele registra com data igual ou anterior a D, e depois com data posterior a D | A primeira entra no saldo da data informada. A segunda é recusada com o motivo | RF-001, RN-007, RN-009 | Decidido (DEC-011, DEC-021) |
| CA-012 | Um lançamento com valor zero ou negativo | Ele tenta registrar | O registro é recusado com o motivo | RF-001, RN-005 | Decidido (DEC-018) |
| CA-013 | Um saldo que ainda não inclui os últimos lançamentos | Ele consulta o consolidado | O relatório informa o momento da última atualização, sem afirmar que todos os lançamentos já foram processados | RF-002, RN-012 | Decidido (DEC-028) |
| CA-014 | Um lançamento confirmado | A mesma solicitação de lançamento é reenviada com os mesmos dados, por falha de comunicação | Nenhum novo lançamento é criado, e o reenvio recebe o resultado da operação original. Uma operação distinta e válida, com dados iguais, cria outro lançamento | RF-001, RNF-004, RN-013 | Decidido (DEC-023) |
| CA-015 | Uma pessoa não identificada | Tenta registrar ou consultar | O acesso é negado | RNF-005 | Condicional a QST-010 |
| CA-016 | Os dias 1, 2 e 3 do exemplo | No dia 3, ele registra um crédito de 40,00 com data do dia 1 | O resultado do dia 1 passa a 240,00. Os saldos acumulados passam a 240,00, 360,00 e 360,00. Os resultados dos dias 2 e 3 não mudam | RF-003, RN-006, RN-007, RN-020 | Decidido (DEC-007, DEC-011) |
| CA-017 | Estorno integral de crédito: os dias 1, 2 e 3 do exemplo, com um crédito de 50,00 no dia 1 | No dia 3, ele estorna esse crédito | O dia 1 passa a ter créditos de 250,00, débitos de 100,00 e resultado de 150,00. Os saldos acumulados passam a 150,00, 270,00 e 270,00. Os resultados dos dias 2 e 3 não mudam | RF-005, RN-008, RN-018, RN-020 | Decidido (DEC-010, DEC-015, DEC-016) |
| CA-018 | Operação normal | Um lançamento atual, um retroativo e um estorno são confirmados | Em até 5 segundos, o efeito de cada um consta do saldo de todos os dias que afeta | RNF-008 | Decidido (DEC-013, DEC-024). Condições de medição na arquitetura |
| CA-019 | Um lançamento já estornado | Ele faz uma nova solicitação de estorno, distinta da original | A operação é recusada com o motivo. Nenhum registro é criado, e o saldo não muda. Se duas solicitações distintas chegarem ao mesmo tempo, só uma é confirmada | RF-005, RN-016 | Decidido (DEC-015) |
| CA-020 | Um dia sem outros lançamentos, com um crédito incorreto de 1.000,00 | Ele estorna esse crédito e registra um crédito de 100,00 | O relatório mostra créditos de 100,00, débitos de 0,00 e resultado de 100,00. O histórico mostra três registros | RF-002, RF-003, RF-005, RN-018 | Decidido (DEC-016) |
| CA-021 | Lançamentos nos dias 1 e 2 do exemplo, e outros fora desse período | Ele consulta o período do dia 1 ao dia 2 | Recebe todos os lançamentos com data efetiva nos dias 1 e 2, e nenhum outro. Cada um traz os dados de RF-006 | RF-006, RN-022, RN-023 | Decidido (DEC-014) |
| CA-022 | Os mesmos lançamentos | Ele consulta só o dia 1 | Recebe só os lançamentos com data efetiva no dia 1, inclusive os registrados em dias posteriores | RF-006, RN-023 | Decidido (DEC-014) |
| CA-023 | Um período válido sem lançamentos | Ele consulta esse período | Recebe uma lista vazia, sem erro | RF-006 | Decidido (DEC-014) |
| CA-024 | Um período com início posterior ao fim | Ele tenta consultar | A consulta é recusada com o motivo | RF-006, RN-023 | Decidido (DEC-014) |
| CA-025 | Dois comerciantes com lançamentos no mesmo período | Um deles consulta o período, ou tenta alcançar ou estornar um lançamento do outro | Recebe só os próprios lançamentos, e o acesso ao lançamento do outro é negado | RF-005, RF-006, RNF-009, RN-011, RN-022 | Decidido (DEC-008, DEC-014) |
| CA-026 | Um lançamento que foi estornado | Ele consulta o período da data efetiva | O original aparece como estornado, e o estorno, como lançamento de estorno, com o mesmo valor e o tipo oposto. Cada um faz referência ao outro e mostra o próprio momento do registro. Nenhum dos dois entra nos totais do relatório | RF-006, RN-018, RN-021, RN-022 | Decidido (DEC-014, DEC-016, DEC-022) |
| CA-027 | Estorno integral de débito: os dias 1, 2 e 3 do exemplo, com um débito de 100,00 no dia 1 | No dia 3, ele estorna esse débito | O dia 1 passa a ter créditos de 300,00, débitos de 0,00 e resultado de 300,00. Os saldos acumulados passam a 300,00, 420,00 e 420,00 | RF-005, RN-018, RN-020 | Decidido (DEC-015, DEC-016) |
| CA-028 | Um lançamento de estorno | Ele tenta estorná-lo | A operação é recusada com o motivo, e o saldo não muda. Para corrigir, ele registra um novo lançamento | RF-005, RN-017 | Decidido (DEC-015) |
| CA-029 | Um comerciante sem lançamentos anteriores | Ele registra um crédito de 80,00 e consulta o dia | O saldo anterior é 0,00, o total de créditos é 80,00 e o saldo acumulado é 80,00 | RF-002, RN-006, RN-014 | Decidido (DEC-019) |
| CA-030 | Um estorno confirmado | A mesma solicitação de estorno é reenviada com os mesmos dados, por falha de comunicação | Nenhum novo estorno é criado, e o reenvio recebe o resultado da operação original. O histórico e o saldo não mudam | RF-005, RNF-004, RN-013, RN-016 | Decidido (DEC-023) |
| CA-031 | A situação inicial do exemplo, com o consolidado parado no dia 3 | As seis operações do [cenário de integridade](business-rules.md#cenário-de-integridade) são confirmadas, e o consolidado volta e se atualiza | O histórico tem os seis novos registros, cada um uma vez e com a situação correta. Créditos, débitos, resultado e saldo acumulado dos dias 1, 2 e 3 são iguais aos da tabela do cenário | RF-004, RF-005, RF-006, RNF-001, RNF-004, RN-004, RN-018, RN-020 | Base, com DEC-010, DEC-011 e DEC-016 |
| CA-032 | Uma operação de lançamento ou de estorno já confirmada | A mesma identificação de operação é usada com dados diferentes | O resultado é um conflito, com o motivo. Nada é registrado, e a operação original, o histórico e o saldo não mudam | RF-001, RF-005, RNF-004, RN-013 | Decidido (DEC-023) |
| CA-033 | Um lançamento com valor de 10,005 | Ele tenta registrar | O registro é recusado com o motivo. O valor não é arredondado, e o saldo não muda | RF-001, RN-010 | Decidido (DEC-020) |
| CA-034 | Um lançamento válido, só com tipo e valor | Ele registra | A data efetiva é a data atual em America/Sao_Paulo, e o lançamento fica sem descrição | RF-001, RN-007, RN-009 | Decidido (DEC-021, DEC-022) |
| CA-035 | Um dia sem movimentações efetivas, com saldo anterior de 200,00 | O comerciante consulta o consolidado do dia | O saldo anterior é 200,00, os totais de créditos e débitos e o resultado do dia são zero, e o saldo acumulado permanece 200,00 | RF-002, RF-003, RN-003, RN-006, RN-018 | Decidido (DEC-007, DEC-016) |

RNF-006 e RNF-007 ainda não têm critério de aceite, porque falta uma medida (QST-011).

## Exclusões de escopo

Nenhum destes itens é pedido no enunciado. Todas foram aprovadas em DEC-027. O código ao lado de algumas indica a decisão específica.

- Contas a pagar e a receber, previsão de caixa e lançamentos futuros.
- Categorias, centros de custo e orçamento.
- Conciliação bancária e integração com bancos, meios de pagamento ou sistemas de venda.
- Emissão fiscal e contabilidade formal.
- Cadastro e gestão de comerciantes, que pertencem a um domínio externo (DEC-009), e gestão de equipes e perfis (DEC-018).
- Mais de uma moeda (DEC-020).
- Fechamento definitivo do caixa, que impediria mudança em dias passados (DEC-011).
- Relatório consolidado por período (DEC-014).
- Estorno parcial (DEC-015).
- Interface visual (DEC-027).
- Exportação do relatório em arquivo.

## Dependências

### Do produto

| ID | Dependência | Por que existe | O que falta definir |
| --- | --- | --- | --- |
| DEP-001 | Domínio externo de cadastro de comerciantes | Atribui a referência que identifica o dono de cada lançamento e saldo (DEC-009) | Comportamento quando o comerciante é desconhecido ou o cadastro está fora do ar (QST-015). Protocolo e tecnologia ficam para a arquitetura |

O enunciado não cita integração com sistemas externos. DEP-001 vem de decisão do projeto.

### Do projeto

| Dependência | Afeta |
| --- | --- |
| Revisão independente desta documentação, inclusive do item 9 (concluída em 28/12/2026) | Homologação da versão 1.0 |
| Aprovação formal de Rogério, depois da revisão (concluída em DEC-030) | Homologação da versão 1.0 |
| Repositório público no GitHub | Entrega (ENT-006) |

## Riscos de produto

Probabilidade e impacto são avaliações qualitativas nossas.

| ID | Risco | Prob. | Impacto | Resposta proposta |
| --- | --- | --- | --- | --- |
| RIS-001 | Entregar um saldo com significado diferente do esperado | Baixa | Alto | Mitigado por DEC-007 e DEC-016. Explicar o conteúdo do relatório no README |
| RIS-002 | Aplicar os 5% de perda aos lançamentos e tolerar perda de registro financeiro | Baixa | Alto | Mitigado por DEC-012. Declarar no repositório que a leitura é do projeto |
| RIS-003 | O comerciante decidir com base em saldo desatualizado, sem saber | Média | Médio | Meta de DEC-013 e indicação da última atualização (DEC-028), sem apresentá-la como garantia de completude |
| RIS-004 | Requisitos moldados por ideias de solução anteriores à descoberta | Média | Médio | Rastrear cada requisito à fonte e definir a arquitetura a partir da versão homologada |
| RIS-005 | Escopo crescer e comprometer testes, README ou execução local, que são eliminatórios | Média | Alto | Exclusões aprovadas em DEC-027. Tratar extras como evolução |
| RIS-006 | Prazo insuficiente para arquitetura, código, testes e README, que ainda não começaram em 28/12/2026 e são eliminatórios. A entrega é em 30/12/2026 | Alta | Alto | Manter o escopo homologado fechado e priorizar os requisitos eliminatórios |
| RIS-007 | Hipóteses ficarem sem validação, pois não há acesso a um comerciante real | Alta | Médio | Declarar as hipóteses no repositório |
| RIS-008 | Arquivos de trabalho que não são documentação do projeto irem para o repositório público | Média | Médio | Levar só os arquivos escolhidos (DEC-017) |
| RIS-009 | A dependência do cadastro externo interromper o registro de lançamentos | Média | Alto | Tratar QST-015 na arquitetura |
| RIS-010 | O comerciante estranhar que o saldo de um dia já consultado mudou, ou que o histórico não soma igual aos totais | Média | Médio | Consequência de DEC-010, DEC-011 e DEC-016. A situação do lançamento explica a diferença. Descrever no README |

## Evoluções futuras

Fora desta entrega. A lista serve de base para ENT-015.

- Interface visual (DEC-027).
- Relatório consolidado por período. DEC-014 manteve o relatório diário.
- Fechamento definitivo de caixa.
- Fuso horário por comerciante. DEC-021 adotou um único fuso.
- Regras para comerciante inativo no cadastro externo (QST-015).
- Exportação do relatório em arquivo.

## Homologação

Em 28/12/2026, Rogério aprovou os itens 1 a 8 e 10 a 13, com complementações, registradas em DEC-018 a DEC-029. O item 9, dos objetivos, requisitos e regras derivados, foi aprovado em DEC-030 após parecer favorável da revisão independente de 28/12/2026. O detalhe está em [itens submetidos à homologação](assumptions.md#itens-submetidos-à-homologação).

A baseline de produto 1.0 está homologada pelo responsável em DEC-030. Esta homologação é documental e não representa a validação da arquitetura, da implementação ou dos testes da solução.

## Questões em aberto

As decisões de produto estão consolidadas em DEC-007 a DEC-030. Restam três, que pertencem à arquitetura e não impedem a homologação: QST-010 (segurança), QST-011 (metas sem número) e QST-015 (falta de resposta do cadastro). O detalhe está em [assumptions.md](assumptions.md#questões-em-aberto).
