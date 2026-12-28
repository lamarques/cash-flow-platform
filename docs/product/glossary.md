# Glossário

Status: Draft. Versão 0.3, 21/12/2026.

A coluna "Base" mostra se o termo vem do enunciado ou se é uma definição nossa. Definições com código `DEC` foram aprovadas. As demais definições nossas valem depois da homologação do PRD.

| Termo | Definição | Base |
| --- | --- | --- |
| Comerciante | Quem controla o próprio caixa com o produto. O produto atende vários | Enunciado, DEC-008 |
| Fluxo de caixa | Entradas e saídas de dinheiro do comerciante ao longo do tempo | Termo do enunciado, definição nossa |
| Lançamento | Registro de uma entrada ou saída, com tipo, valor e data efetiva | Termo do enunciado, definição nossa |
| Crédito | Lançamento que aumenta o saldo | Termo do enunciado, sentido por PRE-001 |
| Débito | Lançamento que diminui o saldo | Termo do enunciado, sentido por PRE-001 |
| Data efetiva | Dia em que a movimentação ocorreu e em que conta para o saldo. Na versão 0.1, "dia do lançamento" | DEC-011 |
| Momento do registro | Quando o produto confirmou o lançamento ou o estorno. Não define o dia do saldo | DEC-011 |
| Lançamento confirmado | Lançamento cujo registro o produto aceitou e informou ao comerciante | Definição nossa |
| Resultado do dia | Créditos menos débitos de um dia | DEC-007 |
| Saldo anterior | Saldo acumulado ao final do dia imediatamente anterior | DEC-007 |
| Saldo acumulado | Saldo anterior mais o resultado do dia, ao final do dia | DEC-007 |
| Saldo diário consolidado | Conjunto informado pelo relatório para um dia: saldo anterior, créditos, débitos, resultado do dia e saldo acumulado | Termo do enunciado, conteúdo por DEC-007 |
| Consolidado diário | Capacidade do produto que apura e informa o saldo diário consolidado, um dia por vez | Enunciado, DEC-014 |
| Controle de lançamentos | Capacidade do produto que registra, estorna, mantém e mostra os lançamentos | Termo do enunciado, conteúdo por DEC-010 e DEC-014 |
| Estorno | Lançamento que anula por inteiro outro lançamento, faz referência a ele e conta na data efetiva dele, sem apagá-lo | DEC-010, DEC-015 |
| Situação do lançamento | Ativo, estornado ou lançamento de estorno | DEC-014 |
| Lançamento ativo | Lançamento que não foi estornado e não é estorno. Só ele compõe totais e saldos | DEC-014, DEC-016 |
| Movimentação efetiva | Entrada ou saída representada por um lançamento ativo | DEC-016 |
| Histórico de lançamentos | Todos os lançamentos do comerciante, em qualquer situação | DEC-014 |
| Consulta de lançamentos | Lista os lançamentos de um período ou de um dia. Não calcula saldo e não é o relatório consolidado | DEC-014 |
| Pico | Período em que o consolidado recebe 50 requisições por segundo | Enunciado; duração não informada |
| Perda de requisição | Consulta ao consolidado que não foi atendida. É a ela que se aplica o limite de 5% | Termo do enunciado, sentido por DEC-012 |
| Erro de resposta | Consulta respondida com indicação de falha | Definição nossa, QST-020 |
| Timeout | Consulta sem resposta dentro do tempo de espera | Definição nossa, QST-020 |
| Perda de dados | Lançamento confirmado que deixou de existir, ou lançamento ativo que não compõe o saldo depois da atualização. Nunca é tolerada | Definição nossa, RNF-004 |
| Duplicidade | O mesmo lançamento registrado ou somado mais de uma vez. Dois lançamentos distintos com dados iguais não são duplicidade | Definição nossa, RNF-004 |
| Atraso de consolidação | Tempo entre a confirmação de um lançamento e sua presença no saldo | DEC-013 |
| Latência da consulta | Tempo entre o pedido do relatório e a resposta | Definição nossa |
| Cadastro de comerciantes | Domínio externo que cria e mantém os dados cadastrais dos comerciantes | DEC-009 |
| Identidade do comerciante | Referência estável que diz a quem pertence um lançamento ou saldo | DEC-009 |
| Autenticação | Verificação de que quem acessa é quem diz ser. Não cria nem descreve o comerciante | DEC-009, estratégia não definida |

## Termos a evitar

- "Saldo" sozinho. Use "resultado do dia", "saldo anterior" ou "saldo acumulado".
- "Saldo final", usado na versão 0.1. O termo adotado é "saldo acumulado".
- "Perda" sozinha. Use "perda de requisição" ou "perda de dados".
- "Atraso" para falar da rapidez da consulta. Use "latência da consulta".
- "Cancelado" ou "excluído" para um lançamento estornado. Ele continua no histórico.
- "Relatório por período". O relatório consolidado é diário; o que aceita período é a consulta de lançamentos.
- "Transação" e "movimento" como sinônimos de lançamento.
- "Débito" e "crédito" no sentido contábil. Na contabilidade, um débito na conta caixa aumenta o saldo, o oposto do sentido adotado aqui.

## Modelo conceitual

O modelo descreve o negócio. Não representa tabelas, classes nem serviços.

- Um **comerciante** existe no **cadastro de comerciantes**, fora da Cash Flow Platform. Aqui ele é só uma referência (DEC-009).
- Um comerciante registra zero ou mais **lançamentos**.
- Cada **lançamento** pertence a um comerciante, e tem um tipo, um valor, uma **data efetiva**, um **momento do registro** e uma **situação**.
- O **saldo diário consolidado** pertence a um comerciante e a um dia. Ele resulta dos lançamentos ativos daquele comerciante até aquele dia, e nunca é informado manualmente.
- Um **estorno** refere-se a exatamente um lançamento do mesmo comerciante e assume a data efetiva dele (DEC-010). Um lançamento original tem no máximo um estorno, e um estorno não tem estorno (DEC-015).
