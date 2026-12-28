# PRD: requisitos do produto

Status: Draft. Versão 0.3, 21/12/2026.

Os códigos de origem (ENU, EMAIL) estão no [README](README.md#fontes). Os requisitos de entrega do desafio ficam em [delivery-requirements.md](delivery-requirements.md).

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
- totais que consideram só movimentações efetivas (DEC-016).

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
| RF-004 | Depois de uma falha do consolidado, o saldo passa a incluir os lançamentos registrados durante a falha | Derivado | ENU-NF com ENU-DS: o registro continua, e o saldo precisa refletir o que foi registrado | OBJ-002, OBJ-003 |
| RF-005 | O comerciante corrige um lançamento por meio de um estorno integral e único, que faz referência ao original e conta na data efetiva dele | Decisão aprovada | DEC-010, DEC-015. O enunciado não pede correção | OBJ-001, OBJ-002 |
| RF-006 | O comerciante consulta os próprios lançamentos por período ou de um único dia, em qualquer situação, inclusive os estornados | Decisão aprovada | DEC-014. O enunciado não pede a consulta | OBJ-001 |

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
| RNF-001 | O controle de lançamentos não fica indisponível se o consolidado diário cair | Explícito | ENU-NF | Registro, estorno e consulta de lançamentos funcionam com o consolidado parado |
| RNF-002 | Em dias de pico, o consolidado recebe 50 requisições por segundo | Explícito | ENU-NF | 50 por segundo; duração não informada (QST-020) |
| RNF-003 | Nesse pico, a perda máxima é de 5% das requisições. O projeto aplica o limite só às consultas ao consolidado | Explícito quanto ao número. A aplicação às consultas é decisão aprovada | ENU-NF, DEC-012 | Até 2,5 por segundo, em média |
| RNF-004 | Integridade financeira: nenhum lançamento confirmado se perde, e cada lançamento ativo é contado exatamente uma vez no saldo | Derivado. Formalização proposta na homologação | ENU-DS: o saldo depende dos lançamentos. ENU-PA cita integridade. Mantido por DEC-012 e ajustado a DEC-016 | Zero diferenças após a atualização do saldo |
| RNF-005 | Dados e sistemas são protegidos contra acesso indevido e ataques | Explícito, sem medida | ENU-OD, Segurança | QST-010 |
| RNF-006 | A solução suporta aumento de carga sem degradação significativa | Explícito, sem medida | ENU-OD, Escalabilidade | QST-011 |
| RNF-007 | A solução se recupera de falhas e é monitorada | Explícito, sem medida | ENU-OD, Resiliência | QST-011 |
| RNF-008 | Um lançamento confirmado consta do saldo consolidado em até 5 segundos, em condições normais de operação | Decisão aprovada, meta inicial | DEC-013. Não é exigência da Verity | Até 5 segundos, a validar por medição (QST-011) |
| RNF-009 | Os dados financeiros de um comerciante são isolados dos dados dos demais | Decisão aprovada | DEC-008 | Nenhum acesso ou cálculo cruzado |

RNF-005 a RNF-007 vêm do objetivo do desafio. O enunciado permite que apareçam só "nas decisões e representações arquiteturais", sem exigir tudo no código.

Tempo de resposta e disponibilidade mensal não têm número no enunciado. Qualquer meta desse tipo será uma decisão do projeto, não uma exigência do cliente (QST-011).

### Medidas que não se confundem

| Conceito | O que mede | Limite |
| --- | --- | --- |
| Perda de requisição | Consultas ao consolidado que não foram atendidas | Até 5% no pico (RNF-003) |
| Erro de resposta | Consultas respondidas com indicação de falha | Falta decidir se conta como perda (QST-020) |
| Timeout | Consultas sem resposta dentro do tempo de espera | Falta decidir se conta como perda (QST-020) |
| Perda de dados | Lançamentos confirmados que deixaram de existir ou de compor o saldo | Zero (RNF-004) |
| Duplicidade | Um mesmo lançamento registrado ou somado mais de uma vez | Zero (RNF-004) |
| Saldo incorreto | Resposta entregue com valor errado, sem relação com o atraso de consolidação | Zero. É falha de integridade, não perda de requisição (item 8 da proposta) |
| Atraso de consolidação | Tempo entre confirmar um lançamento e ele constar do saldo | Até 5 segundos em operação normal (RNF-008) |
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

Situação "Base" indica critério apoiado em requisito explícito ou derivado. "Decidido" indica apoio em decisão aprovada do projeto. "Condicional" indica que ele depende de uma questão ou premissa ainda aberta e muda se a resposta for outra.

CA-016, CA-017, CA-021, CA-022 e CA-027 usam o [exemplo de cálculo](business-rules.md#exemplo) das regras de negócio.

| ID | Dado | Quando | Então | Verifica | Situação |
| --- | --- | --- | --- | --- | --- |
| CA-001 | Um comerciante com um lançamento válido | Ele registra um crédito ou um débito | O registro é confirmado e passa a compor o saldo da data efetiva | RF-001, RF-003 | Base |
| CA-002 | Um lançamento sem tipo, ou com tipo diferente de débito e crédito | Ele tenta registrar | O registro é recusado com o motivo, e o saldo não muda | RF-001, RN-001 | Base |
| CA-003 | Um dia com créditos de 100,00 e 50,00 e débito de 30,00 | Ele consulta o consolidado do dia | Os créditos somam 150,00, os débitos somam 30,00 e o resultado do dia é 120,00 | RF-002, RF-003, RN-002, RN-003 | Decidido (DEC-007), com PRE-001 |
| CA-004 | Lançamentos em dois dias diferentes | Ele consulta um dos dias | O resultado do dia considera só os lançamentos daquele dia | RF-003, RN-003 | Base |
| CA-005 | O consolidado fora do ar | Ele registra, estorna ou consulta lançamentos | A operação funciona normalmente | RNF-001 | Base |
| CA-006 | Lançamentos e estornos registrados enquanto o consolidado estava fora | O consolidado volta e se atualiza | O saldo inclui todos os lançamentos ativos, cada um uma única vez, e nenhum estornado | RF-004, RNF-004, RN-004 | Base, com DEC-016 |
| CA-007 | 50 consultas ao consolidado por segundo durante a janela de medição | O teste termina | A perda de consultas é de no máximo 5% | RNF-002, RNF-003 | Decidido (DEC-012). Forma de contar no item 8 da proposta |
| CA-008 | Dois comerciantes com lançamentos no mesmo dia | Um deles consulta o consolidado, ou tenta alcançar o consolidado do outro | O saldo considera só os lançamentos dele, e o acesso aos dados do outro é negado | RF-002, RNF-009, RN-011 | Decidido (DEC-008) |
| CA-009 | Saldo anterior de 200,00 e resultado do dia de 120,00 | Ele consulta o consolidado do dia | O relatório mostra o saldo anterior de 200,00 e o saldo acumulado de 320,00 | RF-002, RN-006 | Decidido (DEC-007) |
| CA-010 | Um lançamento registrado por engano em um dia anterior | Ele o estorna hoje | O original permanece sem alteração. O estorno tem o mesmo valor, faz referência ao original, conta na data efetiva dele e guarda o próprio momento do registro | RF-005, RN-008, RN-015 | Decidido (DEC-010, DEC-015) |
| CA-011 | Hoje é o dia D | Ele registra com data igual ou anterior a D, e depois com data posterior a D | A primeira entra no saldo da data informada. A segunda é recusada com o motivo | RF-001, RN-007, RN-009 | Decidido (DEC-011). Virada do dia no item 4 da proposta |
| CA-012 | Um lançamento com valor zero ou negativo | Ele tenta registrar | O registro é recusado com o motivo | RF-001, RN-005 | Condicional ao item 1 da proposta (PRE-002) |
| CA-013 | Um saldo que ainda não inclui os últimos lançamentos | Ele consulta o consolidado | O relatório informa até quando está atualizado | RF-002, RN-012 | Condicional a QST-019 |
| CA-014 | Um envio repetido do mesmo lançamento, por falha de comunicação | O segundo envio chega | Só um lançamento existe. Dois lançamentos distintos de mesmo valor continuam sendo aceitos | RNF-004, RN-013 | Condicional ao item 6 da proposta (QST-013) |
| CA-015 | Uma pessoa não identificada | Tenta registrar ou consultar | O acesso é negado | RNF-005 | Condicional a QST-010 |
| CA-016 | Os dias 1, 2 e 3 do exemplo | No dia 3, ele registra um crédito de 40,00 com data do dia 1 | O resultado do dia 1 passa a 240,00. Os saldos acumulados passam a 240,00, 360,00 e 360,00. Os resultados dos dias 2 e 3 não mudam | RF-003, RN-006, RN-007, RN-020 | Decidido (DEC-007, DEC-011) |
| CA-017 | Estorno integral de crédito: os dias 1, 2 e 3 do exemplo, com um crédito de 50,00 no dia 1 | No dia 3, ele estorna esse crédito | O dia 1 passa a ter créditos de 250,00, débitos de 100,00 e resultado de 150,00. Os saldos acumulados passam a 150,00, 270,00 e 270,00. Os resultados dos dias 2 e 3 não mudam | RF-005, RN-008, RN-018, RN-020 | Decidido (DEC-010, DEC-015, DEC-016) |
| CA-018 | Operação normal | Um lançamento atual, um retroativo e um estorno são confirmados | Em até 5 segundos, o efeito de cada um consta do saldo de todos os dias que afeta | RNF-008 | Decidido (DEC-013). Forma de medir no item 7 da proposta |
| CA-019 | Um lançamento já estornado | Ele tenta estorná-lo de novo | A operação é recusada com o motivo. Nenhum registro é criado, e o saldo não muda | RF-005, RN-016 | Decidido (DEC-015) |
| CA-020 | Um dia sem outros lançamentos, com um crédito incorreto de 1.000,00 | Ele estorna esse crédito e registra um crédito de 100,00 | O relatório mostra créditos de 100,00, débitos de 0,00 e resultado de 100,00. O histórico mostra três registros | RF-002, RF-003, RF-005, RN-018 | Decidido (DEC-016) |
| CA-021 | Lançamentos nos dias 1 e 2 do exemplo, e outros fora desse período | Ele consulta o período do dia 1 ao dia 2 | Recebe todos os lançamentos com data efetiva nos dias 1 e 2, e nenhum outro. Cada um traz os dados de RF-006 | RF-006, RN-022, RN-023 | Decidido (DEC-014) |
| CA-022 | Os mesmos lançamentos | Ele consulta só o dia 1 | Recebe só os lançamentos com data efetiva no dia 1, inclusive os registrados em dias posteriores | RF-006, RN-023 | Decidido (DEC-014) |
| CA-023 | Um período válido sem lançamentos | Ele consulta esse período | Recebe uma lista vazia, sem erro | RF-006 | Decidido (DEC-014) |
| CA-024 | Um período com início posterior ao fim | Ele tenta consultar | A consulta é recusada com o motivo | RF-006, RN-023 | Decidido (DEC-014) |
| CA-025 | Dois comerciantes com lançamentos no mesmo período | Um deles consulta o período, ou tenta alcançar ou estornar um lançamento do outro | Recebe só os próprios lançamentos, e o acesso ao lançamento do outro é negado | RF-005, RF-006, RNF-009, RN-011, RN-022 | Decidido (DEC-008, DEC-014) |
| CA-026 | Um lançamento que foi estornado | Ele consulta o período da data efetiva | O original aparece como estornado, e o estorno, como lançamento de estorno. Cada um faz referência ao outro e mostra o próprio momento do registro | RF-006, RN-021, RN-022 | Decidido (DEC-014) |
| CA-027 | Estorno integral de débito: os dias 1, 2 e 3 do exemplo, com um débito de 100,00 no dia 1 | No dia 3, ele estorna esse débito | O dia 1 passa a ter créditos de 300,00, débitos de 0,00 e resultado de 300,00. Os saldos acumulados passam a 300,00, 420,00 e 420,00 | RF-005, RN-018, RN-020 | Decidido (DEC-015, DEC-016) |
| CA-028 | Um lançamento de estorno | Ele tenta estorná-lo | A operação é recusada com o motivo, e o saldo não muda. Para corrigir, ele registra um novo lançamento | RF-005, RN-017 | Decidido (DEC-015) |
| CA-029 | Um comerciante sem lançamentos anteriores | Ele registra um crédito de 80,00 e consulta o dia | O saldo anterior é 0,00, e o saldo acumulado é 80,00 | RF-002, RN-006, RN-014 | Condicional ao item 2 da proposta (PRE-006) |

RNF-006 e RNF-007 ainda não têm critério de aceite, porque falta uma medida (QST-011).

## Exclusões de escopo

Nenhum destes itens é pedido no enunciado. As exclusões com código `DEC` já foram decididas. As demais são propostas, sujeitas à homologação do PRD.

- Contas a pagar e a receber, previsão de caixa e lançamentos futuros.
- Categorias, centros de custo e orçamento.
- Conciliação bancária e integração com bancos, meios de pagamento ou sistemas de venda.
- Emissão fiscal e contabilidade formal.
- Cadastro e gestão de comerciantes, que pertencem a um domínio externo (DEC-009), e gestão de equipes e perfis.
- Mais de uma moeda.
- Fechamento definitivo do caixa, que impediria mudança em dias passados (DEC-011).
- Relatório consolidado por período (DEC-014).
- Estorno parcial (DEC-015).
- Interface visual, se QST-007 seguir a recomendação.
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
| Decisão de Rogério sobre a proposta de homologação | Homologação do PRD |
| Revisão independente desta documentação | Homologação do PRD |
| Repositório público no GitHub | Entrega (ENT-006) |

## Riscos de produto

Probabilidade e impacto são avaliações qualitativas nossas.

| ID | Risco | Prob. | Impacto | Resposta proposta |
| --- | --- | --- | --- | --- |
| RIS-001 | Entregar um saldo com significado diferente do esperado | Baixa | Alto | Mitigado por DEC-007 e DEC-016. Explicar o conteúdo do relatório no README |
| RIS-002 | Aplicar os 5% de perda aos lançamentos e tolerar perda de registro financeiro | Baixa | Alto | Mitigado por DEC-012. Declarar no repositório que a leitura é do projeto |
| RIS-003 | O comerciante decidir com base em saldo desatualizado, sem saber | Média | Médio | Meta de DEC-013 e aviso no relatório (QST-019) |
| RIS-004 | Requisitos moldados pela proposta arquitetural já existente | Média | Médio | Rastrear cada requisito ao enunciado e revisar os ADRs depois da aprovação do PRD |
| RIS-005 | Escopo crescer e comprometer testes, README ou execução local, que são eliminatórios | Média | Alto | Aprovar as exclusões e tratar extras como evolução |
| RIS-006 | Revisões por fase consumirem o prazo. Restam 9 dias corridos, com feriado de Natal | Alta | Alto | Homologar em bloco até 22/12/2026, meta definida por Rogério |
| RIS-007 | Hipóteses ficarem sem validação, pois não há acesso a um comerciante real | Alta | Médio | Declarar as hipóteses no repositório |
| RIS-008 | Arquivos de trabalho que não são documentação do projeto irem para o repositório público | Média | Médio | Levar só os arquivos escolhidos, sem copiar o histórico do repositório de rascunhos (QST-012) |
| RIS-009 | A dependência do cadastro externo interromper o registro de lançamentos | Média | Alto | Decidir QST-015 antes da arquitetura |
| RIS-010 | O comerciante estranhar que o saldo de um dia já consultado mudou, ou que o histórico não soma igual aos totais | Média | Médio | Consequência de DEC-010, DEC-011 e DEC-016. A situação do lançamento explica a diferença. Descrever no README |

## Evoluções futuras

Fora desta entrega. A lista serve de base para ENT-015.

- Interface visual (QST-007).
- Relatório consolidado por período. DEC-014 manteve o relatório diário.
- Fechamento definitivo de caixa.
- Fuso horário por comerciante, se QST-018 for aprovada com um único fuso.
- Regras para comerciante inativo no cadastro externo (QST-015).
- Exportação do relatório em arquivo.

## Proposta de homologação

As decisões tomadas cobrem os requisitos centrais. Os itens abaixo fecham o que ainda está como premissa, regra derivada ou critério condicional. São **recomendações da IA**, e nenhum está aprovado. Rogério pode aprovar tudo de uma vez ou apontar exceções.

| Item | Proposta | Resolve | Se não for aprovado |
| --- | --- | --- | --- |
| 1 | Crédito é entrada e débito é saída. O valor é sempre positivo. A mesma pessoa registra e consulta | PRE-001, PRE-002, PRE-004 | Mudam todos os cálculos e exemplos, ou surgem perfis de acesso |
| 2 | O saldo começa em zero. Dinheiro já existente entra como um crédito | PRE-006, RN-014 | É preciso criar um saldo de abertura |
| 3 | Só reais (BRL), com duas casas decimais, nesta entrega | PRE-003, RN-010 | O saldo passa a ser separado por moeda |
| 4 | O dia segue o fuso America/Sao_Paulo para todos os comerciantes | QST-018 | É preciso obter o fuso de cada comerciante no cadastro externo |
| 5 | Lançamento tem tipo, valor, data efetiva e descrição opcional. Sem data, vale a data atual. O estorno mostra o valor do original e o tipo oposto | QST-014 | Falta definir a entrada de RF-001 e a exibição de RF-006 |
| 6 | RNF-004 passa a ser requisito derivado formal de integridade financeira. O reenvio do mesmo lançamento não cria outro | RNF-004, RN-004, QST-013 | Perda e duplicidade ficam sem requisito que as proíba |
| 7 | A meta de 5 segundos fica como foi decidida, sem percentil. As medições registram todos os tempos, inclusive o maior. Só evidência e nova aprovação mudam a meta | RNF-008, DEC-013 | É preciso definir outra forma de cumprimento |
| 8 | Conta como perda a consulta válida que termina em timeout, recusa por excesso de carga ou erro do serviço. Saldo incorreto não é perda: é falha de integridade, com tolerância zero. Medição por 5 minutos no pico | QST-020, INC-012 | CA-007 fica sem forma de medir |
| 9 | As regras derivadas das decisões valem como escritas | RN-020, RN-023, OBJ-001 a OBJ-004 | Rever a regra apontada |
| 10 | As justificativas das decisões continuam rotuladas como propostas da IA, salvo as que Rogério confirmar | DEC-007 a DEC-016 | Rogério informa os próprios motivos |

As exclusões de escopo acima fazem parte da homologação.

## Questões em aberto

DEC-007 a DEC-016 decidiram QST-001 a QST-006, QST-008, QST-009, QST-016 e QST-017. Restam dez, detalhadas em [assumptions.md](assumptions.md#questões-em-aberto):

| Grupo | Questões |
| --- | --- |
| Necessárias para homologar o produto | QST-013, QST-014, QST-018 e QST-020, todas na proposta acima |
| Necessárias para definir a arquitetura | QST-010, QST-011 e QST-015 |
| Recomendações não bloqueantes | QST-012 e QST-019 |
| Evoluções futuras | QST-007 |
