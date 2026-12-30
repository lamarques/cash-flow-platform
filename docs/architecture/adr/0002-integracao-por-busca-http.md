# ADR-0002: o Consolidado busca os movimentos por HTTP

Status: Aceito (DA-03). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

Há um só consumidor, a meta é de 5 segundos (RNF-008) e a recuperação deve ser automática (RF-004). O prazo e a execução local limitam o número de componentes.

## Decisão

O Consolidado busca páginas de movimentos a cada segundo, sem pausa enquanto houver atraso. A posição lida e os totais são gravados na mesma transação, com avanço condicionado à posição e à geração esperadas. Cada página é conferida quanto à continuidade e à completude: vazia com movimentos pendentes é defeito, e não ausência de novidade. Não há broker nesta entrega.

## Alternativas

- **Chamada do Lançamentos ao Consolidado:** cria a dependência que RNF-001 proíbe.
- **Consulta ao Lançamentos a cada relatório:** leva o pico para o serviço que deve ser protegido.
- **Broker com tabela de saída:** padrão conhecido e com entrega imediata. Mantém a tabela de saída e acrescenta publicador, broker, fila de erros e controle de repetição, sem atender a nenhum requisito a mais.

## Consequências

- (+) O Lançamentos não conhece o Consolidado. Falha, atraso e reconstrução usam o mesmo caminho.
- (+) Efeito único sem tabela de mensagens processadas.
- (−) Até um segundo a mais de atraso e uma leitura por segundo sem novidade.
- (−) Com o Lançamentos fora do ar, o que faltava buscar espera.
- **Rever quando houver** segundo consumidor, consumidor de outra equipe, meta abaixo de um segundo ou volume acima de um leitor.
