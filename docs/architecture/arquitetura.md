# Arquitetura da Cash Flow Platform

Status: Direcionamento homologado por Rogério Lamarques em 29/12/2026, após parecer favorável da revisão independente. A revisão independente da implementação foi favorável. Em 30/12/2026, Rogério Lamarques homologou a solução para entrega e autorizou a integração à branch main, com as ressalvas descritas no [registro de homologação](validacao-manual.md).
Data: 29/12/2026. Fonte de produto: [baseline 1.0](../product/README.md), commit `b9056ad`.

| Documento | Conteúdo |
| --- | --- |
| Este | Visão, C4, fluxos, segurança, resiliência, observabilidade, desempenho e implantação local |
| [Drivers e alternativas](drivers-e-alternativas.md) | Por que cada decisão foi tomada, metas e riscos |
| [ADRs](adr/README.md) | As decisões, uma a uma |
| [Dados e contratos](dados-e-contratos.md) | Modelo de dados, APIs e contrato de integração |
| [Rastreabilidade](rastreabilidade.md) | Produto, arquitetura, critérios e testes |
| [Testes e resultados](testes-e-resultados.md) | O que foi medido na solução, como e com que limites |
| [Homologação no navegador](homologacao-no-navegador.md) | Roteiro funcional com Swagger UI |
| [Validação manual](validacao-manual.md) | Resultados, evidências pessoais e aceite formal em 30/12/2026, com ressalvas documentadas |
| [Validação local](validacao-local.md) | A repetição dos testes pelo responsável, em outra máquina |
| [Evidências preliminares](evidencias/README.md) | Experimentos anteriores à implementação |

## 1. A solução em poucas linhas

- **Lançamentos** registra, estorna e lista. Guarda um razão que só recebe inserções. Não conhece o Consolidado.
- **Consolidado** busca os movimentos novos, em ordem, mantém os totais de cada dia e responde o saldo diário.
- Cada um tem processo e banco próprios. Se o Consolidado cair, nada muda para quem registra.
- Todo movimento recebe um número de sequência sem lacunas, na ordem em que foi confirmado. O Consolidado grava os totais e a posição lida na mesma transação. Dessas duas regras vêm a ausência de perda e de repetição.

## 2. Visão C4

### 2.1 Nível 1: contexto

~~~mermaid
flowchart TB
    com(["Comerciante<br/>[Pessoa]<br/>Registra, estorna e consulta"])
    cfp["Cash Flow Platform<br/>[Sistema]<br/>Controla lançamentos e informa<br/>o saldo diário consolidado"]
    idp["Provedor de identidade<br/>[Sistema externo]<br/>Autentica e emite credenciais"]
    cad["Cadastro de comerciantes<br/>[Sistema externo]<br/>Atribui a referência do comerciante"]
    com -->|"Lançamentos e consultas<br/>[HTTPS, JSON]"| cfp
    com -->|"Obtém credencial<br/>[OAuth 2.0]"| idp
    cfp -->|"Obtém chaves públicas<br/>[HTTPS]"| idp
    cad -.->|"Reconhecimento e desativação<br/>(integração externa, não implementada)"| idp
    classDef pessoa fill:#08427b,color:#fff,stroke:#052e56
    classDef sistema fill:#1168bd,color:#fff,stroke:#0b4884
    classDef externo fill:#6b6b6b,color:#fff,stroke:#4a4a4a
    class com pessoa
    class cfp sistema
    class idp,cad externo
~~~

Não há ligação entre a plataforma e o cadastro. É proposital: o cadastro parado não pode parar o registro ([ADR-0009](adr/0009-comerciante-vem-da-credencial.md)).

### 2.2 Nível 2: contêineres

