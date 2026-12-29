# ADR-0004: guardar totais por dia e somar o acumulado na leitura

Status: Aceito quanto ao direcionamento (DA-04), homologado por Rogério Lamarques em 29/12/2026. Consolidação definitiva pendente da revisão da implementação.

## Contexto

Um movimento retroativo ou um estorno muda o saldo acumulado de todos os dias seguintes (RN-020). O relatório recebe 50 consultas por segundo.

## Decisão

Guardar créditos e débitos por comerciante e dia. O saldo anterior é a soma dos dias anteriores, feita na consulta. Sem cache.

## Alternativas

- **Somar o razão a cada consulta:** cerca de dez vezes mais lento no experimento E5 e crescente com o número de lançamentos.
- **Guardar o acumulado:** leitura de uma linha, mas cada retroativo reescreve todos os dias seguintes.
- **Fechamento mensal intermediário:** evolução, se o histórico crescer.

## Consequências

- (+) Retroativo e estorno alteram uma linha. Os dias seguintes ficam certos por construção.
- (−) A leitura cresce com o número de dias. Com dez anos, p95 de 2,3 ms no banco.
