# Regras de negócio

Status: Draft, candidata revisada à versão 1.0, de 28/12/2026. Revisão técnica independente concluída; a homologação formal depende da aprovação de Rogério Lamarques.

A coluna "Situação" usa:

- **Explícita**: está no enunciado.
- **Aprovada**: decidida por Rogério, com o código da decisão. É escolha do projeto, não exigência da Verity.
- **Aguarda aprovação formal**: regra derivada do enunciado ou de decisões, com parecer favorável da revisão independente ([item 9](assumptions.md#itens-submetidos-à-homologação)).

| ID | Regra | Classe | Origem | Situação |
| --- | --- | --- | --- | --- |
| RN-001 | Todo lançamento é um débito ou um crédito | Explícito | ENU-DS | Explícita |
| RN-002 | Crédito representa entrada e débito representa saída. Quando a movimentação está ativa, o crédito aumenta o saldo e o débito diminui. Estornos seguem RN-018 | Decisão aprovada | PRE-001, DEC-018 | Aprovada: DEC-018 |
| RN-003 | O resultado do dia é a soma dos créditos ativos menos a soma dos débitos ativos daquele dia | Decisão aprovada | ENU-DS, DEC-007, DEC-016, DEC-018 | Aprovada: DEC-007, DEC-016 e DEC-018 |
| RN-004 | Cada movimentação efetiva compõe totais e saldos exatamente uma vez. Lançamento estornado e estorno não compõem | Decisão aprovada | ENU-DS, RNF-004, DEC-016, DEC-023 | Aprovada: DEC-016 e DEC-023 |
| RN-005 | O valor do lançamento é maior que zero, e o sentido vem do tipo | Decisão aprovada | PRE-002, DEC-018 | Aprovada: DEC-018 |
| RN-006 | O saldo acumulado ao final do dia é o saldo anterior mais o resultado do dia. O saldo anterior é o saldo acumulado do dia imediatamente anterior | Decisão aprovada | DEC-007 | Aprovada: DEC-007 |
| RN-007 | O lançamento conta no saldo da sua data efetiva, conceito distinto do momento do registro, ainda que coincidam no mesmo dia de negócio. Se a data efetiva não for informada, vale a data atual | Decisão aprovada | DEC-011, DEC-022 | Aprovada: DEC-011 e DEC-022 |
| RN-008 | A correção de um lançamento é um estorno. Os dados originais da movimentação não são alterados nem excluídos. O estorno faz referência ao original, conta na data efetiva dele e tem o próprio momento do registro | Decisão aprovada | DEC-010, DEC-015 | Aprovada: DEC-010 e DEC-015 |
| RN-009 | A data efetiva pode ser a atual ou anterior. Data futura é recusada. A data atual é a de America/Sao_Paulo | Decisão aprovada | DEC-011, DEC-021 | Aprovada: DEC-011 e DEC-021 |
| RN-010 | Todos os valores estão em reais (BRL), com duas casas decimais. Valor com precisão superior é recusado, sem arredondamento | Decisão aprovada | PRE-003, DEC-020 | Aprovada: DEC-020 |
| RN-011 | Todo lançamento pertence a um comerciante, que só acessa os próprios lançamentos e saldos | Decisão aprovada | DEC-008 | Aprovada: DEC-008 |
| RN-012 | O relatório informa o momento da sua última atualização. A informação não garante que todos os lançamentos confirmados até então já foram processados | Decisão aprovada | HIP-003, DEC-028 | Aprovada: DEC-028 |
| RN-013 | O reenvio da mesma operação, de lançamento ou de estorno, com os mesmos dados não cria outro registro e devolve o resultado original. A mesma identificação de operação com dados diferentes produz conflito: nada é registrado nem alterado. Operações distintas com dados iguais são admitidas, se válidas | Decisão aprovada | DEC-023 | Aprovada: DEC-023 |
| RN-014 | Antes do primeiro lançamento, o saldo é zero. Dinheiro que já estava em caixa pode ser registrado como crédito inicial, e aparece no total de créditos do seu dia. É uma simplificação do MVP | Decisão aprovada | PRE-006, DEC-019 | Aprovada: DEC-019 |
| RN-015 | O estorno é sempre integral. Não há estorno parcial | Decisão aprovada | DEC-015 | Aprovada: DEC-015 |
| RN-016 | Cada lançamento original só pode ser estornado uma vez. Uma nova solicitação de estorno sobre um lançamento já estornado é recusada | Decisão aprovada | DEC-015 | Aprovada: DEC-015 |
| RN-017 | Um estorno não pode ser estornado. Um estorno indevido é corrigido com um novo lançamento | Decisão aprovada | DEC-015 | Aprovada: DEC-015 |
| RN-018 | Os totais de créditos e débitos representam movimentações efetivas. Lançamento estornado e seu estorno ficam fora dos totais e permanecem no histórico. Vale para créditos e débitos | Decisão aprovada | DEC-016 | Aprovada: DEC-016 |
| RN-019 | A Cash Flow Platform não cria, altera nem gerencia o cadastro de comerciantes | Decisão aprovada | DEC-009 | Aprovada: DEC-009 |
| RN-020 | Lançamento retroativo e estorno mudam totais e resultado só da data efetiva, e mudam o saldo acumulado dessa data e de todas as seguintes | Derivado | DEC-007, DEC-010, DEC-011 e DEC-016 combinadas | Aguarda aprovação formal: item 9 |
| RN-021 | Todo lançamento tem uma situação: ativo, estornado ou lançamento de estorno. O ativo passa a estornado quando existe um estorno válido associado a ele, sem mudança nos dados originais. As outras duas situações não mudam | Decisão aprovada quanto às situações. A evolução entre elas é derivada de DEC-015 | DEC-014, DEC-015 | Situações aprovadas em DEC-014. A evolução recebeu parecer favorável e aguarda aprovação formal: item 9 |
| RN-022 | O histórico mostra os lançamentos em qualquer situação, com a referência entre original e estorno, sempre restrito ao comerciante. O estorno aparece com o mesmo valor e o tipo oposto ao do original. Esse tipo é informação do histórico e não entra nos totais | Decisão aprovada | DEC-014, DEC-022 | Aprovada: DEC-014 e DEC-022 |
| RN-023 | O período da consulta de lançamentos se refere à data efetiva e inclui o primeiro e o último dia. Um único dia é um período com início e fim iguais | Derivado | DEC-014, com DEC-011 | Aguarda aprovação formal: item 9 |

O saldo pode ser negativo. O enunciado não proíbe, e recusar um débito por falta de saldo criaria uma regra que ninguém pediu.

As regras valem juntas: nenhuma delas impede mudança em dia passado, porque o fechamento definitivo de caixa está fora do escopo (DEC-011).

## Exemplo

Situação inicial, com DEC-018 e DEC-019:

| Dia | Saldo anterior | Créditos | Débitos | Resultado do dia | Saldo acumulado |
| --- | --- | --- | --- | --- | --- |
| 1 | 0,00 | 300,00 | 100,00 | 200,00 | 200,00 |
| 2 | 200,00 | 150,00 | 30,00 | 120,00 | 320,00 |
| 3, sem lançamentos | 320,00 | 0,00 | 0,00 | 0,00 | 320,00 |

Os créditos do dia 1 incluem um lançamento de 50,00, e os débitos do dia 1 são um único lançamento de 100,00.

Efeito de três operações feitas no dia 3, cada uma aplicada isoladamente à situação inicial:

| Operação | Créditos do dia 1 | Débitos do dia 1 | Resultado do dia 1 | Dias 2 e 3 | Saldo acumulado dos dias 1, 2 e 3 |
| --- | --- | --- | --- | --- | --- |
| Crédito retroativo de 40,00 com data do dia 1 | 340,00 | 100,00 | 240,00 | Resultados não mudam | 240,00, 360,00 e 360,00 |
| Estorno do crédito de 50,00 do dia 1 | 250,00 | 100,00 | 150,00 | Resultados não mudam | 150,00, 270,00 e 270,00 |
| Estorno do débito de 100,00 do dia 1 | 300,00 | 0,00 | 300,00 | Resultados não mudam | 300,00, 420,00 e 420,00 |

### Correção no mesmo dia

Exemplo aprovado em DEC-016, em um dia sem outros lançamentos:

| Registro | Situação | Entra nos totais? |
| --- | --- | --- |
| Crédito de 1.000,00, incorreto | Estornado | Não |
| Estorno integral do crédito de 1.000,00 | Lançamento de estorno | Não |
| Crédito de 100,00, correto | Ativo | Sim |

O dia mostra 100,00 de créditos, 0,00 de débitos e resultado de 100,00. O histórico guarda os três registros. A regra é a mesma para um débito incorreto.

### Cenário de integridade

O consolidado para no dia 3. Partindo da situação inicial, são confirmadas seis operações durante a falha:

| Operação | Data efetiva | Situação ao final | Entra nos totais? |
| --- | --- | --- | --- |
| Crédito de 500,00 | Dia 3 | Ativo | Sim |
| Débito de 500,00 | Dia 3 | Ativo | Sim |
| Crédito retroativo de 40,00 | Dia 1 | Ativo | Sim |
| Estorno do crédito de 50,00 do dia 1 | Dia 1 | Lançamento de estorno | Não |
| Crédito de 70,00, incorreto | Dia 3 | Estornado | Não |
| Estorno do crédito de 70,00 | Dia 3 | Lançamento de estorno | Não |

Depois que o consolidado volta e se atualiza:

| Dia | Saldo anterior | Créditos | Débitos | Resultado do dia | Saldo acumulado |
| --- | --- | --- | --- | --- | --- |
| 1 | 0,00 | 290,00 | 100,00 | 190,00 | 190,00 |
| 2 | 190,00 | 150,00 | 30,00 | 120,00 | 310,00 |
| 3 | 310,00 | 500,00 | 500,00 | 0,00 | 310,00 |

O histórico ganha seis registros, e o crédito de 50,00 do dia 1 passa a estornado.

O saldo acumulado do dia 3 seria 310,00 mesmo que o crédito e o débito de 500,00 tivessem se perdido. Só os totais e o histórico revelam a falta. Por isso, conferir o saldo não basta para comprovar a integridade (RNF-004).

## Imutabilidade e situação

RN-008 e RN-021 tratam de coisas diferentes:

- **Dados originais da movimentação**: comerciante, identificador, tipo, valor, data efetiva, momento do registro e descrição. Nunca mudam depois da confirmação.
- **Situação**: diz se existe um estorno válido associado. Passa de ativo para estornado sem tocar nos dados originais.

Como a situação será representada ou obtida é decisão da arquitetura.

## Consequências para os relatórios históricos

Valem para lançamentos retroativos e estornos, e decorrem de DEC-007, DEC-010, DEC-011 e DEC-016:

- O relatório de um dia passado mostra sempre a situação conhecida no momento da consulta. Consultas feitas em momentos diferentes podem trazer valores diferentes.
- A mudança se propaga para o saldo acumulado de todos os dias seguintes, inclusive o atual. Dias anteriores à data efetiva não mudam.
- O dia do engano fica certo, e o dia da correção não recebe um movimento que não ocorreu nele.
- O produto não guarda a versão antiga do relatório. O momento do registro de cada lançamento e estorno permite explicar a diferença.
- Um estorno reduz o total de créditos ou de débitos do dia original, e nunca aumenta o total do lado oposto.
- Depois de um estorno, a soma simples de tudo o que aparece no histórico não coincide com os totais. Coincide a soma dos lançamentos ativos.
- O estorno de um crédito pode deixar negativo o saldo de dias passados. Isso não é impedido.