~~~mermaid
flowchart TB
    com(["Comerciante<br/>[Pessoa]"])
    subgraph cfp["Cash Flow Platform"]
        la["Serviço de Lançamentos<br/>[Contêiner: C#, ASP.NET Core 10]<br/>Registro, estorno, consulta<br/>e leitura de movimentos"]
        ldb[("Banco de Lançamentos<br/>[Contêiner: PostgreSQL 18]<br/>Razão e sequência")]
        ca["Serviço do Consolidado<br/>[Contêiner: C#, ASP.NET Core 10]<br/>Consolidação contínua<br/>e relatório diário"]
        cdb[("Banco do Consolidado<br/>[Contêiner: PostgreSQL 18]<br/>Totais por dia e posição lida")]
    end
    idp["Provedor de identidade<br/>[Externo; Keycloak no ambiente local]"]
    com -->|"POST e GET /v1/lancamentos<br/>[HTTP, JSON]"| la
    com -->|"GET /v1/consolidados/{data}<br/>[HTTP, JSON]"| ca
    ca -->|"GET /interno/v1/movimentos<br/>a cada 1 s [HTTP, JSON]"| la
    la -->|"Lê e insere [SQL]"| ldb
    ca -->|"Lê e atualiza [SQL]"| cdb
    la -.->|"Chaves públicas"| idp
    ca -.->|"Chaves públicas e credencial de serviço"| idp
    classDef pessoa fill:#08427b,color:#fff,stroke:#052e56
    classDef cont fill:#438dd5,color:#fff,stroke:#2e6295
    classDef externo fill:#6b6b6b,color:#fff,stroke:#4a4a4a
    class com pessoa
    class la,ldb,ca,cdb cont
    class idp externo
~~~

A única seta entre os serviços sai do Consolidado. O Lançamentos não tem endereço, configuração nem código que mencione o Consolidado.

### 2.3 Responsabilidades internas

Cada serviço é um projeto com quatro pastas: `Dominio` (regras puras), `Aplicacao` (casos de uso), `Infraestrutura` (banco, HTTP) e `Api`. As dependências apontam para o domínio. Um diagrama de componentes repetiria esta tabela, por isso não foi feito.

| Serviço | Parte | Responsabilidade |
| --- | --- | --- |
| Lançamentos | Registro | Validar, reconhecer reenvio, numerar e gravar |
| Lançamentos | Estorno | Copiar os dados do original e impedir o segundo estorno |
| Lançamentos | Consulta | Listar por período, com a situação deduzida |
| Lançamentos | Leitura de movimentos | Entregar páginas em sequência, com o limite seguro |
| Consolidado | Consolidador | Buscar, conferir, aplicar e avançar a posição |
| Consolidado | Relatório | Calcular o saldo do dia a partir dos totais |
| Consolidado | Situação da consolidação | Expor posição, atraso e bloqueio à operação |

Os serviços não compartilham biblioteca de domínio. O formato do movimento é descrito nos dois lados e conferido pelos testes de sistema, que ligam os dois. O projeto `Plataforma.Web` reúne só o que é técnico e igual: validação de credencial, formato de erro, JSON, conexão e saúde. Copiar esse código deixaria duas versões da validação de segurança para manter.

## 3. Fluxos críticos

### 3.1 Registrar um lançamento

~~~mermaid
sequenceDiagram
    autonumber
    actor C as Comerciante
    participant L as Lançamentos
    participant B as Banco de Lançamentos
    C->>L: POST /v1/lancamentos com Idempotency-Key
    L->>L: Valida credencial e obtém o comerciante
    L->>B: Existe operação com essa chave?
    alt Existe, com o mesmo pedido
        L-->>C: 201 com o resultado original e Idempotency-Replayed
    else Existe, com pedido diferente
        L-->>C: 409 conflito
    else Não existe
        L->>L: Valida tipo, valor e data
        rect rgb(235, 243, 252)
            Note over L,B: Seção crítica
            L->>B: Incrementa o contador, insere e confirma, em uma instrução
        end
        L-->>C: 201 com o lançamento
    end
~~~

Se dois reenvios chegarem juntos, os dois passam pela busca. O segundo falha na unicidade do banco, desfaz a transação e devolve o resultado do primeiro. No estorno, o segundo também pode encontrar o original já estornado pelo primeiro. Por isso, a chave é procurada de novo antes de qualquer recusa.

### 3.2 Estornar, inclusive com pedidos simultâneos

