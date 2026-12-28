# Premissas, hipóteses e questões em aberto

Status: Draft. Versão 0.3, 21/12/2026.

QST-001 a QST-006, QST-008, QST-009, QST-016 e QST-017 foram decididas por Rogério em 21/12/2026. As demais recomendações são propostas da IA para discussão, sem aprovação.

## Premissas

| ID | Premissa | Por que adotamos | Se estiver errada |
| --- | --- | --- | --- |
| PRE-001 | Crédito é entrada e débito é saída | É o sentido do extrato bancário. O enunciado não define, e a contabilidade usa o sentido inverso para a conta caixa | O sinal de todos os saldos se inverte |
| PRE-002 | O valor é sempre positivo, e o tipo define o sentido | Evita duas formas de registrar a mesma saída | Muda a validação do registro |
| PRE-003 | Existe só uma moeda, o real | O enunciado está em português e não cita moeda | O saldo precisaria ser separado por moeda |
| PRE-004 | A mesma pessoa registra e consulta | O enunciado atribui as duas necessidades ao comerciante | Seriam necessários perfis de acesso |
| PRE-005 | Quem avalia executa a solução na própria máquina, sem contratar serviços | O README precisa explicar "como rodar localmente" (ENU-RT) | Mudam as instruções de execução |
| PRE-006 | O saldo de cada comerciante começa em zero, e dinheiro já existente entra como um crédito | Evita uma funcionalidade de saldo inicial que o enunciado não pede | Seria preciso informar um saldo de abertura. Com a premissa, o crédito inicial aparece no total de créditos do primeiro dia |

## Hipóteses

Decidir com base em uma hipótese não a comprova. Continua sem haver validação com comerciantes reais.

| ID | Hipótese | Como validar | Afeta |
| --- | --- | --- | --- |
| HIP-001 | O comerciante quer saber quanto dinheiro tem ao fim do dia, não só o resultado do dia | Adotada em DEC-007, sem validação com usuários | QST-001 |
| HIP-002 | Parar o registro custa mais ao comerciante do que parar o relatório | O texto de ENU-NF aponta nessa direção, sem explicar o motivo | OBJ-003 |
| HIP-003 | Um pequeno atraso no saldo é aceitável, desde que visível | Atraso de até 5 segundos adotado em DEC-013. O aviso no relatório depende de QST-019 | QST-006, QST-019 |
| HIP-004 | O comerciante precisa ver os lançamentos para conferir o saldo e localizar o que estornar | Adotada em DEC-014, sem validação com usuários | QST-009 |
| HIP-005 | Erros de registro acontecem e precisam de correção | Adotada em DEC-010, sem validação com usuários | QST-003 |
| HIP-006 | Parte dos lançamentos é registrada depois do dia em que ocorreu | Adotada em DEC-011, sem validação com usuários | QST-004 |

## Questões em aberto

