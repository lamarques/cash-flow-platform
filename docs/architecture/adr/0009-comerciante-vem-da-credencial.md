# ADR-0009: a referência do comerciante vem da credencial

Status: Aceito (DA-09). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

O cadastro é externo, e sua queda não pode parar o registro (DEP-001, RIS-009, QST-015).

## Decisão

Os serviços confiam no `comerciante_id` da credencial assinada e nunca consultam o cadastro. A integração externa entre cadastro e identidade decide quem recebe ou renova credencial.

## Alternativas

- **Consultar a cada lançamento:** sempre atual, mas cria outra forma de parar o registro.
- **Cópia local do cadastro:** outra integração com um sistema que ainda não existe.
- **Aceitar qualquer referência:** permite dados sem dono.

## Consequências

- (+) O registro independe do cadastro.
- (−) **Risco aceito (RAR-08):** a desativação impede novas credenciais, mas as já emitidas valem por até 15 minutos. Não há revogação imediata.
