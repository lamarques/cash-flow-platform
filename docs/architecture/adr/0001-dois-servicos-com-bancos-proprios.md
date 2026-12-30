# ADR-0001: dois serviços, cada um com seu banco

Status: Aceito (DA-01, DA-02). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

O enunciado pede um serviço de lançamentos e um de consolidado, e exige que o primeiro sobreviva à queda do segundo (RES-005, RNF-001). O pico de consultas recai só sobre o consolidado (RNF-002).

## Decisão

Dois processos independentes em um só repositório, cada um com sua instância de PostgreSQL. Dentro do Consolidado, consolidação e relatório são módulos do mesmo processo.

## Alternativas

- **Um processo com módulos:** mais simples, mas uma falha de processo derruba os dois.
- **Dois processos com banco comum:** quase tudo seria mais fácil, sem atraso e sem integração. A carga do pico, porém, disputaria o banco do registro, e o esquema viraria contrato.
- **Uma instância com dois bancos lógicos:** economiza um contêiner e mantém a falha comum.

## Consequências

- (+) Falha, carga e publicação isoladas. O teste de RNF-001 pode desligar o Consolidado inteiro.
- (−) Consistência eventual e uma integração para construir.
- (−) Dados de movimento resumidos em dois lugares, com reconstrução prevista.
