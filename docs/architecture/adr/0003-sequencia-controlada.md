# ADR-0003: sequência controlada na transação

Status: Aceito (DA-03). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

A busca por posição só é segura se a ordem dos números for a ordem de confirmação. A sequência comum do PostgreSQL não garante isso: o experimento E1 mostra um registro perdido. A prioridade é uma sequência transacional com seção crítica curta.

## Decisão

Um contador em linha própria é incrementado na mesma instrução que insere o lançamento. Essa instrução é a transação inteira.

Por que funciona:

1. A trava da linha do contador dura [até o fim da transação](https://postgresql.org/docs/18/explicit-locking.html). Quem obtém o número *n+1* esperou *n* terminar. Logo, quem vê *n+1* também vê *n*.
2. Se a transação desiste, o contador volta. Não há lacunas, e qualquer falta indica defeito.
3. O estorno lê um original confirmado antes de obter o número. O original vem sempre primeiro.

O número é gravado na inserção e nunca muda. A única atualização é a do contador, metadado técnico sem dado financeiro.

## Alternativas

- **Ler abaixo da transação mais antiga em andamento** (proposta anterior): sem fila na escrita, mas uma transação longa atrasa a leitura, e as lacunas não se distinguem de perda.
- **Trava consultiva com sequência comum:** mesma fila, porém com lacunas nas desistências.
- **Numerar depois, em outro processo:** altera a linha já confirmada.

## Consequências

- (+) Perda detectável, e não só evitada. Leitor simples.
- (−) As confirmações de registro passam uma por vez. No experimento E4: de 1.200 a 1.700 por segundo, contra até 9.600 com a sequência comum. A carga de referência é de 10.
- (−) Uma transação travada seguraria todos os registros. Resposta: tempos máximos no banco e trabalho prévio fora da trava.
- **Rever quando** o registro se aproximar de metade da vazão medida no ambiente real. Saída: uma sequência por grupo de comerciantes.
