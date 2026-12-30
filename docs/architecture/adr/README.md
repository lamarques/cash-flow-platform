# Decisões arquiteturais

O direcionamento de todos os ADRs foi homologado por Rogério Lamarques em 29/12/2026, após parecer favorável da revisão independente. A revisão independente da implementação foi favorável. Em 30/12/2026, Rogério Lamarques homologou a solução para entrega e autorizou a integração à branch main, com as ressalvas descritas no [registro de homologação](../validacao-manual.md). A comparação detalhada está em [drivers e alternativas](../drivers-e-alternativas.md).

| ADR | Decisão | Origem |
| --- | --- | --- |
| [ADR-0001](0001-dois-servicos-com-bancos-proprios.md) | Dois serviços, cada um com seu banco | DA-01, DA-02 |
| [ADR-0002](0002-integracao-por-busca-http.md) | O Consolidado busca os movimentos por HTTP | DA-03 |
| [ADR-0003](0003-sequencia-controlada.md) | Sequência controlada na transação | DA-03 |
| [ADR-0004](0004-totais-por-dia.md) | Guardar totais por dia e somar o acumulado na leitura | DA-04 |
| [ADR-0005](0005-razao-so-com-insercoes.md) | Razão só com inserções e situação deduzida | DA-05 |
| [ADR-0006](0006-idempotencia-no-lancamento.md) | Identificação da operação gravada no lançamento | DA-06 |
| [ADR-0007](0007-dotnet-10-e-postgresql.md) | .NET 10 e PostgreSQL | DA-07 |
| [ADR-0008](0008-oauth-jwt-e-keycloak-local.md) | OAuth 2.0 e JWT, com Keycloak no ambiente local | DA-08 |
| [ADR-0009](0009-comerciante-vem-da-credencial.md) | A referência do comerciante vem da credencial | DA-09 |
| [ADR-0010](0010-bloqueio-diante-de-movimento-defeituoso.md) | Bloquear diante de movimento defeituoso | RAR-02 |

DA-10 (metas) e DA-11 (alcance) não têm ADR: são referências do projeto, e não escolhas de estrutura. Estão nas seções 6.1 e 7 de [drivers e alternativas](../drivers-e-alternativas.md).
