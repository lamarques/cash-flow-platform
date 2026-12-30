# ADR-0005: razão só com inserções e situação deduzida

Status: Aceito (DA-05). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

Os dados originais nunca mudam (RN-008), mas a situação evolui de ativo para estornado (RN-021). O estorno conta na data do original e fica fora dos totais (DEC-010, DEC-016).

## Decisão

O estorno é uma nova linha que aponta para o original. A situação é deduzida dessa ligação. O usuário da aplicação não tem permissão de alterar nem excluir. Uma restrição de unicidade impede o segundo estorno.

## Alternativas

- **Coluna de situação:** exige alterar o original e pode divergir.
- **Event sourcing completo:** o lançamento já é um fato imutável. Acrescentaria reconstrução e versões sem requisito.

## Consequências

- (+) A imutabilidade é garantida pelo banco, e não só pelo código.
- (+) A mesma tabela serve ao histórico e à integração.
- (−) A consulta precisa de uma junção.
