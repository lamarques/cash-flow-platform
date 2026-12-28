# Premissas, decisões e questões em aberto

Status: Homologado, versão 1.0, em 28/12/2026. Revisão técnica independente concluída e aprovação formal de Rogério Lamarques.

Este documento separa o que foi decidido, o que ainda depende de conferência e o que não foi validado. Recomendação não é decisão, e hipótese não é fato.

## Premissas

Aprovadas por Rogério em 28/12/2026: PRE-001, PRE-002 e PRE-004 em DEC-018, PRE-003 em DEC-020, PRE-005 em DEC-029 e PRE-006 em DEC-019. A aprovação torna a premissa válida para o projeto, sem comprová-la com usuários.

| ID | Premissa | Por que adotamos | Se estiver errada |
| --- | --- | --- | --- |
| PRE-001 | Crédito é entrada e débito é saída | É o sentido do extrato bancário. O enunciado não define, e a contabilidade usa o sentido inverso para a conta caixa | O sinal de todos os saldos se inverte |
| PRE-002 | O valor é sempre positivo, e o tipo define o sentido | Evita duas formas de registrar a mesma saída | Muda a validação do registro |
| PRE-003 | Existe só uma moeda, o real | O enunciado está em português e não cita moeda | O saldo precisaria ser separado por moeda |
| PRE-004 | A mesma pessoa registra e consulta | O enunciado atribui as duas necessidades ao comerciante | Seriam necessários perfis de acesso, que ficam fora desta entrega |
| PRE-005 | Quem avalia executa a solução na própria máquina, sem contratar serviços | O README precisa explicar "como rodar localmente" (ENU-RT) | Mudam as instruções de execução |
| PRE-006 | O saldo de cada comerciante começa em zero, e dinheiro já existente entra como um crédito | Evita uma funcionalidade de saldo inicial que o enunciado não pede | Seria preciso informar um saldo de abertura. Com a premissa, o crédito inicial aparece no total de créditos do primeiro dia |

## Hipóteses

Decidir com base em uma hipótese não a comprova. Continua sem haver validação com comerciantes reais.

| ID | Hipótese | Como validar | Afeta |
| --- | --- | --- | --- |
| HIP-001 | O comerciante quer saber quanto dinheiro tem ao fim do dia, não só o resultado do dia | Adotada em DEC-007, sem validação com usuários | QST-001 |
| HIP-002 | Parar o registro custa mais ao comerciante do que parar o relatório | O texto de ENU-NF aponta nessa direção, sem explicar o motivo | OBJ-003 |
| HIP-003 | Um pequeno atraso no saldo é aceitável, desde que visível | Atraso de até 5 segundos adotado em DEC-013. A indicação da última atualização foi adotada em DEC-028 | QST-006, QST-019 |
| HIP-004 | O comerciante precisa ver os lançamentos para conferir o saldo e localizar o que estornar | Adotada em DEC-014, sem validação com usuários | QST-009 |
| HIP-005 | Erros de registro acontecem e precisam de correção | Adotada em DEC-010, sem validação com usuários | QST-003 |
| HIP-006 | Parte dos lançamentos é registrada depois do dia em que ocorreu | Adotada em DEC-011, sem validação com usuários | QST-004 |

## Registro de decisões

Decisões de produto tomadas por Rogério Lamarques. São escolhas do projeto, não exigências da Verity. DEC-001 a DEC-006 tratam só da condução interna do trabalho e não afetam o produto.

