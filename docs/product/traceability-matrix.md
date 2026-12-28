# Matriz de rastreabilidade

Status: Draft. Versão 0.3, 21/12/2026.

## Do enunciado aos critérios de aceite

Questões já decididas aparecem pelo código da decisão. Requisitos nascidos de decisão do projeto estão na tabela seguinte.

| Origem | Trecho | Requisitos | Regras | Critérios | Decisões | Questões abertas |
| --- | --- | --- | --- | --- | --- | --- |
| ENU-DS | "controlar o seu fluxo de caixa diário com os lançamentos (débitos e créditos)" | RF-001 | RN-001, RN-002, RN-005, RN-007, RN-009, RN-010 | CA-001, CA-002, CA-011, CA-012 | DEC-008, DEC-011 | QST-014, QST-018 |
| ENU-DS | "relatório que disponibilize o saldo diário consolidado" | RF-002, RF-003 | RN-002, RN-003, RN-006, RN-012, RN-014, RN-018, RN-020 | CA-003, CA-004, CA-009, CA-013, CA-016, CA-020, CA-029 | DEC-007, DEC-014, DEC-016 | QST-019 |
| ENU-RN | "Serviço que faça o controle de lançamentos" | RF-001, RF-006, RES-005 | RN-001, RN-021, RN-022 | CA-001, CA-021 | DEC-014 | QST-007 |
| ENU-RN | "Serviço do consolidado diário" | RF-002, RF-003, RES-005 | RN-003 | CA-003, CA-004 | DEC-007 | QST-007 |
| ENU-NF | "não deve ficar indisponível se o sistema de consolidado diário cair" | RNF-001, RF-004 | RN-004 | CA-005, CA-006 | Nenhuma | QST-015 |
| ENU-NF | "50 requisições por segundo, com no máximo 5% de perda" | RNF-002, RNF-003 | Nenhuma | CA-007 | DEC-012 | QST-020 |
| ENU-DS, ENU-PA | Saldo formado pelos lançamentos; "Integridade" | RNF-004 | RN-004, RN-013 | CA-006, CA-014 | DEC-012, DEC-016 | QST-013 |
| ENU-OD | "Segurança: Proteja os dados e sistemas contra ameaças" | RNF-005 | RN-011 | CA-008, CA-015, CA-025 | DEC-008 | QST-010 |
| ENU-OD | "Escalabilidade" e "Resiliência" | RNF-006, RNF-007 | Nenhuma | Falta medida | Nenhuma | QST-011 |

## Das decisões do projeto aos critérios de aceite

Estes itens não são exigência explícita da Verity.

| Decisão | Questão de origem | Requisitos | Regras | Critérios | Questões abertas |
| --- | --- | --- | --- | --- | --- |
| DEC-007 | QST-001 | RF-002 | RN-003, RN-006, RN-020 | CA-003, CA-009, CA-016 | Nenhuma |
| DEC-008 | QST-002 | RNF-009 | RN-011 | CA-008, CA-025 | QST-010, QST-018 |
| DEC-009 | QST-002 | DEP-001 | RN-019 | Nenhum: é limite de escopo | QST-015 |
| DEC-010 | QST-003 | RF-005 | RN-008, RN-020 | CA-010, CA-017 | Nenhuma |
| DEC-011 | QST-004 | RF-001 | RN-007, RN-009, RN-020 | CA-011, CA-016 | QST-014, QST-018 |
| DEC-012 | QST-005 | RNF-003, RNF-004 | RN-004 | CA-006, CA-007 | QST-020 |
| DEC-013 | QST-006 | RNF-008 | RN-012 | CA-018 | QST-011, QST-019 |
| DEC-014 | QST-009, QST-008 | RF-006 | RN-021, RN-022, RN-023 | CA-021, CA-022, CA-023, CA-024, CA-025, CA-026 | QST-014 |
| DEC-015 | QST-016 | RF-005 | RN-008, RN-015, RN-016, RN-017 | CA-010, CA-017, CA-019, CA-027, CA-028 | Nenhuma |
| DEC-016 | QST-017 | RF-002, RF-003 | RN-003, RN-004, RN-018, RN-020 | CA-006, CA-017, CA-020, CA-027 | Nenhuma |

## Entrega

| Origem | Requisitos de entrega | Restrições | Questões |
| --- | --- | --- | --- |
| ENU-RT | ENT-001 a ENT-007, ENT-014 | RES-001, RES-002, RES-004 | QST-012 |
| ENU-OD | ENT-009 a ENT-013 | Nenhuma | QST-010, QST-011 |
| ENU-OB | ENT-015 | Nenhuma | Nenhuma |
| EMAIL | ENT-002, ENT-005 a ENT-008 | RES-001, RES-002, RES-003 | QST-012 |

## Dos objetivos aos requisitos

| Objetivo | Requisitos |
| --- | --- |
| OBJ-001 | RF-001, RF-005, RF-006 |
| OBJ-002 | RF-002, RF-003, RF-004, RF-005, RNF-004, RNF-008 |
| OBJ-003 | RF-004, RNF-001 |
| OBJ-004 | RNF-002, RNF-003 |

RNF-005 a RNF-007 vêm do objetivo do desafio e não de um objetivo do comerciante. Por isso não aparecem nesta tabela. RNF-009 vem de DEC-008 e vale para todos os objetivos.

## Lacunas conhecidas

- RNF-006 e RNF-007 não têm critério de aceite até a decisão de QST-011.
- RN-010, sobre moeda e casas decimais, não tem critério próprio. Os exemplos usam duas casas.
- RN-019 é um limite de escopo e não tem critério.
- CA-012, CA-014 e CA-029 dependem da [proposta de homologação](prd.md#proposta-de-homologação). CA-013 depende de QST-019, e CA-015, de QST-010.
- A ligação com ADRs, componentes, histórias e testes será feita nas próximas fases, depois da homologação do PRD. Os impactos já conhecidos estão em [assumptions.md](assumptions.md#impactos-sobre-a-arquitetura-exploratória).
