# Visão do produto

Status: Draft, candidata revisada à versão 1.0, de 28/12/2026. Revisão técnica independente concluída; a homologação formal depende da aprovação de Rogério Lamarques.

## Contexto

O enunciado descreve o negócio em uma frase: "Um comerciante precisa controlar o seu fluxo de caixa diário com os lançamentos (débitos e créditos), também precisa de um relatório que disponibilize o saldo diário consolidado" (ENU-DS).

Ele não informa o ramo, o porte, o volume de lançamentos, como o controle é feito hoje nem quantos comerciantes existem. As lacunas que afetam o produto são tratadas por decisões do projeto, reunidas no [registro de decisões](assumptions.md#registro-de-decisões), ou continuam abertas em [assumptions.md](assumptions.md).

## Problema

O comerciante tem duas necessidades ligadas, mas com exigências diferentes:

1. **Registrar** cada débito e crédito. O registro não pode parar quando o consolidado parar (ENU-NF).
2. **Saber o saldo de cada dia** sem somar os lançamentos por conta própria. Em dias de pico, essa parte recebe 50 requisições por segundo e admite até 5% de perda (ENU-NF). O projeto aplica esse limite só às consultas (DEC-012).

O próprio enunciado mostra a prioridade: a indisponibilidade do consolidado é prevista, mas não pode atingir o registro.

## Visão

Para comerciantes que precisam controlar o caixa do dia, o produto registra débitos e créditos e informa o resultado de cada dia e o saldo acumulado. O histórico pode ser consultado por período, inclusive o que foi corrigido. Cada comerciante vê só os próprios dados, e o registro continua disponível mesmo quando o consolidado estiver fora do ar.

## Proposta de valor

| Necessidade | Valor entregue | Origem |
| --- | --- | --- |
| Controlar entradas e saídas | Todos os lançamentos em um só lugar | ENU-DS |
| Conhecer o saldo do dia | Relatório pronto, com o resultado do dia e o saldo acumulado | ENU-DS, DEC-007 |
| Conferir o que foi registrado | Consulta de lançamentos por período, com a situação de cada um | DEC-014 |
| Corrigir um engano sem perder o histórico | Estorno integral, ligado ao lançamento original | DEC-010, DEC-015 |
| Ver totais que correspondem ao que ocorreu | Lançamentos estornados ficam fora dos totais | DEC-016 |
| Não interromper o controle | Registro independente do consolidado | ENU-NF |
| Consultar em dias de pico | Consulta atendida dentro do limite de perda | ENU-NF |

## Público-alvo

O comerciante é o único usuário citado no enunciado. O projeto decidiu atender vários comerciantes, com dados financeiros isolados (DEC-008). O cadastro deles pertence a um domínio externo (DEC-009). Outros interessados estão em [user-journeys.md](user-journeys.md#stakeholders).

## Objetivos de negócio

O enunciado não lista objetivos de negócio. Todos abaixo são derivados, receberam parecer favorável da revisão independente e aguardam aprovação formal ([item 9](assumptions.md#itens-submetidos-à-homologação)).

| ID | Objetivo | Origem |
| --- | --- | --- |
| OBJ-001 | Permitir que o comerciante controle o caixa diário por meio de débitos e créditos | ENU-DS, ENU-RN |
| OBJ-002 | Informar ao comerciante o saldo diário consolidado, de forma confiável | ENU-DS, ENU-RN |
| OBJ-003 | Preservar a capacidade de registrar lançamentos durante falhas do consolidado | ENU-NF |
| OBJ-004 | Atender às consultas do consolidado nos dias de pico | ENU-NF, com a interpretação de DEC-012 |

## Indicadores de sucesso

| Indicador | Alvo | Objetivo | Natureza do alvo |
| --- | --- | --- | --- |
| Registro de lançamentos com o consolidado fora do ar | Continua funcionando | OBJ-003 | Explícito (RNF-001) |
| Perda de consultas a 50 por segundo | No máximo 5% | OBJ-004 | Número explícito (RNF-002, RNF-003), aplicado a consultas por DEC-012 e medido conforme DEC-025 |
| Lançamentos e estornos confirmados que faltam ou se repetem no histórico | Zero | OBJ-001 | Derivado (RNF-004) |
| Diferença entre o consolidado atualizado e as movimentações efetivas, em totais, resultado ou saldo | Zero | OBJ-002 | Derivado (RNF-004), com DEC-016 |
| Atraso de consolidação em operação normal | Até 5 segundos, meta inicial | OBJ-002 | Decisão do projeto (DEC-013, DEC-024), a validar por medição |

Indicadores de adoção, economia de tempo ou receita não foram propostos: não há dado que os sustente.

O sucesso da entrega do desafio é avaliado à parte, em [delivery-requirements.md](delivery-requirements.md).