~~~mermaid
sequenceDiagram
    autonumber
    actor C1 as Pedido 1
    actor C2 as Pedido 2
    participant L as Lançamentos
    participant B as Banco de Lançamentos
    C1->>L: POST /v1/lancamentos/{id}/estorno, chave k1
    C2->>L: POST /v1/lancamentos/{id}/estorno, chave k2
    L->>B: Busca o original pelo id e pelo comerciante
    Note over L: Não encontrado ou de outro comerciante: 404<br/>É um estorno: 409
    L->>B: Pedido 1: contador + inserção com estorno_de
    L->>B: Pedido 2: aguarda o contador
    B-->>L: Pedido 1 confirmado, sequência n
    B-->>L: Pedido 2: estorno_de já existe, desfeito
    L-->>C1: 201 com o estorno
    L-->>C2: 409 lançamento já estornado
~~~

O estorno só pode ler um original já confirmado, e só depois obtém seu número. Por isso, **o original sempre tem sequência menor que a do estorno**.

### 3.3 Consolidar

~~~mermaid
sequenceDiagram
    autonumber
    participant K as Consolidador
    participant D as Banco do Consolidado
    participant L as Lançamentos
    loop A cada 1 s, sem pausa se houver mais páginas
        K->>D: Lê a geração g, a posição p e o id do movimento em p
        K->>L: GET /interno/v1/movimentos?depoisDe=p&limite=500
        L-->>K: Movimentos, idAnterior, limiteSeguro, lidoEm
        K->>K: Confere histórico, continuidade, completude e conteúdo
        rect rgb(235, 243, 252)
            Note over K,D: Uma transação
            K->>D: Avança de p para q, só se ainda for p e a geração ainda for g
            alt Outra instância avançou, ou houve reconstrução
                K->>D: ROLLBACK e recomeça
            else Posição avançada
                K->>D: Soma os efeitos aos totais dos dias
                K->>D: Se q = limiteSeguro, grava ultimaSincronizacao = lidoEm
                K->>D: COMMIT
            end
        end
    end
~~~

A posição é avançada **antes** dos totais, dentro da transação. A segunda instância espera nessa linha, percebe que a posição mudou e desiste sem somar nada.

**O que é conferido em cada página, antes de confirmar:**

