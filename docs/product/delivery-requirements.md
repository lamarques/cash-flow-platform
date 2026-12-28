# Requisitos de entrega do desafio

Status: Draft. Versão 0.3, 21/12/2026.

Este catálogo trata do que a empresa avaliadora espera receber. O que o comerciante precisa está no [PRD](prd.md).

Níveis:

- **Eliminatório**: está em "Requisitos técnicos obrigatórios". O teste é descartado se a lista não for minimamente atendida (RES-004).
- **Solicitado**: pedido em outra parte do enunciado ou no e-mail.
- **Desejável**: descrito como "bem-vindo".

| ID | Requisito | Nível | Origem | Como verificar | Situação |
| --- | --- | --- | --- | --- | --- |
| ENT-001 | Desenho da solução | Eliminatório | ENU-RT | Diagrama presente no repositório e coerente com o que foi implementado. Deve mostrar o cadastro como domínio externo (DEC-009) | Existe versão exploratória, não homologada |
| ENT-002 | Solução feita em C# | Eliminatório | ENU-RT, EMAIL | Código dos dois serviços em C# | Não iniciado |
| ENT-003 | Testes | Eliminatório | ENU-RT | Testes executam com sucesso pelas instruções do README | Não iniciado |
| ENT-004 | README que explica como a aplicação funciona | Eliminatório | ENU-RT | Uma pessoa sem contexto entende o fluxo | Não iniciado |
| ENT-005 | README com instruções claras para rodar localmente | Eliminatório | ENU-RT, EMAIL | Execução em máquina limpa, só com o README | Não iniciado |
| ENT-006 | Repositório público no GitHub | Eliminatório | ENU-RT, EMAIL | O link abre sem login | Repositório público já existe na conta de Rogério. Conteúdo final pendente (QST-012) |
| ENT-007 | Toda a documentação do projeto no repositório | Eliminatório | ENU-RT, EMAIL | Conferência com o índice da documentação | Em elaboração, QST-012 |
| ENT-008 | Resposta ao e-mail com o link do repositório, até 30/12/2026 | Solicitado | EMAIL | E-mail enviado por Rogério | Não iniciado |
| ENT-009 | Registro de decisões arquiteturais, diagramas e fluxos de dados | Solicitado | ENU-OD, Documentação | Documentos aprovados no repositório | Existe versão exploratória, não homologada |
| ENT-010 | Escolha justificada de padrões arquiteturais, com trade-offs | Solicitado | ENU-OD, Padrões Arquiteturais | Cada decisão cita alternativas e custos | Existe versão exploratória, não homologada |
| ENT-011 | Definição de como os componentes se comunicam | Solicitado | ENU-OD, Integração | Protocolos e formatos documentados | Existe versão exploratória, não homologada |
| ENT-012 | Métricas e metas claras para requisitos não funcionais | Solicitado | ENU-OD, Requisitos Não-Funcionais | Cada meta tem número, forma de medir e origem: Verity ou projeto | Primeira meta do projeto em DEC-013. As demais dependem de QST-011 |
| ENT-013 | Escalabilidade, resiliência e segurança tratadas ao menos nas decisões | Solicitado | ENU-OD | RNF-005 a RNF-007 citados nas decisões | Depende de QST-010 e QST-011 |
| ENT-014 | Boas práticas, como padrões de projeto e SOLID | Desejável | ENU-RT (INC-001) | Revisão do código | Não iniciado |
| ENT-015 | Descrição do que faltou implementar e de evoluções futuras | Desejável | ENU-OB | Seção própria na documentação | Lista inicial em [evoluções futuras](prd.md#evoluções-futuras) |

O enunciado não define tipo de teste, cobertura mínima, ambiente de nuvem nem formato de apresentação.
