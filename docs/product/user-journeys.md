# Jornadas dos usuários

Status: Draft, candidata revisada à versão 1.0, de 28/12/2026. Revisão técnica independente concluída; a homologação formal depende da aprovação de Rogério Lamarques.

O enunciado cita só o comerciante e não descreve a rotina dele. As jornadas são uma construção nossa a partir dos requisitos, sem entrevista com usuários reais.

## Stakeholders

| Quem | Interesse | Base |
| --- | --- | --- |
| Comerciante | Registrar lançamentos e conhecer o saldo diário, sem expor seus dados a outros | Enunciado, DEC-008 |
| Domínio de cadastro de comerciantes | Manter os dados cadastrais e a referência de cada comerciante. É externo à plataforma | DEC-009 |
| Rogério Lamarques, responsável pelo projeto | Decidir escopo, regras e entrega | F01 |
| Empresa avaliadora | Avaliar conhecimento, decisões e boas práticas | Enunciado e EMAIL |
| Revisor independente | Validar consistência e governança | F01 |

A empresa avaliadora é stakeholder do desafio, não usuária do produto. Funcionários e contador do comerciante podem ter interesse, mas o enunciado não os cita, e eles não geram requisitos.

## Jornada 1: registrar um lançamento

Requisitos: RF-001, RNF-001, RNF-008. Critérios: CA-001, CA-002, CA-005, CA-011, CA-012, CA-014, CA-015, CA-016, CA-018, CA-032, CA-033, CA-034.

1. Ocorre uma entrada ou saída de dinheiro.
2. O comerciante informa o tipo, o valor e, se quiser, uma descrição e a data efetiva, que pode ser hoje ou um dia anterior. Sem data, vale a atual (DEC-022).
3. O produto confere os dados e confirma o registro.
4. Em operação normal, o efeito do lançamento aparece no saldo em até 5 segundos (DEC-013).

| Cenário | Resultado esperado |
| --- | --- |
| Dados inválidos, inclusive valor com mais de duas casas decimais | Recusa com o motivo. Nada é registrado nem arredondado (DEC-020) |
| Consolidado fora do ar | O registro é confirmado normalmente |
| Sem resposta, e a mesma solicitação é reenviada | Só um lançamento existe, e ele recebe o resultado original (DEC-023) |
| A mesma identificação de operação volta com dados diferentes | Conflito. Nada é registrado nem alterado (DEC-023) |
| Outra operação com dados iguais | Aceita, se for válida (DEC-023) |
| Data anterior | Conta na data informada e muda o saldo acumulado dos dias seguintes (DEC-011, RN-020) |
| Data futura, pelo calendário de America/Sao_Paulo | Recusa com o motivo (DEC-011, DEC-021) |
| Comerciante desconhecido pelo cadastro, ou cadastro fora do ar | Em aberto (QST-015) |

## Jornada 2: consultar o saldo diário

Requisitos: RF-002, RF-003, RNF-002, RNF-003, RNF-009. Critérios: CA-003, CA-004, CA-007, CA-008, CA-009, CA-013, CA-015, CA-020, CA-029, CA-035.

1. O comerciante escolhe um dia.
2. O produto apresenta o saldo anterior, os créditos, os débitos, o resultado do dia e o saldo acumulado (DEC-007).
3. O comerciante compara o saldo acumulado com o dinheiro que tem.

O passo 3 é uma suposição ligada à HIP-001.

| Cenário | Resultado esperado |
| --- | --- |
| Dia sem lançamentos | Resultado zero e saldo acumulado igual ao anterior |
| Dia já consultado que recebeu lançamento retroativo ou estorno | Mostra os valores atuais, que podem diferir da consulta anterior |
| Lançamento recente ainda não incluído | O relatório informa o momento da última atualização, sem garantir que tudo já foi processado (DEC-028) |
| Pico de consultas | A perda é de no máximo 5% das consultas (DEC-012) |
| Outro comerciante | Seus dados não aparecem nem entram no cálculo (DEC-008) |
| Consolidado fora do ar | A consulta falha com aviso claro. O registro continua |

## Jornada 3: continuar trabalhando durante uma falha

Requisitos: RNF-001, RF-004, RF-005, RF-006, RNF-004. Critérios: CA-005, CA-006, CA-031.

1. O consolidado para de funcionar.
2. O comerciante continua registrando, estornando e consultando lançamentos.
3. O consolidado volta.
4. Os saldos passam a refletir os efeitos de todos os lançamentos e estornos confirmados, considerando só as movimentações efetivas, sem ação do comerciante.
5. O histórico guarda todos os registros confirmados, inclusive os que não entram nos totais.

Esta jornada é a que melhor demonstra a prioridade declarada no enunciado.

## Jornada 4: corrigir um lançamento

A correção por estorno é decisão do projeto (DEC-010, DEC-015); o enunciado não a pede. Requisitos: RF-005, RF-006. Critérios: CA-010, CA-017, CA-018, CA-019, CA-020, CA-026, CA-027, CA-028, CA-030, CA-032.

1. O comerciante percebe um valor errado ao consultar os lançamentos (jornada 5).
2. Ele estorna o lançamento errado. O estorno conta na data efetiva do original, mesmo que seja feito dias depois.
3. Ele registra o lançamento correto, com a data efetiva em que o movimento ocorreu.
4. O resultado daquele dia fica certo, e o saldo acumulado dele e dos dias seguintes se ajusta.
5. Só o lançamento correto entra nos totais. O errado, o estorno e o correto continuam no histórico, com os dados originais intactos.

| Cenário | Resultado esperado |
| --- | --- |
| Sem resposta, e a mesma solicitação de estorno é reenviada | Nenhum novo estorno. Ele recebe o resultado original (DEC-023) |
| Nova solicitação de estorno sobre um lançamento já estornado | Recusa com o motivo (DEC-015) |
| Estornar só parte do valor | Não é possível. Ele estorna tudo e registra o valor correto (DEC-015) |
| Estorno feito por engano | O estorno não pode ser estornado. Ele registra um novo lançamento (DEC-015) |
| Estorno que deixa negativo o saldo de um dia | Aceito |
| Lançamento de outro comerciante | Acesso negado (DEC-008) |

## Jornada 5: consultar o histórico de lançamentos

A consulta é decisão do projeto (DEC-014). Requisito: RF-006. Critérios: CA-021 a CA-026.

1. O comerciante informa um período ou um único dia.
2. O produto lista os lançamentos dele nesse período, com a situação de cada um.
3. Ele localiza um lançamento e, se for o caso, vê o estorno ou o original ligado a ele.

| Cenário | Resultado esperado |
| --- | --- |
| Período sem lançamentos | Lista vazia, sem erro |
| Início depois do fim | Recusa com o motivo |
| Lançamento estornado | Aparece como estornado, com a referência ao estorno. O estorno aparece com o tipo oposto, que não entra nos totais (DEC-022) |
| Muitos lançamentos no período | Todos podem ser alcançados. A forma de dividir o resultado será definida na arquitetura |

A consulta não calcula saldo. Para isso, o comerciante usa o relatório diário da jornada 2.
