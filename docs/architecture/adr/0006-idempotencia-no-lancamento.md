# ADR-0006: identificação da operação gravada no lançamento

Status: Aceito (DA-06). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

O reenvio devolve o resultado original, e a mesma identificação com dados diferentes gera conflito (DEC-023). Dados iguais em operações distintas são válidos.

## Decisão

Cabeçalho `Idempotency-Key` obrigatório, gravado na própria linha com a impressão do pedido recebido. Única por comerciante, comum a lançamento e estorno, sem prazo.

A resposta do registro inclui a situação, exigida por RF-001, com o valor do momento da confirmação. Ela não muda em reenvios, mesmo que o lançamento já tenha sido estornado. A situação atual está na consulta, e o cabeçalho `Idempotency-Replayed` indica o reenvio.

## Alternativas

- **Comparar dados:** impediria duas vendas iguais.
- **Devolver a situação atual no reenvio:** a mesma operação teria respostas diferentes, o que DEC-023 não admite.
- **Omitir a situação:** a resposta seria estável, mas RF-001 exige que ela esteja sempre presente.
- **Armazenamento separado com prazo:** depois do prazo, o reenvio duplicaria.

## Consequências

- (+) Uma transação só. Concorrência resolvida pelo banco.
- (+) A comparação usa o pedido como enviado. Reenviar depois da meia-noite um pedido sem data não gera conflito.
- (−) Quem chama precisa gerar e guardar a chave.