| ID | Decisão | Questão | Fonte |
| --- | --- | --- | --- |
| DEC-007 | O consolidado apresenta saldo anterior, total de créditos, total de débitos, resultado do dia e saldo acumulado ao final do dia | QST-001 | F01.1 |
| DEC-008 | O produto atende vários comerciantes, com isolamento dos dados financeiros | QST-002 | F01.1 |
| DEC-009 | Cadastro e gestão de comerciantes pertencem a um domínio externo. A plataforma não cria, altera nem gerencia comerciantes. Protocolo, tecnologia e autenticação não foram definidos | QST-002 | F01.1 |
| DEC-010 | A correção é um estorno na data efetiva do lançamento original, que é preservado e referenciado | QST-003 | F01.1 |
| DEC-011 | São aceitos lançamentos na data atual e em datas anteriores, nunca futuras. Data efetiva e momento do registro são distintos. O fechamento definitivo de caixa fica fora do escopo | QST-004 | F01.1 |
| DEC-012 | O limite de 5% de perda se aplica só às consultas ao consolidado diário. É interpretação do projeto | QST-005 | F01.1 |
| DEC-013 | Meta inicial de até 5 segundos entre a confirmação do lançamento e sua presença no saldo, em condições normais. Será validada por medição e pode ser revista com evidências e aprovação | QST-006 | F01.1 |
| DEC-014 | A consulta de lançamentos aceita um período ou um único dia. Mostra identificador, tipo, valor, data efetiva, data e hora do registro, descrição, situação e a referência entre original e estorno. O histórico fica disponível em qualquer situação, com isolamento por comerciante. O relatório consolidado permanece diário | QST-009, QST-008 | F01.2 |
| DEC-015 | O estorno é integral e único por lançamento original. Não há estorno parcial nem estorno de estorno. O original não é alterado nem excluído. Um estorno indevido é corrigido com um novo lançamento | QST-016 | F01.2 |
| DEC-016 | Os totais representam movimentações efetivas. Lançamento estornado e seu estorno não entram nos totais de créditos e débitos, e ambos ficam no histórico. Vale para créditos e débitos | QST-017 | F01.2 |
| DEC-017 | A documentação de produto é pública e autossuficiente. O diário do projeto é artefato interno de trabalho | QST-012 | F01.3 |
| DEC-018 | Crédito representa entrada, e débito representa saída. O valor é sempre positivo. Não haverá gestão de perfis diferenciados nesta entrega | Item 1 | F01.4 |
| DEC-019 | O saldo parte de zero. Valores existentes antes do uso podem ser registrados como crédito inicial. É uma simplificação reconhecida do MVP | Item 2 | F01.4 |
| DEC-020 | Exclusivamente BRL, com duas casas decimais. Valor com precisão superior é recusado, para evitar arredondamento silencioso | Item 3 | F01.4 |
| DEC-021 | America/Sao_Paulo é a referência para determinar a data de negócio | QST-018, item 4 | F01.4 |
| DEC-022 | Tipo e valor são obrigatórios. Sem data efetiva, vale a atual. A descrição é opcional. O estorno mostra o mesmo valor e o tipo oposto, que é informação do histórico e não participação nos totais | QST-014, item 5 | F01.4 |
| DEC-023 | O reenvio da mesma operação, com os mesmos dados, devolve o resultado original. A mesma identificação de operação com dados diferentes produz conflito. Operações distintas com dados iguais são admitidas, se válidas. A integridade financeira é requisito formal (RNF-004) | QST-013, item 6 | F01.4 |
| DEC-024 | A meta inicial de até 5 segundos em condições normais é mantida, sem percentil neste momento. As condições de medição serão definidas na arquitetura | Item 7 | F01.4 |
| DEC-025 | A perda é medida por 5 minutos, com 50 consultas válidas por segundo. Timeout, recusa indevida de consulta válida e erro do serviço são perdas. Resposta financeiramente incorreta é falha de integridade, com tolerância zero | QST-020, item 8 | F01.4 |
| DEC-026 | As justificativas são aprovadas como análises de apoio, distintas das decisões formais | Item 10 | F01.4 |
| DEC-027 | As exclusões de escopo são aprovadas, inclusive a ausência de interface visual nesta entrega | QST-007, item 11 | F01.4 |
| DEC-028 | O relatório indica o momento da última atualização. Essa indicação não garante que todos os lançamentos já foram processados. O mecanismo será definido na arquitetura | QST-019, item 12 | F01.4 |
| DEC-029 | A solução é executada por inteiro no ambiente do avaliador, sem contratar serviços externos | Item 13 | F01.4 |
| DEC-030 | Aprovação dos objetivos de negócio, requisitos e regras derivados e medida de independência do serviço de controle de lançamentos, conforme item 9. Homologação da baseline de produto 1.0 após revisão independente | Item 9 e homologação | F01.5 |

A tabela seguinte é análise de apoio, elaborada com inteligência artificial. Rogério a aprovou como tal, e não como parte das decisões (DEC-026). Os motivos que ele próprio expressou são dois:

- DEC-016: o relatório "deverá representar as movimentações financeiras efetivas".
- DEC-020: recusar precisão superior evita "arredondamentos silenciosos".