| Conferência | Resultado se falhar | Código do bloqueio |
| --- | --- | --- |
| A resposta segue o contrato, em uma versão conhecida | Bloqueio | `RESPOSTA_ILEGIVEL`, `VERSAO_DESCONHECIDA` |
| `limiteSeguro` não é menor que a posição, e `idAnterior` é o movimento que o Consolidado aplicou por último | Bloqueio por histórico divergente ([seção 6.4](#64-restauração-do-banco-de-lançamentos)) | `HISTORICO_DIVERGENTE` |
| Página vazia só quando `limiteSeguro` é igual à posição | Bloqueio. Vazia com movimentos pendentes é defeito, e **não** ausência de novidade | `PAGINA_INCOMPLETA` |
| As sequências são p+1, p+2, sem lacuna, repetição ou troca de ordem | Aplica as anteriores e bloqueia | `LACUNA_NA_SEQUENCIA` |
| Nenhuma sequência passa de `limiteSeguro`, e o conteúdo é válido | Aplica as anteriores e bloqueia | `LIMITE_INCOERENTE`, `MOVIMENTO_INVALIDO` |
| Nenhum total do dia fica negativo, conferido pelo banco ao aplicar | Aplica as anteriores e bloqueia | `TOTAL_NEGATIVO` |

Uma página parcial, contínua mas menor que o limite declarado, é aplicada, e a busca segue sem pausa. Ela não atualiza `ultimaSincronizacao`.

### 3.4 Falha e recuperação do Consolidado

~~~mermaid
sequenceDiagram
    autonumber
    actor C as Comerciante
    participant L as Lançamentos
    participant K as Consolidado
    participant D as Banco do Consolidado
    Note over K,D: Consolidado e seu banco param na posição 100
    C->>L: Registra e estorna
    L-->>C: 201, normalmente (sequências 101 a 150)
    Note over K,D: Consolidado volta
    K->>D: Lê a posição: 100
    K->>L: Movimentos depois de 100
    C->>L: Continua registrando (151, 152)
    L-->>K: 101 a 152, limite seguro 152
    K->>D: Aplica, avança para 152 e registra a sincronização
~~~

Não há procedimento de recuperação: voltar de uma queda é o mesmo caminho da operação normal.

## 4. Garantias da integração

| O que se exige | Como é garantido | Experimento preliminar |
| --- | --- | --- |
| Ordem causal entre original e estorno | O estorno lê um original confirmado e só então recebe número. A ordem dos números é a ordem de confirmação | E2 |
| Nenhuma perda | Um número maior só fica visível depois dos menores. A sequência não tem lacunas, e o leitor recusa página que tenha | E1, E2, E3 |
| Nenhum efeito repetido | Cada posição é ultrapassada uma única vez, junto com os totais | E2 |
| Totais e posição atômicos | Uma transação no banco do Consolidado | E2 |
| Queda antes do commit | Nada foi gravado. A página é buscada de novo | E2 |
| Queda depois do commit | A posição já avançou. A leitura segue dali | E2 |
| Dois processos no mesmo intervalo | O avanço é condicionado à posição esperada. Só um consegue | E2 |
| Página incompleta não passa por sincronização | A página é comparada com o limite que ela mesma declara | Só na solução |
| Reconstrução exclusiva | O avanço também é condicionado à geração, que muda a cada reconstrução | Só na solução |
| Recuperar atraso com registros chegando | Páginas em sequência, sem pausa, até alcançar o limite | E2, com ressalva abaixo |

A recuperação depende de consolidar mais rápido do que se registra. No experimento, a 85 registros por segundo, cerca de 10.000 movimentos foram recuperados em 3 segundos. Em uma execução anterior, com páginas menores e cerca de 900 por segundo, o atraso não foi alcançado durante a escrita. Esses experimentos orientaram a decisão. As mesmas verificações foram refeitas com a solução real e estão em [testes e resultados](testes-e-resultados.md).

**Metadado técnico.** A única linha atualizada no banco de Lançamentos é o contador de sequência. Ele não contém dado financeiro. O número é gravado junto com o lançamento e nunca muda.

## 5. Segurança e isolamento

### 5.1 Quatro responsabilidades distintas

| Pergunta | Mecanismo | Onde | Falha |
| --- | --- | --- | --- |
| **Autenticação do comerciante:** quem é? | Credencial JWT emitida pelo provedor. São conferidos assinatura, emissor, destinatário e validade | Entrada dos dois serviços | 401 |
| **Autorização:** pode fazer esta operação? | Permissão exigida por rota: `lancamentos:escrever`, `lancamentos:ler`, `consolidado:ler`. Rotas de comerciante também exigem `comerciante_id` | Entrada dos dois serviços | 403 |
| **Isolamento:** de quem são os dados? | Todo acesso ao banco recebe o `comerciante_id` da credencial. Ele nunca é aceito no pedido | Casos de uso e consultas | 404 |
| **Entre serviços:** é mesmo o Consolidado? | Credencial própria do serviço (`client_credentials`), só com `movimentos:ler` e sem `comerciante_id` | Rota interna de Lançamentos | 401 ou 403 |

As duas credenciais não se substituem: a do comerciante não lê movimentos, e a do Consolidado não registra nem consulta lançamentos. Uma terceira permissão, `operacao:ler`, protege a situação da consolidação.

As rotas são negadas por padrão. Uma rota sem permissão declarada não fica aberta, e um teste confere a lista inteira.

A resposta 404 ao acesso a lançamento alheio foi aprovada por Rogério. Ela é idêntica à de um lançamento inexistente. O relatório consolidado não tem esse caso: o pedido só informa a data.

### 5.2 Desativação de comerciante

Impedir a emissão e a renovação de credenciais cabe à integração externa entre cadastro e identidade, que não será implementada.

**Risco declarado (RAR-08):** os serviços validam a credencial localmente. Uma credencial emitida antes da desativação continua aceita até expirar, por até 15 minutos. Isso não é revogação imediata. O valor supõe relógios sincronizados e tolerância de relógio zerada na validação, porque a biblioteca do .NET acrescenta tolerância por padrão.

### 5.3 Outras proteções

| Nesta entrega | Representado na arquitetura |
| --- | --- |
| Usuário de banco da aplicação sem permissão de alterar ou excluir lançamentos | Segunda barreira de isolamento por regras de linha no banco |
| Consultas parametrizadas, limite de tamanho de pedido e de página | Limite de uso e proteção contra ataques na borda |
| Registros técnicos sem valor, descrição nem credencial | TLS em todo o tráfego e criptografia em repouso |
| Segredos de exemplo, só no ambiente local, com aviso no README | Cofre de segredos com troca periódica |
| Rota interna protegida por credencial | Rota interna também bloqueada na borda |

## 6. Resiliência, recuperação e observabilidade

### 6.1 O que acontece em cada falha

| Falha | Registro e histórico | Relatório | Recuperação |
| --- | --- | --- | --- |
| Consolidado cai | Normal | Indisponível | Automática |
| Banco do Consolidado cai | Normal | Indisponível | Automática |
| Lançamentos cai | Indisponível | Responde com o último saldo e a data da sincronização | Automática |
| Banco de Lançamentos cai | Indisponível | Idem | Automática. Perda zero depende da durabilidade do disco local; em produção, de réplica síncrona |
| Provedor de identidade cai | Normal para credencial válida e chaves já carregadas | Idem | Após 15 minutos, a consolidação pausa até ele voltar (RAR-09) |
| Cadastro cai | Normal | Normal | Não se aplica |
| Movimento defeituoso | Normal | Último saldo correto, envelhecendo | Seção 6.3 |
| Banco de Lançamentos restaurado para um ponto anterior | Volta com dados faltando | Para no último saldo, que pode ser a única evidência da perda | Seção 6.4. **Não é automática** |

Falha passageira na busca (rede, tempo esgotado, erro 5xx) é repetida com espera crescente, até 5 segundos. O teto é baixo porque também limita a demora para voltar. Transações têm tempo máximo no banco, para que uma conexão travada não retenha a sequência.

### 6.2 Três informações que não se confundem

| Informação | Significado | Quem vê |
| --- | --- | --- |
| `ultimaSincronizacao` | Início da última leitura em que o Consolidado alcançou o **limite seguro**: a maior sequência confirmada naquele momento. Avança mesmo sem novidade | Comerciante, no relatório |
| `posicaoProcessada` | Número do último movimento aplicado | Operação |
| Atraso | `movimentosPendentes` (limite conhecido menos posição) e `segundosDesdeSincronizacao` | Operação |

O relatório traz um aviso fixo de que movimentos confirmados podem ainda não constar. Durante uma recuperação, `ultimaSincronizacao` não avança até o limite ser alcançado, embora o saldo já inclua parte dos movimentos. A posição não vai para o comerciante porque a sequência é global e revelaria o volume dos demais.

### 6.3 Movimento defeituoso

Um movimento, ou uma página, é defeituoso quando repetir a leitura não resolve: lacuna, página vazia com pendentes, versão desconhecida, conteúdo inválido, total que ficaria negativo ou histórico divergente. O defeito provável está no código ou no contrato, porque o banco de Lançamentos já recusa dados inválidos.

A sequência é única para todos. Portanto, **um defeito para a atualização do saldo de todos os comerciantes**. A proposta aceita isso, porque pular o movimento produziria um saldo errado sem aviso ([ADR-0010](adr/0010-bloqueio-diante-de-movimento-defeituoso.md)).

| Etapa | Mecanismo |
| --- | --- |
| Identificar | Aplica os movimentos anteriores ao defeito, para na posição e grava estado `BLOQUEADA`, posição, motivo e horário |
| Alertar | Registro técnico de erro, repetido a cada tentativa, e consulta de situação. Em produção, aciona o plantão |
| Informar | O relatório segue com o último saldo correto, e `ultimaSincronizacao` mostra a idade |
| Retomar | Corrigida a causa, a nova tentativa a cada 30 segundos aplica o movimento e desbloqueia. Nenhum comando pula movimentos |
| Reconstruir | Se os totais forem suspeitos, o comando `reconstruir` apaga totais e posição em uma transação, e a consolidação contínua relê tudo |

Durante a reconstrução, e antes da primeira sincronização, o relatório responde 503, porque um saldo parcial seria um saldo incorreto. Os movimentos permanecem no razão em todos os casos.

**Exclusividade da reconstrução.** A projeção tem uma geração. O comando trava a linha de controle, apaga os totais, volta a posição a zero e soma 1 à geração, em uma transação. Um avanço em curso termina antes, porque usa a mesma trava. Quem leu a posição antes da reconstrução tem a geração antiga e não consegue gravar. Só a posição não bastaria: a projeção pode voltar ao mesmo número enquanto o consumidor atrasado ainda segura uma página antiga.

A releitura começa no próximo ciclo: até 1 segundo em operação normal, ou até 30 segundos se a consolidação estava bloqueada.

### 6.4 Restauração do banco de Lançamentos

Duas operações com nomes parecidos resolvem problemas diferentes:

| | Reconstruir a projeção | Recuperar dados financeiros |
| --- | --- | --- |
| Problema | Os totais do Consolidado são suspeitos ou se perderam | O razão de Lançamentos perdeu registros confirmados |
| Fonte | O razão, que está íntegro | Cópia de segurança, réplica ou registro de transações do PostgreSQL |
| Onde | Comando `reconstruir` | Procedimento de banco de dados, fora da plataforma |
| Perda possível | Nenhuma | Tudo o que foi confirmado depois do ponto restaurado |

**Reconstruir não recupera lançamentos.** Se o razão perdeu registros, a reconstrução faz o Consolidado concordar com um razão incompleto e apaga os totais, que podem ser a única evidência do que faltou.

**Riscos da restauração para um ponto anterior:**

1. Lançamentos confirmados ao comerciante deixam de existir. A plataforma não tem como refazê-los, porque o Consolidado guarda totais, e não movimentos.
2. As sequências perdidas são atribuídas de novo, a outros lançamentos. Comparar só números esconderia a troca.
3. As identificações de operação perdidas também somem. O reenvio de uma delas cria um lançamento novo. Isso ajuda a recuperar o que o comerciante ainda puder reenviar.

**Como é percebido.** O Consolidado guarda o id do último movimento aplicado, e a origem devolve o id que tem naquela posição. Se o razão ficou mais curto, ou se cresceu de novo com outros registros, os ids não coincidem e a consolidação para com `HISTORICO_DIVERGENTE`.

**O que fazer, nesta ordem:**

1. Não reconstruir. Copiar o banco do Consolidado.
2. Tentar recuperar o razão completo, por réplica ou retorno a um ponto no tempo mais recente. Se conseguir, a consolidação volta sozinha.
3. Se não conseguir, comparar os totais preservados com o razão restaurado, por comerciante e dia. A diferença mostra o que falta, e o que foi confirmado precisa ser registrado outra vez.
4. Só então executar `reconstruir --aceitar-perda-da-origem`. Sem essa opção, o comando recusa.

**Limites.** O sinal só existe se o Consolidado já tiver aplicado algum dos registros perdidos. Uma perda de registros que ele ainda não tinha lido não é percebida. Também não é percebida se alguém reconstruir antes de a consolidação perceber a divergência. No ambiente local não há cópia nem réplica: perder o volume é perder os dados. Em produção, a proteção é réplica síncrona com retorno a um ponto no tempo.

### 6.5 Sinais

| Sinal | Uso | Alerta proposto para produção |
| --- | --- | --- |
| `segundosDesdeSincronizacao` | Principal indicador do Consolidado | Acima de 30 s |
| `movimentosPendentes` | Tamanho do atraso | Crescendo por 5 minutos |
| Estado `BLOQUEADA` | Movimento defeituoso | Imediato |
| Duração e resultado das consultas | Metas de RNF-003 | Perda acima de 1% |
| Duração do registro | Espera na sequência | p95 acima de 500 ms |

`/health/live` diz se o processo responde. `/health/ready` diz se o serviço alcança o próprio banco. O atraso não derruba a prontidão: retirar o serviço do ar por estar atrasado só pioraria a situação. Os registros técnicos são estruturados e levam um identificador de correlação, que também aparece nas respostas de erro como `traceId`.

Nesta entrega, os três primeiros sinais estão em `GET /interno/v1/consolidacao`. A exportação de métricas em formato padrão e os alertas ficaram como evolução.

## 7. Desempenho e escala

- **Consulta:** soma os totais por dia de um comerciante. Dez anos são cerca de 3.650 linhas pequenas. Sem cache, pelos motivos de [DA-04](drivers-e-alternativas.md#da-04-cálculo-do-saldo-acumulado).
- **Registro:** passa pela sequência única. O experimento E4 mediu de 1.200 a 1.700 registros por segundo só no banco. Em discos mais lentos, o limite cai, porque a trava dura uma confirmação.
- **Crescer em leitura:** mais instâncias do Consolidado atrás de um balanceador. O avanço condicionado já permite várias.
- **Crescer em escrita:** mais instâncias de Lançamentos ajudam no processamento, mas não na sequência. Se o registro se aproximar de metade do limite medido, a saída é uma sequência por grupo de comerciantes, com uma posição para cada.

As metas e a forma de medir estão em [QST-011](drivers-e-alternativas.md#61-qst-011-metas-e-medição), e os números medidos, em [testes e resultados](testes-e-resultados.md).

## 8. Implantação

### 8.1 Local

~~~mermaid
flowchart LR
    nav["Terminal do avaliador<br/>curl"]
    subgraph dc["Docker Compose"]
        kc["identidade<br/>Keycloak :8080"]
        la["lancamentos-api :5001"]
        ca["consolidado-api :5002"]
        ldb[("lancamentos-db")]
        cdb[("consolidado-db")]
        k6["carga (k6), conferência e testes<br/>só no perfil de teste"]
    end
    nav --> kc
    nav --> la
    nav --> ca
    la --> ldb
    ca --> cdb
    ca --> la
    la -.-> kc
    ca -.-> kc
    k6 -.-> ca
    k6 -.-> la
~~~

- `docker compose up` sobe cinco contêineres. O único requisito é o Docker.
- As tabelas e o usuário restrito são criados por arquivos SQL na primeira subida de cada banco. Não há ferramenta de migração nesta entrega.
- O Keycloak importa dois comerciantes de exemplo, a credencial do Consolidado e a de operação. Ele é o maior peso do ambiente, com 620 a 960 MB de memória medidos.
- `docker-compose.demonstracao.yml` acrescenta Swagger UI em `/swagger` de cada serviço, em um projeto com volumes próprios. O recurso exige a configuração `Demonstracao:Swagger`, desligada por padrão. Ele descreve só as APIs do comerciante, não dispensa credencial em nenhuma delas e não deve ser ligado em produção.
- Só as três portas acima ficam expostas, e apenas para a própria máquina. Os bancos ficam na rede interna.
- Para desligar o Consolidado inteiro: `docker compose kill consolidado-api consolidado-db`. O roteiro `infra/ensaios/queda.sh` faz isso e mede a volta.
- O emissor é visto por fora como `localhost` e por dentro pelo nome do contêiner. A configuração do Keycloak mantém um emissor único.

### 8.2 Produção, só representada

Duas ou mais instâncias de cada serviço, balanceador com TLS, PostgreSQL gerenciado com réplica síncrona e cópias para retorno a um ponto no tempo, provedor de identidade corporativo, painéis e alertas centralizados. Sem escolha de nuvem, porque nenhum requisito a define.

## 9. Riscos que permanecem

A lista completa está em [riscos arquiteturais](drivers-e-alternativas.md#33-riscos-arquiteturais). Os que merecem discussão:

1. Um defeito para a atualização de todos os comerciantes (RAR-02). Isolar por comerciante é evolução.
2. A restauração do banco de Lançamentos pode perder registros confirmados, e a reconstrução não os traz de volta (RAR-07).
3. Credencial aceita por até 15 minutos após a desativação (RAR-08).
4. A escrita passa por um ponto único de ordenação (RAR-10).
5. O ambiente local depende de um provedor de identidade pesado (RAR-05).
