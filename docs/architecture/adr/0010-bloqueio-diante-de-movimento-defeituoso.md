# ADR-0010: bloquear diante de movimento defeituoso

Status: Aceito (RAR-02). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

A sequência é única para todos os comerciantes. Um movimento que não pode ser aplicado impede os seguintes. A integridade vale mais que a continuidade da atualização.

## Decisão

Aplicar os movimentos anteriores ao defeito e parar. Gravar posição, motivo e horário, alertar e tentar de novo a cada 30 segundos. O relatório continua com o último saldo correto e a data da sincronização. Não existe comando para pular. Se os totais forem suspeitos, reconstruir a partir do razão, com o relatório em 503 até terminar.

A reconstrução é exclusiva. Ela muda a geração da projeção, e nenhum consumidor grava com uma geração antiga. Se o motivo do bloqueio for histórico divergente, o comando recusa sem confirmação explícita: reconstruir não recupera dados que a origem perdeu.

## Alternativas

- **Pular e registrar em fila de erros:** os demais seguem, mas o saldo do comerciante afetado fica errado sem aviso.
- **Isolar só o comerciante afetado:** preserva a integridade e a continuidade. Exige pendências por comerciante e não resolve lacuna nem versão desconhecida. É a primeira evolução indicada.
- **Reconstruir em paralelo, sem 503:** exige duas versões dos totais. Evolução.

## Consequências

- (+) Nunca há saldo errado em silêncio, nem movimento descartado.
- (−) Um defeito envelhece o saldo de todos. Probabilidade baixa, porque o banco de origem recusa dados inválidos e o contrato é testado.
- (−) Durante a reconstrução, o relatório fica fora do ar.