Restam dez questões. As necessárias para homologar estão reunidas em uma única [proposta de homologação](prd.md#proposta-de-homologação).

| ID | Questão | Recomendação resumida | Grupo |
| --- | --- | --- | --- |
| QST-013 | Como tratar envio repetido? | Reconhecer o reenvio e não duplicar | Homologação |
| QST-014 | Que dados tem um lançamento? | Tipo, valor, data e descrição opcional | Homologação |
| QST-018 | Que horário define o dia? | America/Sao_Paulo para todos | Homologação |
| QST-020 | O que conta como perda de requisição? | Timeout, recusa e erro do serviço | Homologação |
| QST-010 | Quanto de segurança será implementado? | Identificação e isolamento; o restante documentado | Arquitetura |
| QST-011 | Quais metas usar onde não há número? | Definir como metas do projeto | Arquitetura |
| QST-015 | O que fazer sem resposta do cadastro? | O registro não depende dele a cada lançamento | Arquitetura |
| QST-012 | O que será publicado? | Produto, governança e arquitetura final | Não bloqueante; decidir antes de publicar |
| QST-019 | O relatório avisa até quando está atualizado? | Sim | Não bloqueante |
| QST-007 | Haverá interface visual? | Não nesta entrega | Evolução futura |

### QST-013: como tratar envio repetido?

Uma falha de comunicação pode levar o comerciante a enviar o mesmo lançamento duas vezes.

- **A. Aceitar os dois.** O saldo fica errado até alguém corrigir.
- **B. Recusar lançamentos com dados iguais.** Impede casos legítimos, como duas vendas de 10,00 no mesmo dia.
- **C. Distinguir o reenvio de um novo lançamento.**

**Reavaliação:** DEC-012 separa duplicidade de perda, e RNF-004 proíbe contar duas vezes. Falta decidir se o reenvio é reconhecido no registro. Vale também para o estorno.

**Classificação:** necessária para homologar, porque define o que é duplicidade em RNF-004. Item 6 da proposta.

**Recomendação: C,** por coerência com RNF-004.

### QST-014: que dados tem um lançamento?

O enunciado cita só o tipo. Valor e dia são necessários para calcular um saldo diário.

- **A. Tipo, valor e dia.**
- **B. Os mesmos, com descrição opcional.** Ajuda a reconhecer o lançamento na conferência.
- **C. Também categoria, forma de pagamento e outros.** Sem pedido no enunciado.

**Reavaliação:** DEC-011 torna a data efetiva parte do lançamento. O momento do registro é anotado pelo produto, não informado. Falta decidir o que ocorre quando a data não é informada.

DEC-014 confirmou a descrição como dado opcional na consulta. Falta também definir o tipo mostrado em um estorno. O tipo oposto ao do original é o que se vê em um extrato e não afeta os totais (DEC-016).

**Classificação:** necessária para homologar. Item 5 da proposta.

**Recomendação: B, com o tipo oposto no estorno e assumindo a data atual quando nenhuma for informada.**

### QST-018: que horário define o dia?

A recusa de data futura (DEC-011) e a data atual dependem de quando o dia vira. Com vários comerciantes (DEC-008), pode haver mais de um fuso.

- **A. Fuso America/Sao_Paulo para todos.** Simples. Perto da meia-noite, o dia fica trocado para quem está em outro fuso.
- **B. Fuso de cada comerciante.** Mais preciso. Exige um dado do cadastro externo.

**Classificação:** necessária para homologar, porque decide se um lançamento perto da meia-noite é futuro. Item 4 da proposta. O valor coincide com o da proposta exploratória, mas a justificativa aqui é o enunciado em português e o cadastro externo ainda indefinido.

**Recomendação: A,** com a limitação declarada.

### QST-020: o que conta como perda de requisição?

DEC-012 aplica os 5% às consultas e pede que perda, erro e timeout sejam diferenciados. Para medir CA-007, falta decidir quais entram na conta.

- **A. Só consultas sem nenhuma resposta.** Mais permissiva. Um serviço que só devolvesse erro passaria no teste.
- **B. Toda consulta válida não atendida: timeout, recusa por excesso de carga e erro do serviço.** Reflete a experiência do comerciante.

**Classificação:** necessária para homologar, porque CA-007 precisa de uma forma de contar. Item 8 da proposta.

**Recomendação: B,** com cada tipo contado em separado. Pedido inválido ou sem permissão não conta. Saldo incorreto também não: é falha de integridade, com tolerância zero. A duração do pico não foi informada, e sugerimos medir por 5 minutos: são 15.000 consultas, com até 750 perdas.

### QST-010: quanto de segurança será implementado?

ENU-OD pede autenticação, autorização, criptografia e proteção contra ataques, mas aceita que parte apareça só nas decisões.

- **A. Tudo só documentado.** Poupa prazo e enfraquece um aspecto avaliado.
- **B. Identificação do usuário e isolamento de dados implementados; o restante documentado.**
- **C. Tudo implementado.** Difícil no prazo.

**Reavaliação:** o isolamento já está decidido (DEC-008) e não pode ficar só no papel, o que afasta a opção A. Como identificar quem acessa continua em aberto e pertence à arquitetura.

**Recomendação: B.**

### QST-011: quais metas usar onde não há número?

Faltam medidas para tempo de resposta, disponibilidade, crescimento de carga e tempo de recuperação. ENU-OD pede "métricas e metas claras".

- **A. Deixar sem número.** Não atende ao pedido.
- **B. Definir metas do projeto,** rotuladas como escolha nossa.

**Reavaliação:** DEC-013 fixou a primeira meta, mas não disse em que proporção dos lançamentos ela vale nem o que são "condições normais". A versão 0.2 sugeria exigir a meta em 95% dos casos. A sugestão foi retirada: um percentil mudaria a decisão, que não o prevê. A meta vale como escrita (item 7 da proposta), e as medições mostrarão se ela precisa de revisão.

**Recomendação: B, no início da fase de arquitetura.** As metas da proposta exploratória podem ser o ponto de partida da discussão.

### QST-015: o que fazer sem resposta do cadastro?

DEC-009 cria uma dependência que o enunciado não tem. RNF-001 só trata da queda do consolidado, mas uma consulta ao cadastro a cada lançamento criaria outra forma de parar o registro.

- **A. Confirmar o comerciante no cadastro a cada lançamento.** Informação sempre atual. O registro para quando o cadastro parar.
- **B. Aceitar a referência do comerciante já reconhecida, sem consultar o cadastro a cada lançamento.** O registro continua. Uma mudança no cadastro pode demorar a ter efeito.
- **C. Aceitar qualquer referência.** Mais simples. Permite dados sem dono conhecido.

**Recomendação: B,** por coerência com a prioridade dada ao registro (OBJ-003). A regra para comerciante inativo ficaria fora desta entrega. Na demonstração, bastam comerciantes de exemplo já reconhecidos.

### QST-012: o que será publicado?

"Todas as documentações de projeto devem estar no repositório" (ENU-RT), e o repositório é público.

- **A. Tudo, com as propostas exploratórias e o diário.** Mostra o processo completo, inclusive ideias descartadas.
- **B. Documentação de produto, governança e arquitetura final.** Mantém fora só os arquivos de trabalho que não são documentação do projeto.

**Reavaliação:** já existem um repositório privado de rascunhos e um público. Levar para o público só os arquivos escolhidos, sem copiar o histórico do privado, evita publicar arquivos de trabalho.

**Recomendação: B.** O diário cita o uso de assistentes de IA no trabalho e na revisão. Rogério deve decidir se quer essa informação pública.

### QST-019: o relatório avisa até quando está atualizado?

A recomendação de QST-006 incluía esse aviso, mas DEC-013 fixou só a meta.

- **A. Não.** Relatório mais simples. Durante uma falha, o comerciante não sabe que o saldo está incompleto.
- **B. Sim.** Torna o atraso visível.

**Classificação:** não bloqueia. Sem a aprovação, CA-013 e RN-012 saem do escopo, sem afetar os demais requisitos.

**Recomendação: B.** Durante uma falha, o atraso pode passar muito de 5 segundos, e as metas de recuperação ainda não existem.

### QST-007: haverá interface visual?

O enunciado pede "serviços" e não cita telas.

- **A. Sem interface.** Concentra o esforço no que é avaliado. A demonstração fica menos visual.
- **B. Uma tela simples.** Facilita a demonstração e consome prazo.

**Classificação:** evolução futura.

**Recomendação: A.** O README deve permitir testar as duas jornadas principais sem tela. A interface entra como evolução.

## Questões decididas

O texto original das opções foi mantido como histórico. O que vale é a linha "Decidida". Detalhes no [diário](../governance/project-journal.md#decisões-de-produto).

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

**Decidida em DEC-011.** Opção B. Data efetiva e momento do registro são distintos. A data padrão e o horário de Brasília não fizeram parte da decisão (QST-014, QST-018).

| Interpretação | Impacto |
| --- | --- |
| A. O dia do registro | Mais simples. Um lançamento esquecido entra no dia errado |
| B. O dia informado, com passado permitido | O saldo de dias anteriores pode mudar |
| C. O dia informado, com passado e futuro permitidos | Mistura caixa realizado com previsão |

**Recomendação apresentada: B, usando o dia corrente quando nada for informado.** O produto controla o que aconteceu, e não previsões. O dia vai de 0h a 24h no horário de Brasília. Não haverá limite para datas passadas, pois não existe fechamento de caixa no escopo.

### QST-005: o que são "requisições" e "perda"?

**Decidida em DEC-012.** Opção A, como interpretação do projeto, não da Verity. A duração do pico e a forma de contar a perda continuam abertas (QST-020).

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

**Decidida em DEC-013.** Opção B, com meta inicial de 5 segundos, mais exigente que a recomendação. O aviso no relatório não fez parte da decisão (QST-019).

Se o consolidado pode cair sem afetar o registro, em algum momento o saldo ficará atrasado. O enunciado não diz quanto é aceitável.

| Interpretação | Impacto |
| --- | --- |
| A. Sem atraso: o saldo sempre inclui o último lançamento | Durante uma falha do consolidado, só pode ser cumprido negando a consulta. Aproxima as duas capacidades que RNF-001 quer separar |
| B. Atraso curto e visível | Exige uma meta e a informação de atualização no relatório |
| C. Atualização uma vez ao dia | O saldo do dia corrente não serve para acompanhar o caixa |

**Recomendação apresentada: B, com até 1 minuto em operação normal.** O número é uma sugestão nossa, sem base no enunciado. Durante falhas, o atraso dura até a recuperação.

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

## Inconsistências encontradas

### No enunciado e no e-mail

| ID | Inconsistência | Tratamento |
| --- | --- | --- |
| INC-001 | A lista "obrigatórios" inclui "Boas práticas são bem vindas", que soa opcional | Tratada como desejável, em ENT-014 |
| INC-002 | ENU-OD usa ordens ("Garanta", "Implemente autenticação") e depois diz que nem tudo precisa estar no código | QST-010 define o que será implementado |
| INC-003 | O texto alterna "serviço" e "sistema" de consolidado diário | Tratados como a mesma capacidade |
| INC-004 | ENU-OD pede alta disponibilidade, e ENU-NF aceita 5% de perda no consolidado | Lidos como exigências diferentes para partes diferentes |
| INC-005 | O prazo aparece só no e-mail, sem ano nem horário | O dia 30/12 cai em uma quarta-feira em 2026, o que confirma o ano. Recomendamos não deixar o envio para o último dia |

### Entre as propostas exploratórias e o enunciado

Estes pontos não são correções a fazer agora. Eles entram na revisão da arquitetura, depois da aprovação do PRD.

| ID | Inconsistência | Onde |
| --- | --- | --- |
| INC-006 | Regras de produto aparecem como premissas ou decisões técnicas. Estorno, recusa de data futura e vários comerciantes foram aprovados depois (DEC-008, DEC-010, DEC-011). A moeda única e o fuso continuam sem aprovação (PRE-003, QST-018) | `arquitetura.md` seção 1, ADR 5, ADR 8 |
| INC-007 | O estorno usa por padrão a data em que foi feito, "para não mudar o saldo de dias já consultados". Isso conflita com DEC-010, que usa a data efetiva do original, e com a aceitação de retroativos. **Conflito aberto, para a revisão da arquitetura. O ADR não foi alterado** | ADR 5 |
| INC-008 | Metas de disponibilidade e tempo de resposta têm números que o enunciado não traz. O atraso de 5 segundos aparece como p95, e DEC-013 não prevê percentil | `arquitetura.md` seção 8 |
| INC-009 | O consolidado aceita período, e a consulta de lançamentos aceita só um dia. DEC-014 decidiu o contrário | `arquitetura.md` seção 7 |
| INC-010 | O cadastro externo de comerciantes (DEC-009) não aparece no contexto, e o ADR 8 já define como o comerciante é identificado e autenticado, o que a decisão deixou em aberto | `arquitetura.md` seção 2, ADR 8 |
| INC-011 | O estorno é tratado "como outro lançamento qualquer", de tipo oposto, o que o somaria nos totais. Conflita com DEC-016 | ADR 5 |

### Entre os documentos de produto

| ID | Inconsistência | Tratamento |
| --- | --- | --- |
| INC-012 | O texto antigo de QST-005 contava saldo incorreto como perda de requisição, e QST-020 dizia o contrário | Corrigida na versão 0.3: saldo incorreto é falha de integridade. Confirmação no item 8 da proposta |
| INC-013 | RN-004 e RNF-004 exigiam contar todo lançamento no saldo, o que contradiz a exclusão dos estornados | Corrigida na versão 0.3: a exigência vale para lançamentos ativos (DEC-016) |
| INC-014 | QST-011 sugeria exigir a meta de 5 segundos em 95% dos casos, o que mudaria DEC-013 | Corrigida na versão 0.3: a sugestão foi retirada |

## Impactos sobre a arquitetura exploratória

Levantamento para a próxima fase. Nenhum ADR, diagrama ou `arquitetura.md` foi alterado, e nenhuma solução é proposta aqui.

| Documento | O que reavaliar | Origem |
| --- | --- | --- |
| ADR 1 | A fronteira do serviço de lançamentos passa a incluir a consulta por período. O cadastro externo não é considerado | DEC-009, DEC-014 |
| ADR 2 e contrato do evento | O evento já indica o original de um estorno. Avaliar se isso basta para excluir os dois dos totais | DEC-016 |
| ADR 3 | A afirmação de que a ordem de chegada não importa se apoia em somas simples. Reavaliar com a exclusão do original e do estorno dos totais | DEC-016 |
| ADR 4 | Nenhum impacto identificado | |
| ADR 5 | Data do estorno (INC-007), estorno tratado como lançamento comum (INC-011) e anonimização da descrição, que alteraria o original | DEC-010, DEC-015, DEC-016 |
| ADR 6 | Os totais por dia precisam excluir estornados e estornos. O recálculo dos dias seguintes continua válido | DEC-016 |
| ADR 7 | Nenhum impacto direto. Depende de rever o ADR 6 | DEC-016 |
| ADR 8 | Já define identificação e autenticação, que continuam em aberto (INC-010) | DEC-009, QST-010 |
| `arquitetura.md`, seção 2 e diagrama de contexto | Falta o cadastro externo | DEC-009 |
| `arquitetura.md`, seção 7 | As consultas estão invertidas em relação à decisão: lançamentos por um dia e consolidado por período (INC-009) | DEC-014 |
| `arquitetura.md`, seção 8 | O atraso de 5 segundos aparece como p95 (INC-008) | DEC-013 |
