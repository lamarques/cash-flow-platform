# Matriz de rastreabilidade arquitetural

Status: atualizada em 29/12/2026, com a implementação. As seções 1 e 2 dizem onde cada item é tratado. A seção 3 diz o que o verifica.

Um teste aprovado é evidência, e não homologação. O aceite dos critérios cabe à revisão independente e ao responsável pelo projeto.

## 1. Requisitos

| Requisito | Drivers | Onde é atendido | ADR | Critérios |
| --- | --- | --- | --- | --- |
| RF-001 | DRV-02, DRV-07 | Lançamentos, registro | 0005, 0006 | CA-001, CA-002, CA-011, CA-012, CA-014, CA-032, CA-033, CA-034 |
| RF-002 | DRV-04, DRV-05, DRV-11 | Consolidado, relatório | 0004 | CA-003, CA-009, CA-013, CA-020, CA-029, CA-035 |
| RF-003 | DRV-02, DRV-05 | Consolidador | 0002, 0004 | CA-003, CA-004, CA-016, CA-020 |
| RF-004 | DRV-03 | Consolidador, posição lida | 0002, 0003 | CA-006, CA-031 |
| RF-005 | DRV-02, DRV-07 | Lançamentos, estorno | 0005, 0006 | CA-010, CA-017, CA-019, CA-027, CA-028, CA-030 |
| RF-006 | DRV-08 | Lançamentos, consulta | 0005 | CA-021, CA-022, CA-023, CA-024, CA-025, CA-026 |
| RNF-001 | DRV-01 | Processos e bancos separados | 0001, 0002 | CA-005, CA-031 |
| RNF-002, RNF-003 | DRV-04 | Totais por dia | 0001, 0004 | CA-007 |
| RNF-004 | DRV-02 | Restrições do banco, sequência, transação do Consolidador | 0003, 0005, 0006, 0010 | CA-006, CA-014, CA-030, CA-031, CA-032 |
| RNF-005 | DRV-08 | Validação de credencial e permissões | 0008 | CA-015 |
| RNF-006 | DRV-10 | Serviços sem estado local | 0001, 0003 | Sem critério na baseline. Meta do projeto: 100 consultas/s |
| RNF-007 | DRV-03, DRV-10 | Retomada, sinais de operação | 0002, 0010 | Sem critério na baseline. Meta do projeto: 60 s de recuperação |
| RNF-008 | DRV-06 | Busca a cada segundo | 0002 | CA-018 |
| RNF-009 | DRV-08 | `comerciante_id` da credencial | 0008, 0009 | CA-008, CA-025 |
| DEP-001, QST-015 | DRV-09 | Nenhuma chamada ao cadastro | 0009 | Sem critério na baseline |
| RES-001, DEC-029, ENT-005 | DRV-12, DRV-13 | C#, Docker Compose | 0007 | Execução em máquina limpa |

## 2. Regras de negócio

| Regra | Invariante | Onde é garantida |
| --- | --- | --- |
| RN-001, RN-002, RN-005, RN-010 | INV-06 | Domínio e restrições de `lancamento` |
| RN-003, RN-004, RN-018 | INV-08, INV-09 | Tabela de efeitos do Consolidador |
| RN-006, RN-014, RN-020 | INV-10 | Soma dos totais por dia na leitura |
| RN-007, RN-009 | INV-07 | Domínio, com relógio em America/Sao_Paulo |
| RN-008, RN-015, RN-022 | INV-01, INV-05 | Só inserções; estorno copia o original |
| RN-011 | INV-11 | Credencial e filtro obrigatório |
| RN-012 | Não se aplica | `ultimaSincronizacao` e aviso no relatório |
| RN-013 | INV-02 | Unicidade da chave e impressão do pedido |
| RN-016 | INV-03 | Unicidade de `estorno_de` |
| RN-017 | INV-04 | Domínio |
| RN-019 | Não se aplica | Ausência de cadastro na plataforma |
| RN-021 | INV-01 | Situação deduzida |
| RN-023 | Não se aplica | Validação do período |

## 3. Critérios de aceite e o que os verifica

Os resultados estão em [testes e resultados](testes-e-resultados.md). Os testes de um critério trazem o código dele no nome. Onde o vínculo é indireto, a tabela diz o que o teste cobre.

