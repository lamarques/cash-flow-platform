# ADR-0007: .NET 10 e PostgreSQL

Status: Aceito (DA-07). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

C# é obrigatório (RES-001). O modelo pede transação, unicidade, decimal exato e trava de linha, com execução local gratuita (DEC-029).

## Decisão

ASP.NET Core em .NET 10, versão de suporte longo, e PostgreSQL 18. Acesso com Npgsql e SQL explícito, porque a numeração e o avanço da posição dependem do comando exato.

## Alternativas

- **.NET 11:** o suporte [termina na mesma data](https://dotnet.microsoft.com/en-us/platform/support/policy). Nenhum recurso dele é necessário.
- **SQL Server:** atende tecnicamente. A edição gratuita completa não serve para produção.
- **SQLite e banco de documentos:** não oferecem a concorrência ou as garantias com a mesma simplicidade.
- **ORM completo:** esconderia os comandos críticos e pouco pouparia em quatro tabelas.

## Consequências

- (+) Sem custo de licença e com ferramentas conhecidas.
- (−) O SQL explícito exige testes contra um banco real.