A análise de DEC-018 a DEC-029 está em [itens submetidos à homologação](#itens-submetidos-à-homologação) e em [questões decididas](#questões-decididas).

| ID | Justificativa proposta | Alternativas consideradas | Consequências |
| --- | --- | --- | --- |
| DEC-007 | Atende às duas leituras de "saldo diário consolidado" | Só o resultado do dia; só o saldo acumulado | Cada dia depende dos anteriores. O efeito do estorno nos totais foi definido depois, em DEC-016 |
| DEC-008 | "Um comerciante" pode ser só o personagem do problema, e separar os dados depois custaria mais | Um único comerciante | Todo lançamento tem dono. Isolamento vira requisito (RNF-009) |
| DEC-009 | Mantém a plataforma restrita ao fluxo de caixa | Cadastro dentro da plataforma | Surge uma dependência externa (DEP-001) e a dúvida sobre sua queda (QST-015) |
| DEC-010 | O dia do engano fica certo, sem perder o histórico | Sem correção formal; alterar ou excluir; estorno na data da correção | Relatórios de dias passados e os saldos acumulados seguintes podem mudar. Os limites do estorno foram definidos depois, em DEC-015 |
| DEC-011 | O produto controla o que aconteceu, inclusive o que foi registrado depois | Só a data do registro; aceitar datas futuras | Um lançamento retroativo muda o saldo acumulado de todos os dias seguintes. Sem fechamento, nenhum dia é definitivo |
| DEC-012 | Perder lançamentos contrariaria a finalidade do relatório | Aplicar aos lançamentos recebidos pelo consolidado; aplicar a qualquer requisição | Registros confirmados têm perda zero (RNF-004). O que conta como perda foi definido depois, em DEC-025 |
| DEC-013 | Admite um atraso curto, compatível com a independência entre registro e consolidado | Sem atraso; até 1 minuto; uma vez ao dia | Exige medição. Não limita a latência da consulta nem o tempo de recuperação após falha |
| DEC-014 | O estorno exige localizar o original, e o comerciante precisa conferir o que registrou | Não oferecer a consulta; consultar só um dia | Novo requisito RF-006. A consulta pode trazer muitos registros, e a paginação é recomendada. A consulta não substitui o relatório diário |
| DEC-015 | Regra simples, que impede anular duas vezes o mesmo lançamento | Estornos parciais; sem limites | Corrigir um valor exige estornar tudo e registrar de novo |
| DEC-016 | Os totais mostram ao comerciante só o que ocorreu | Somar o estorno no lado oposto | A soma do histórico completo difere dos totais |

## Itens submetidos à homologação

Rogério decidiu os itens em 28/12/2026. Aprovou 1 a 8 e 10 a 13, vários com complementações. O item 9 recebeu parecer favorável na revisão independente de 28/12/2026 e foi aprovado formalmente por Rogério em DEC-030, concluindo a homologação da baseline de produto 1.0.

A tabela mostra a recomendação como foi submetida. **O que vale é o texto da decisão**, no [registro de decisões](#registro-de-decisões).

| Item | Recomendação submetida | Trata de | Resultado |
| --- | --- | --- | --- |
| 1 | Crédito é entrada e débito é saída. O valor é sempre positivo. A mesma pessoa registra e consulta | PRE-001, PRE-002, PRE-004, RN-002, RN-005 | Aprovado: DEC-018 |
| 2 | O saldo começa em zero. Dinheiro já existente entra como um crédito | PRE-006, RN-014 | Aprovado: DEC-019 |
| 3 | Só reais (BRL), com duas casas decimais | PRE-003, RN-010 | Aprovado: DEC-020 |
| 4 | O dia segue o fuso America/Sao_Paulo para todos os comerciantes | QST-018 | Aprovado: DEC-021 |
| 5 | Tipo e valor são obrigatórios. A data efetiva, se omitida, é a atual. A descrição é opcional. O estorno mostra o mesmo valor e o tipo oposto | QST-014 | Aprovado: DEC-022 |
| 6 | RNF-004 vira requisito derivado formal. O reenvio da mesma solicitação não cria outro registro e devolve o resultado original | RNF-004, RN-004, RN-013, QST-013 | Aprovado: DEC-023 |
| 7 | A meta de 5 segundos fica como foi decidida, sem percentil | RNF-008 | Aprovado: DEC-024 |
| 8 | Conta como perda a consulta válida que termina em timeout, recusa por excesso de carga ou erro do serviço. Saldo incorreto é falha de integridade | QST-020 | Aprovado: DEC-025 |
| 9 | Os objetivos, os requisitos derivados e as regras derivadas valem como escritos | OBJ-001 a OBJ-004, RF-003, RF-004, RN-020, RN-021, RN-023 e medida de RNF-001 | Aprovado: DEC-030 |
| 10 | As justificativas das decisões continuam identificadas como análise de apoio, salvo as que Rogério confirmar | DEC-007 a DEC-016 | Aprovado: DEC-026 |
| 11 | As exclusões de escopo e as evoluções futuras do PRD valem como escritas, inclusive a ausência de interface visual | QST-007 | Aprovado: DEC-027 |
| 12 | O relatório informa até quando está atualizado | QST-019, RN-012 | Aprovado: DEC-028 |
| 13 | Quem avalia executa a solução na própria máquina, sem contratar serviços | PRE-005 | Aprovado: DEC-029 |

### Item 9: elementos avaliados na revisão independente

| Elemento | O que conferir |
| --- | --- |
| OBJ-001 a OBJ-004 | Os objetivos, que o enunciado não lista |
| RF-003 | O cálculo do saldo a partir dos lançamentos ativos |
| RF-004 | A recuperação dos saldos depois de uma falha |
| RNF-001, só a medida | A leitura de que "controle de lançamentos" inclui estorno e consulta |
| RN-020 | O efeito de retroativos e estornos nos dias seguintes |
| RN-021, só a evolução | A passagem de ativo para estornado |
| RN-023 | O período da consulta, com os dois extremos incluídos |

Os critérios de aceite que verificam esses elementos fizeram parte da mesma conferência. O parecer foi favorável a todos eles, e a aprovação formal está registrada em DEC-030. A revisão também confirmou que recusas de consultas válidas por excesso de carga contam como perdas e que o conflito de identificação se aplica tanto a lançamentos quanto a estornos.

### Análise de apoio dos itens

As análises dos itens 4, 5, 6, 8 e 12 estão em [questões decididas](#questões-decididas): QST-018, QST-014, QST-013, QST-020 e QST-019. As dos demais:


| Item | Justificativa | Alternativas relevantes | Consequências | Documentos impactados |
| --- | --- | --- | --- | --- |
| 1 | É o sentido do extrato bancário, e o enunciado atribui as duas necessidades ao comerciante | Sentido contábil, inverso para a conta caixa; valor com sinal; perfis separados | Fixa o sinal de todos os cálculos. Não há perfis de acesso | Regras, glossário, PRD (CA-003, CA-012) |
| 2 | Evita uma funcionalidade de saldo de abertura que o enunciado não pede | Informar um saldo de abertura por comerciante | O dinheiro inicial aparece como crédito no total do primeiro dia | Regras, PRD (CA-029) |
| 3 | O enunciado está em português e não cita moeda | Várias moedas, com saldo separado por moeda | Todos os valores e exemplos usam reais e centavos | Regras, PRD (exclusões, CA-033) |
| 7 | DEC-013 não prevê percentil, e criar um mudaria a decisão | Exigir a meta em parte dos casos; exigir em todos, sem revisão | As medições registram todos os tempos, inclusive o maior. Só evidência e nova aprovação mudam a meta | PRD (RNF-008, CA-018) |
| 9 | São consequências das decisões e do enunciado, conferidas pelos exemplos numéricos | Rever a regra apontada | Aprovação formal registrada em DEC-030 após parecer favorável | Visão, regras, PRD |
| 10 | Até a submissão, Rogério tinha expressado só o motivo de DEC-016 | Confirmar, reescrever ou retirar cada justificativa | O texto não atribui a ele motivos que não apresentou | Este documento |
| 11 | Nada na lista é pedido no enunciado, e o prazo é curto | Trazer algum item para o escopo | Escopo fechado. As evoluções alimentam ENT-015 | PRD |
| 13 | O README precisa explicar "como rodar localmente" (ENU-RT) | Oferecer um ambiente já publicado | As instruções não podem exigir conta paga | Requisitos de entrega |

## Questões em aberto

Restam três questões. Todas são pendências da arquitetura e não impedem a homologação do produto.

| ID | Questão | Recomendação resumida |
| --- | --- | --- |
| QST-010 | Quanto de segurança será implementado? | Identificação e isolamento; o restante documentado |
| QST-011 | Quais metas usar onde não há número? | Definir como metas do projeto |
| QST-015 | O que fazer sem resposta do cadastro? | O registro não depende dele a cada lançamento |

### QST-010: quanto de segurança será implementado?

ENU-OD pede autenticação, autorização, criptografia e proteção contra ataques, mas aceita que parte apareça só nas decisões.

- **A. Tudo só documentado.** Poupa prazo e enfraquece um aspecto avaliado.
- **B. Identificação do usuário e isolamento de dados implementados; o restante documentado.**
- **C. Tudo implementado.** Difícil no prazo.

**Classificação:** pendência da arquitetura.

**Reavaliação:** o isolamento já está decidido (DEC-008) e não pode ficar só no papel, o que afasta a opção A. Como identificar quem acessa continua em aberto e pertence à arquitetura.

**Recomendação: B.**

### QST-011: quais metas usar onde não há número?

Faltam medidas para tempo de resposta, disponibilidade, crescimento de carga e tempo de recuperação. ENU-OD pede "métricas e metas claras".

- **A. Deixar sem número.** Não atende ao pedido.
- **B. Definir metas do projeto,** rotuladas como escolha nossa.

**Classificação:** pendência da arquitetura.

**Reavaliação:** DEC-013 fixou a primeira meta, mas não disse em que proporção dos lançamentos ela vale nem o que são "condições normais". A meta vale como escrita, sem percentil (DEC-024), e as medições mostrarão se ela precisa de revisão.

**Recomendação: B, no início da fase de arquitetura.**

### QST-015: o que fazer sem resposta do cadastro?

DEC-009 cria uma dependência que o enunciado não tem. RNF-001 só trata da queda do consolidado, mas uma consulta ao cadastro a cada lançamento criaria outra forma de parar o registro.

- **A. Confirmar o comerciante no cadastro a cada lançamento.** Informação sempre atual. O registro para quando o cadastro parar.
- **B. Aceitar a referência do comerciante já reconhecida, sem consultar o cadastro a cada lançamento.** O registro continua. Uma mudança no cadastro pode demorar a ter efeito.
- **C. Aceitar qualquer referência.** Mais simples. Permite dados sem dono conhecido.

**Classificação:** pendência da arquitetura.

**Recomendação: B,** por coerência com a prioridade dada ao registro (OBJ-003). A regra para comerciante inativo ficaria fora desta entrega. Na demonstração, bastam comerciantes de exemplo já reconhecidos.

## Questões decididas

O texto original das opções foi mantido como histórico. O que vale é a linha "Decidida" e o [registro de decisões](#registro-de-decisões).

### QST-001: o saldo diário é só do dia ou acumulado?

**Decidida em DEC-007.** Opção C, com saldo anterior, créditos, débitos, resultado do dia e saldo acumulado.

Texto: "saldo diário consolidado" (ENU-DS).

| Interpretação | Impacto |
| --- | --- |
| A. Resultado do dia: créditos menos débitos | Cálculo simples. Não responde quanto dinheiro há em caixa |
| B. Saldo acumulado até o fim do dia | Responde quanto há em caixa. Cada dia depende dos anteriores |
| C. Relatório com saldo anterior, créditos, débitos, resultado e saldo final | Atende às duas leituras. Tem a mesma dependência de B |

**Recomendação apresentada: C.** O texto aceita as duas leituras, e mostrar as parcelas evita que um avaliador veja o número "errado". O saldo começa em zero. Quem já tem dinheiro em caixa registra um crédito inicial, sem funcionalidade nova.

### QST-002: um ou vários comerciantes?

**Decidida em DEC-008 e DEC-009.** Vários comerciantes com dados isolados. O cadastro pertence a um domínio externo e fica fora da plataforma.

Texto: "Um comerciante precisa controlar o seu fluxo de caixa" (ENU-DS).

| Interpretação | Impacto |
| --- | --- |
| A. Um único comerciante | Mais simples. Não há separação de dados a tratar |
| B. Vários, cada um com seus dados | Exige identificar o dono de cada lançamento e impedir acesso cruzado |
| C. Vários, com cadastro e gestão | Amplia o escopo sem pedido no enunciado |

**Recomendação apresentada: B.** "Um comerciante" pode ser só o personagem do problema. O pico de 50 requisições por segundo também parece alto para uma única pessoa, embora isso seja indício e não prova. Identificar o dono desde o início custa pouco, e acrescentar depois custa mais. A leitura literal é A, e escolhê-la também é defensável.

### QST-003: como corrigir um lançamento?

**Decidida em DEC-010.** Opção C, com o estorno na data efetiva do original, que é preservado e referenciado.

O enunciado não trata de erro, alteração ou exclusão.

| Interpretação | Impacto |
| --- | --- |
| A. Sem correção formal | Menor escopo. O comerciante compensa com um lançamento oposto, sem ligação com o erro |
| B. Alterar ou excluir | Familiar para o usuário. Apaga o histórico |
| C. Estorno ligado ao original | Preserva o histórico. O extrato mostra mais registros |

**Recomendação apresentada: C, com o estorno no mesmo dia do original.** Assim o dia errado fica certo, em coerência com a aceitação de lançamentos em dias passados (QST-004). A alternativa é datar o estorno no dia da correção: ela preserva o saldo já consultado, mas mantém o dia original errado. Se o prazo apertar, A é aceitável, com a limitação declarada.

### QST-004: que dia vale para o lançamento?

**Decidida em DEC-011.** Opção B. Data efetiva e momento do registro são distintos. A data padrão e o fuso foram decididos depois, em DEC-022 e DEC-021.

| Interpretação | Impacto |
| --- | --- |
| A. O dia do registro | Mais simples. Um lançamento esquecido entra no dia errado |
| B. O dia informado, com passado permitido | O saldo de dias anteriores pode mudar |
| C. O dia informado, com passado e futuro permitidos | Mistura caixa realizado com previsão |

**Recomendação apresentada: B, usando o dia corrente quando nada for informado.** O produto controla o que aconteceu, e não previsões. O dia vai de 0h a 24h no horário de Brasília. Não haverá limite para datas passadas, pois não existe fechamento de caixa no escopo.

### QST-005: o que são "requisições" e "perda"?

**Decidida em DEC-012.** Opção A, como interpretação do projeto, não da Verity. A duração da medição e a forma de contar a perda foram decididas depois, em DEC-025.

Texto: "o serviço de consolidado diário recebe 50 requisições por segundo, com no máximo 5% de perda de requisições" (ENU-NF).

| Interpretação | Impacto |
| --- | --- |
| A. Consultas ao saldo; perda é consulta não atendida | O comerciante repete a consulta. Nenhum dado se perde |
| B. Lançamentos que chegam ao consolidado; perda é lançamento não considerado | Até 5% dos lançamentos poderiam faltar no saldo, que deixaria de ser confiável |
| C. Qualquer requisição ao consolidado | Junta situações com gravidade muito diferente |

**Recomendação apresentada: A, com perda zero para lançamentos confirmados (RNF-004).** B contraria a finalidade do relatório. O volume de 50 por segundo pode, ainda assim, servir de referência para as duas cargas.

Também falta a duração do pico. Sugerimos medir por 5 minutos: são 15.000 consultas, com até 750 perdas.

A versão 0.1 contava saldo incorreto como perda. O trecho foi retirado na versão 0.3, porque contradizia RNF-004 e QST-020 (INC-012).

### QST-006: quanto o saldo pode atrasar?

**Decidida em DEC-013.** Opção B, com meta inicial de 5 segundos, mais exigente que a recomendação. A indicação da última atualização foi decidida depois, em DEC-028.

Se o consolidado pode cair sem afetar o registro, em algum momento o saldo ficará atrasado. O enunciado não diz quanto é aceitável.

| Interpretação | Impacto |
| --- | --- |
| A. Sem atraso: o saldo sempre inclui o último lançamento | Durante uma falha do consolidado, só pode ser cumprido negando a consulta. Aproxima as duas capacidades que RNF-001 quer separar |
| B. Atraso curto e visível | Exige uma meta e a informação de atualização no relatório |
| C. Atualização uma vez ao dia | O saldo do dia corrente não serve para acompanhar o caixa |

**Recomendação apresentada: B, com até 1 minuto em operação normal.** O número é uma sugestão nossa, sem base no enunciado. Durante falhas, o atraso dura até a recuperação.

### QST-007: haverá interface visual?

**Decidida em DEC-027.** Opção A. Não haverá interface visual nesta entrega.

O enunciado pede "serviços" e não cita telas.

- **A. Sem interface.** Concentra o esforço no que é avaliado. A demonstração fica menos visual.
- **B. Uma tela simples.** Facilita a demonstração e consome prazo.

**Recomendação apresentada: A.** O README deve permitir testar as duas jornadas principais sem tela. A interface entra como evolução.

### QST-008: o relatório cobre um dia ou um período?

**Decidida em DEC-014.** Opção A. A decisão manteve o relatório consolidado diário. O período vale só para a consulta de lançamentos.

- **A. Um dia por consulta.** Cumpre o texto "saldo diário".
- **B. Um período, dia a dia.** É mais útil para análise e amplia o escopo.

**Reavaliação:** DEC-007 definiu o conteúdo do relatório para um dia, o que reforça a opção A.

**Recomendação apresentada: A.** Dia sem lançamentos retorna resultado zero, e não erro. B entra como evolução.

### QST-009: o comerciante consulta os lançamentos?

**Decidida em DEC-014.** Opção B, ampliada: a consulta aceita um período ou um único dia, e mostra a situação e a ligação entre original e estorno. Virou RF-006.

- **A. Não.** Atende à leitura mínima. O comerciante não consegue conferir o saldo.
- **B. Sim, por dia.** Permite conferir e localizar o lançamento a estornar.

**Reavaliação: passou a bloquear o PRD.** O estorno (DEC-010) exige apontar o lançamento original. Sem consulta, o comerciante só pode estornar o que acabou de registrar.

**Recomendação apresentada: B.** A consulta mostra data efetiva, momento do registro e a ligação entre estorno e original. Se aprovada, vira RF-006.

### QST-012: o que será publicado?

**Decidida em DEC-017.** A documentação de produto é pública, e o diário do projeto é artefato interno.

"Todas as documentações de projeto devem estar no repositório" (ENU-RT), e o repositório é público.

| Interpretação | Impacto |
| --- | --- |
| A. Tudo, com o diário e os estudos preliminares | Mostra o processo completo, inclusive ideias descartadas |
| B. Documentação de produto e arquitetura final | Mantém fora só os arquivos de trabalho |

O diário registra atividades. Requisitos, regras, decisões e pendências estão nos documentos públicos, que não dependem dele. A documentação de arquitetura será publicada na fase correspondente (ENT-009).

### QST-013: como tratar envio repetido?

**Decidida em DEC-023.** O reenvio da mesma operação, com os mesmos dados, devolve o resultado original. A mesma identificação com dados diferentes produz conflito. Operações distintas com dados iguais são admitidas, se válidas.

Uma falha de comunicação pode levar à repetição de uma solicitação. Vale para lançamento e para estorno. Duas situações parecidas pedem respostas diferentes:

| Situação | Resposta |
| --- | --- |
| A mesma solicitação de lançamento é reenviada | Nenhum novo lançamento. Devolve o resultado original |
| Uma nova solicitação de lançamento tem dados iguais aos de outro | Aceita. Podem ser duas vendas de 10,00 no mesmo dia |
| A identificação de uma operação já usada volta com dados diferentes | Conflito, com o motivo. Nada é registrado nem alterado |
| A mesma solicitação de estorno é reenviada | Nenhum novo estorno. Devolve o resultado original |
| Uma nova solicitação de estorno chega para um lançamento já estornado | Recusa com o motivo, por DEC-015 |

- **Recomendação apresentada:** reconhecer o reenvio e devolver o resultado da operação original (item 6).
- **Justificativa:** sem isso, uma falha de comunicação criaria duplicidade, que RNF-004 proíbe. No estorno, recusar o reenvio faria o comerciante pensar que a operação falhou, quando ela foi confirmada.
- **Alternativas:** aceitar os dois envios, o que deixa o saldo errado até alguém corrigir; ou recusar dados iguais, o que impede casos legítimos.
- **Consequências:** quem envia precisa poder identificar que se trata da mesma solicitação. Como identificar e por quanto tempo reconhecer são pendências da arquitetura. O tratamento de dados diferentes foi acrescentado por Rogério. A recusa do segundo estorno não depende desta questão, porque já foi decidida.
- **Documentos impactados:** regras (RN-013), PRD (CA-014, CA-030, CA-032), jornadas 1 e 4, glossário.

### QST-014: que dados tem um lançamento?

**Decidida em DEC-022.** A tabela foi aprovada. O tipo oposto do estorno é informação do histórico e não representa participação nos totais.

O enunciado cita só o tipo. Valor e data são necessários para calcular um saldo diário.

| Dado | Origem | Regra |
| --- | --- | --- |
| Tipo | Comerciante | Obrigatório |
| Valor | Comerciante | Obrigatório |
| Data efetiva | Comerciante | Opcional ao informar. Sem ela, vale a data atual. O lançamento sempre tem uma |
| Descrição | Comerciante | Opcional |
| Identificador, momento do registro, situação | Produto | Sempre presentes. Não são informados |
| Referência ao original | Produto | Só no estorno |

- **Recomendação apresentada:** adotar a tabela. O estorno mostra o mesmo valor e o tipo oposto ao do original (item 5).
- **Justificativa:** é o mínimo para o saldo e para a consulta de DEC-014. A descrição ajuda a reconhecer o lançamento. O tipo oposto é o que se vê em um extrato.
- **Alternativas:** exigir sempre a data; não ter descrição, embora DEC-014 a preveja quando existir; acrescentar categoria ou forma de pagamento, sem pedido no enunciado; repetir no estorno o tipo do original.
- **Consequências:** esquecer a data de uma movimentação passada a coloca no dia atual, e a correção é um estorno. O tipo do estorno não afeta os totais (DEC-016).
- **Documentos impactados:** PRD (RF-001, RF-006, CA-026, CA-034), glossário, jornada 1.

### QST-016: quais são os limites do estorno?

**Decidida em DEC-015.** Opção A.

DEC-010 define data, preservação e referência. Não define quanto, quantas vezes nem sobre o quê.

- **A. Estorno total, uma única vez, e estorno não pode ser estornado.** Regra simples. Corrigir um estorno indevido exige um novo lançamento.
- **B. Estornos parciais até o valor do original.** Cobre devoluções parciais. Exige controlar o valor restante.
- **C. Sem limites.** O mesmo lançamento poderia ser anulado duas vezes, e o saldo ficaria errado.

**Recomendação apresentada: A.** Corrigir valor é estornar tudo e registrar de novo. Sem o limite de uma vez, RF-005 não garante um saldo correto, e por isso a questão bloqueia o PRD.

### QST-017: o estorno aparece nos totais do dia?

**Decidida em DEC-016.** Opção B, para créditos e débitos.

DEC-007 pede o total de créditos e o de débitos, e DEC-010 leva o estorno para o mesmo dia. O resultado do dia é igual nas duas opções, mas os totais mudam. Exemplo: um crédito de 1.000,00 digitado por engano é estornado, e o correto, de 100,00, é registrado.

| Interpretação | Créditos | Débitos | Resultado |
| --- | --- | --- | --- |
| A. O estorno soma no lado oposto | 1.100,00 | 1.000,00 | 100,00 |
| B. Original e estorno saem dos totais | 100,00 | 0,00 | 100,00 |

**Recomendação apresentada: B.** Os totais passam a mostrar só movimentos que ocorreram. A custa mais ao leitor, que veria 1.000,00 de saídas inexistentes, embora seja mais simples de calcular. Em B, o histórico continua visível na consulta dos lançamentos (QST-009).

### QST-018: que horário define o dia?

**Decidida em DEC-021.** America/Sao_Paulo é a referência para a data de negócio.

A recusa de data futura (DEC-011) depende de quando o dia vira. Com vários comerciantes (DEC-008), pode haver mais de um fuso.

- **Recomendação apresentada:** America/Sao_Paulo para todos (item 4).
- **Justificativa:** o enunciado está em português e não cita fuso. O cadastro externo, de onde viria o fuso de cada comerciante, ainda não tem integração definida.
- **Alternativas:** o fuso de cada comerciante, mais preciso e dependente do cadastro externo; ou UTC, que faria o dia virar às 21h em São Paulo.
- **Consequências:** perto da meia-noite, o dia fica trocado para quem está em outro fuso. A limitação deve ser declarada.
- **Documentos impactados:** regras (RN-009), PRD (CA-011, evoluções futuras).

### QST-019: o relatório avisa até quando está atualizado?

**Decidida em DEC-028.** O relatório indica o momento da última atualização. A indicação não garante que todos os lançamentos já foram processados.

DEC-013 fixou a meta de atraso, mas não disse se o relatório mostra a atualização.

- **Recomendação apresentada:** sim (item 12).
- **Justificativa:** durante uma falha, o atraso pode passar muito de 5 segundos, e as metas de recuperação ainda não existem.
- **Alternativas:** não avisar. O relatório fica mais simples, e o comerciante não sabe que o saldo está incompleto.
- **Consequências:** o relatório ganha um dado. Ele não deve ser apresentado como prova de que o saldo está completo. O mecanismo fica para a arquitetura.
- **Documentos impactados:** regras (RN-012), PRD (CA-013), jornada 2.

### QST-020: o que conta como perda de requisição?

**Decidida em DEC-025.** Timeout, recusa indevida de consulta válida e erro do serviço são perdas, medidas por 5 minutos com 50 consultas válidas por segundo. Resposta financeiramente incorreta é falha de integridade.

DEC-012 aplica os 5% às consultas ao consolidado. Para medir CA-007, era preciso decidir quais resultados entram na conta.

| Resultado da consulta | Conta como perda? |
| --- | --- |
| Timeout | Sim |
| Recusa indevida de consulta válida, inclusive por excesso de carga | Sim |
| Erro do serviço | Sim |
| Pedido inválido ou sem permissão | Não |
| Saldo ainda não atualizado, dentro do atraso de consolidação | Não |
| Saldo incorreto | Não. É falha de integridade, com tolerância zero |

- **Recomendação apresentada:** adotar a tabela, contar cada tipo em separado e medir por 5 minutos a 50 consultas por segundo (item 8). São 15.000 consultas, com até 750 perdas.
- **Justificativa:** reflete o que o comerciante percebe. O enunciado não informa a duração do pico, e os 5 minutos são sugestão nossa.
- **Alternativas:** contar só consultas sem resposta, o que aprovaria um serviço que só devolve erro; ou contar também pedidos inválidos, o que puniria o serviço por falha de quem consulta.
- **Consequências:** é preciso definir na arquitetura o tempo de espera que caracteriza timeout. Um único saldo incorreto reprova RNF-004, mesmo com perda de 0%.
- **Documentos impactados:** PRD (RNF-003, CA-007), glossário.

## Inconsistências encontradas

### No enunciado e no e-mail

| ID | Inconsistência | Tratamento |
| --- | --- | --- |
| INC-001 | A lista "obrigatórios" inclui "Boas práticas são bem vindas", que soa opcional | Tratada como desejável, em ENT-014 |
| INC-002 | ENU-OD usa ordens ("Garanta", "Implemente autenticação") e depois diz que nem tudo precisa estar no código | QST-010 define o que será implementado |
| INC-003 | O texto alterna "serviço" e "sistema" de consolidado diário | Tratados como a mesma capacidade |
| INC-004 | ENU-OD pede alta disponibilidade, e ENU-NF aceita 5% de perda no consolidado | Lidos como exigências diferentes para partes diferentes |
| INC-005 | O prazo aparece só no e-mail, sem ano nem horário | O dia 30/12 cai em uma quarta-feira em 2026, o que confirma o ano. Recomendamos não deixar o envio para o último dia |

### Entre os estudos preliminares de arquitetura e o produto

Antes da descoberta, houve um estudo preliminar de arquitetura. Ele é material interno, não foi homologado e não faz parte desta baseline. As divergências ficam registradas para que a arquitetura definitiva não as repita. Todas continuam abertas e pertencem à próxima fase.

| ID | O que o estudo previa | O que vale no produto |
| --- | --- | --- |
| INC-006 | Regras de produto tratadas como decisões técnicas | Elas são decididas aqui: DEC-008, DEC-010 e DEC-011. Moeda e fuso foram decididos depois, em DEC-020 e DEC-021 |
| INC-007 | Estorno na data em que é feito | Estorno na data efetiva do original (DEC-010) |
| INC-008 | Metas sem origem no enunciado, e o atraso de 5 segundos expresso em percentil | Meta sem percentil (DEC-013). As demais metas são pendência (QST-011) |
| INC-009 | Consolidado por período e lançamentos por um só dia | O contrário (DEC-014) |
| INC-010 | Contexto sem o cadastro externo, e forma de autenticação já escolhida | Cadastro externo (DEC-009), com autenticação em aberto (QST-010) |
| INC-011 | Estorno somado como um lançamento comum | Estorno e estornado fora dos totais (DEC-016) |

### Entre os documentos de produto

| ID | Inconsistência | Tratamento |
| --- | --- | --- |
| INC-012 | O texto antigo de QST-005 contava saldo incorreto como perda de requisição, e QST-020 dizia o contrário | Corrigida na versão 0.3: saldo incorreto é falha de integridade. Confirmada em DEC-025 |
| INC-013 | RN-004 e RNF-004 exigiam contar todo lançamento no saldo, o que contradiz a exclusão dos estornados | Corrigida na versão 0.3: a exigência vale para lançamentos ativos (DEC-016) |
| INC-014 | QST-011 sugeria exigir a meta de 5 segundos em 95% dos casos, o que mudaria DEC-013 | Corrigida na versão 0.3: a sugestão foi retirada |

### Na revisão independente de 28/12/2026

Todas foram tratadas e verificadas na revisão independente de 28/12/2026. A baseline de produto foi homologada pelo responsável em DEC-030.

| ID | Inconsistência | Tratamento |
| --- | --- | --- |
| INC-R01 | Homologação anunciada na publicação, com documentos ainda em Draft | Metadados atualizados para "Homologado, versão 1.0" após revisão independente e aprovação formal (DEC-030) |
| INC-R02 | Aprovações pendentes espalhadas | Reunidas em [itens submetidos à homologação](#itens-submetidos-à-homologação) |
| INC-R03 | RF-004, RNF-008, jornadas, glossário e indicadores davam a entender que todo registro entra no saldo | Passam a falar em efeitos de lançamentos e estornos, com base nas movimentações efetivas (DEC-016) |
| INC-R04 | Lançamento imutável, mas com situação que muda | Dados originais separados da situação (RN-008, RN-021) |
| INC-R05 | Reenvio e segundo estorno tratados como iguais | Situações separadas em QST-013, RN-013, RN-016, CA-014, CA-019 e CA-030 |
| INC-R06 | Links para arquivo interno e âncora inexistente | Links corrigidos, e decisões reunidas neste documento |
| INC-R07 | Saldo final usado como prova de integridade | Seis condições de verificação no PRD e novo cenário CA-031 |
| INC-R08 | Contagem de dias e metas de planejamento vencidas | Substituídas por datas absolutas |

## Pendências para a arquitetura

Estes pontos não impedem a homologação do produto. Nenhuma solução é proposta aqui.

| Pendência | Origem |
| --- | --- |
| Quanto de segurança implementar e como identificar quem acessa | QST-010, RNF-005, DEC-009 |
| Metas de tempo de resposta, disponibilidade, crescimento e recuperação após falha | QST-011, RNF-006, RNF-007 |
| Condições de medição do atraso de consolidação e o que caracteriza operação normal | DEC-024, RNF-008, QST-011 |
| Como obter e apresentar o momento da última atualização, sem sugerir completude | DEC-028 |
| Integração com o cadastro externo e comportamento quando ele não responde | QST-015, DEP-001 |
| Como representar ou obter a situação do lançamento | RN-021 |
| Como excluir dos totais o lançamento estornado e o estorno, em qualquer ordem de chegada | DEC-016 |
| Como identificar a mesma operação e por quanto tempo reconhecê-la | DEC-023 |
| Tempo de espera que caracteriza timeout | DEC-025 |
| Divisão de resultados longos na consulta de lançamentos | DEC-014, RF-006 |