| Critério | O que exige | Verificação |
| --- | --- | --- |
| CA-001 | Registro confirmado, no histórico e no saldo | Lancamentos.Testes: RegistroTestes. Sistema.Testes: IntegracaoTestes |
| CA-002 | Tipo ou valor ausente ou inválido | Lancamentos.Testes: DominioTestes, RegistroTestes |
| CA-003, CA-004 | Parcelas do dia, só com lançamentos do dia | Consolidado.Testes: RelatorioTestes |
| CA-005 | Lançamentos funciona com o Consolidado parado | Sistema.Testes: IntegracaoTestes. Ensaio de queda |
| CA-006 | Recuperação sem falta nem repetição | Consolidado.Testes: ConsolidacaoTestes. Sistema.Testes: IntegracaoTestes. Ensaio de queda, com conferência independente de cada operação confirmada |
| CA-007 | 50 consultas/s por 5 minutos, até 5% de perda | Teste de pico |
| CA-008 | Consolidado de um comerciante não alcança o do outro | Sistema.Testes: IsolamentoTestes |
| CA-009, CA-029, CA-035 | Saldo anterior, acumulado e dia sem movimento | Consolidado.Testes: RelatorioTestes |
| CA-010 | Estorno preserva o original | Lancamentos.Testes: DominioTestes, EstornoTestes |
| CA-011, CA-034 | Data atual, passada, futura e ausente | Lancamentos.Testes: DominioTestes, RegistroTestes. ViradaDoDiaTestes, quanto à meia-noite de São Paulo |
| CA-012, CA-033 | Valor não positivo ou com precisão excessiva | Lancamentos.Testes: DominioTestes, RegistroTestes |
| CA-013 | Última atualização, sem garantia de completude | Consolidado.Testes: RelatorioTestes |
| CA-014, CA-032 | Reenvio e conflito, também simultâneos | Lancamentos.Testes: RegistroTestes. EstornoTestes, quanto ao conflito que envolve estorno |
| CA-015 | Acesso negado a quem não se identifica | Sistema.Testes: CredenciaisTestes |
| CA-016, CA-017, CA-027 | Retroativo e estornos mudam os dias seguintes | Consolidado.Testes: RelatorioTestes |
| CA-018 | Efeito em até 5 segundos | Sistema.Testes: IntegracaoTestes, sem carga. Teste de pico, com carga |
| CA-019, CA-028, CA-030 | Segundo estorno, estorno de estorno e reenvio, também simultâneos | Lancamentos.Testes: EstornoTestes |
| CA-020 | Correção no mesmo dia | Consolidado.Testes: RelatorioTestes |
| CA-021 a CA-024 | Período, dia único, vazio e inválido | Lancamentos.Testes: ConsultaTestes |
| CA-025 | Lançamento de outro comerciante | Sistema.Testes: IsolamentoTestes |
| CA-026 | Original e estorno no histórico | Lancamentos.Testes: EstornoTestes. Consolidado.Testes: RelatorioTestes, quanto aos totais |
| CA-031 | Cenário de integridade, com os números da baseline | Sistema.Testes: IntegracaoTestes |

RNF-006 e RNF-007 não têm critério na baseline. As metas do projeto para eles, 100 consultas por segundo e recuperação em 60 segundos, foram medidas no teste de pico e no ensaio de queda.

## 4. Ressalvas da revisão independente

### 4.1 Revisão da arquitetura

| Ressalva | Tratamento | Verificação |
| --- | --- | --- |
| 1. Continuidade e completude das páginas, inclusive a vazia com pendentes | [Seção 3.3](arquitetura.md#33-consolidar), `ConferenciaDaPagina` | Consolidado.Testes: ConferenciaTestes, ConsolidacaoTestes |
| 2. Reconstrução exclusiva | [Seção 6.3](arquitetura.md#63-movimento-defeituoso), geração da projeção | Consolidado.Testes: "Reconstrução exclusiva", dois testes |
| 3. Riscos da restauração do banco de origem | [Seção 6.4](arquitetura.md#64-restauração-do-banco-de-lançamentos), id do último movimento | Consolidado.Testes: "Origem restaurada". O procedimento de banco não foi ensaiado |
| 4. Situação de RF-001 e resposta idempotente | [Contrato do registro](dados-e-contratos.md#registrar), [ADR-0006](adr/0006-idempotencia-no-lancamento.md) | Lancamentos.Testes: "RF-001 com DEC-023" |
| 5. Carga conta as consultas não iniciadas e separa atraso de incorreção | [Teste de pico](testes-e-resultados.md#2-pico-do-consolidado) | O próprio medidor foi testado com [falhas provocadas](testes-e-resultados.md#6-verificação-dos-medidores) |
| 6. Isolamento e separação das credenciais | [Seção 5](arquitetura.md#5-segurança-e-isolamento) | Sistema.Testes: CredenciaisTestes, IsolamentoTestes |

### 4.2 Revisão preliminar da implementação

| Ajuste pedido | Tratamento | Verificação |
| --- | --- | --- |
| 1. Escritas não iniciadas pelo gerador | `infra/carga/pico.js` e `registro.js`: a meta compara os confirmados com os oferecidos | [Falha provocada](testes-e-resultados.md#6-verificação-dos-medidores) |
| 2. Medições de atraso interrompidas | `infra/carga/pico.js`: toda medida iniciada tem desfecho, e a meta exige todas concluídas | [Falha provocada](testes-e-resultados.md#6-verificação-dos-medidores) |
| 3. Conferência por identificador e dados | `infra/conferencia/conferir.sh` | [Adulteração provocada](testes-e-resultados.md#6-verificação-dos-medidores) e [resultado](testes-e-resultados.md#5-conferência-independente) |
| 4. Alcance das amostras de atraso | [Alcance da amostra](testes-e-resultados.md#alcance-da-amostra-de-atraso) | [Todas as medidas](resultados/medidas-50.csv) |
| 5. Reexecução na versão candidata | [Testes e resultados](testes-e-resultados.md) | Saídas em `resultados/` |
| 6. Consistência entre código e documentos | Códigos de erro e de bloqueio, critérios e testes conferidos um a um | Esta matriz, [seção 3.3 da arquitetura](arquitetura.md#33-consolidar) e [erros](dados-e-contratos.md#erros) |
