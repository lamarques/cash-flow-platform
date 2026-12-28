# Regras de negócio

Status: Draft. Versão 0.3, 21/12/2026.

A coluna "Situação" usa:

- **Explícita**: está no enunciado.
- **Aprovada**: decidida por Rogério, com o código da decisão. É escolha do projeto, não exigência da Verity.
- **Aguarda aprovação**: consequência do enunciado ou de decisão, ou premissa de baixo risco. Será aprovada com a homologação do PRD.
- **Aguarda decisão**: proposta que só vale se a recomendação da questão indicada for aceita.

| ID | Regra | Classe | Origem | Situação |
| --- | --- | --- | --- | --- |
| RN-001 | Todo lançamento é um débito ou um crédito | Explícito | ENU-DS | Explícita |
| RN-002 | Crédito aumenta o saldo. Débito diminui o saldo | Premissa | PRE-001 | Aguarda aprovação |
| RN-003 | O resultado do dia é a soma dos créditos ativos menos a soma dos débitos ativos daquele dia | Decisão aprovada | ENU-DS, DEC-007, DEC-016 | Aprovada: DEC-007 e DEC-016. O sentido de crédito e débito depende de PRE-001 |
| RN-004 | Cada lançamento ativo compõe o saldo exatamente uma vez. Lançamento estornado e estorno não compõem | Derivado | ENU-DS, RNF-004, DEC-016 | Aguarda aprovação, com RNF-004 |
| RN-005 | O valor do lançamento é maior que zero, e o sentido vem do tipo | Premissa | PRE-002 | Aguarda aprovação |
| RN-006 | O saldo acumulado ao final do dia é o saldo anterior mais o resultado do dia. O saldo anterior é o saldo acumulado do dia imediatamente anterior | Decisão aprovada | DEC-007 | Aprovada: DEC-007 |
| RN-007 | O lançamento conta no saldo da sua data efetiva, que é diferente do momento do registro | Decisão aprovada | DEC-011 | Aprovada: DEC-011 |
| RN-008 | A correção de um lançamento é um estorno. O original não é alterado nem excluído. O estorno faz referência a ele, conta na data efetiva dele e tem o próprio momento do registro | Decisão aprovada | DEC-010, DEC-015 | Aprovada: DEC-010 e DEC-015 |
| RN-009 | A data efetiva pode ser a atual ou anterior. Data futura é recusada | Decisão aprovada | DEC-011 | Aprovada: DEC-011 |
| RN-010 | Todos os valores estão em reais, com duas casas decimais | Premissa | PRE-003 | Aguarda aprovação |
| RN-011 | Todo lançamento pertence a um comerciante, que só acessa os próprios lançamentos e saldos | Decisão aprovada | DEC-008 | Aprovada: DEC-008 |
| RN-012 | O relatório informa até quando o saldo está atualizado | Hipótese | HIP-003 | Aguarda decisão: QST-019 |
| RN-013 | O reenvio do mesmo lançamento não cria outro. Lançamentos distintos com dados iguais são permitidos | Hipótese | Enunciado omisso | Aguarda decisão: QST-013 |
| RN-014 | Antes do primeiro lançamento, o saldo é zero. Dinheiro que já estava em caixa entra como um lançamento de crédito | Premissa | PRE-006 | Aguarda aprovação |
| RN-015 | O estorno é sempre integral. Não há estorno parcial | Decisão aprovada | DEC-015 | Aprovada: DEC-015 |
| RN-016 | Cada lançamento original só pode ser estornado uma vez | Decisão aprovada | DEC-015 | Aprovada: DEC-015 |
| RN-017 | Um estorno não pode ser estornado. Um estorno indevido é corrigido com um novo lançamento | Decisão aprovada | DEC-015 | Aprovada: DEC-015 |
| RN-018 | Os totais de créditos e débitos representam movimentações efetivas. Lançamento estornado e seu estorno ficam fora dos totais e permanecem no histórico. Vale para créditos e débitos | Decisão aprovada | DEC-016 | Aprovada: DEC-016 |
| RN-019 | A Cash Flow Platform não cria, altera nem gerencia o cadastro de comerciantes | Decisão aprovada | DEC-009 | Aprovada: DEC-009 |
| RN-020 | Lançamento retroativo e estorno mudam totais e resultado só da data efetiva, e mudam o saldo acumulado dessa data e de todas as seguintes | Derivado | DEC-007, DEC-010, DEC-011 e DEC-016 combinadas | Aguarda aprovação |
| RN-021 | Todo lançamento tem uma situação: ativo, estornado ou lançamento de estorno. O ativo passa a estornado quando é estornado. As outras duas situações não mudam | Decisão aprovada quanto às situações. A mudança entre elas é derivada de DEC-015 | DEC-014, DEC-015 | Aprovada: DEC-014 |
| RN-022 | O histórico mostra os lançamentos em qualquer situação, com a referência entre original e estorno, sempre restrito ao comerciante | Decisão aprovada | DEC-014 | Aprovada: DEC-014 |
| RN-023 | O período da consulta de lançamentos se refere à data efetiva e inclui o primeiro e o último dia. Um único dia é um período com início e fim iguais | Derivado | DEC-014, com DEC-011 | Aguarda aprovação |

O saldo pode ser negativo. O enunciado não proíbe, e recusar um débito por falta de saldo criaria uma regra que ninguém pediu.

Uma vez aprovadas, as regras valem juntas: nenhuma delas impede mudança em dia passado, porque o fechamento definitivo de caixa está fora do escopo (DEC-011).

## Exemplo

Situação inicial, com RN-014 e PRE-001:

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

## Consequências para os relatórios históricos

Valem para lançamentos retroativos e estornos, e decorrem de DEC-007, DEC-010, DEC-011 e DEC-016:

- O relatório de um dia passado mostra sempre a situação conhecida no momento da consulta. Consultas feitas em momentos diferentes podem trazer valores diferentes.
- A mudança se propaga para o saldo acumulado de todos os dias seguintes, inclusive o atual. Dias anteriores à data efetiva não mudam.
- O dia do engano fica certo, e o dia da correção não recebe um movimento que não ocorreu nele.
- O produto não guarda a versão antiga do relatório. O momento do registro de cada lançamento e estorno permite explicar a diferença.
- Um estorno reduz o total de créditos ou de débitos do dia original, e nunca aumenta o total do lado oposto.
- Depois de um estorno, a soma simples de tudo o que aparece no histórico não coincide com os totais. Coincide a soma dos lançamentos ativos.
- O estorno de um crédito pode deixar negativo o saldo de dias passados. Isso não é impedido.
