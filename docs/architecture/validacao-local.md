# Validação local pelo responsável

Rogério Lamarques, responsável pelo projeto, repetiu a inicialização, os testes automatizados, o pico de carga e o ensaio de queda na própria máquina, em 29/12/2026.

**Versão testada:** commit `dd4d3db`. Desde `ea1bd93`, versão das medições em [testes e resultados](testes-e-resultados.md), só a documentação havia mudado. Portanto, as duas execuções usaram o mesmo código e os mesmos roteiros.

**Origem dos números.** Os valores da coluna "Validação local" foram informados pelo responsável a partir da execução dele. A coluna "Medição anterior" repete, para comparação, os de [testes e resultados](testes-e-resultados.md), obtidos em outro ambiente durante a implementação. Um conjunto não substitui o outro.

**Versão posterior:** o Swagger UI foi acrescentado depois desta validação, no commit `f9b9f8e`. Ela não cobre essa versão, cujas medições estão em [testes e resultados](testes-e-resultados.md#8-repetição-na-versão-com-swagger-ui).

## 1. Ambiente e testes automatizados

| Verificação | Validação local |
| --- | --- |
| Docker Compose | Cinco contêineres saudáveis |
| Testes automatizados | 140 aprovados, 0 falhas, 0 ignorados |

## 2. Pico do consolidado

50 consultas e 10 escritas por segundo, por 300 segundos.

| Medida | Validação local | Medição anterior | Meta |
| --- | --- | --- | --- |
| Consultas oferecidas e atendidas | 15.001 de 15.001, **0 perdas** | 15.000 de 15.000 | Perda até 5% (Verity) |
| Saldos incorretos detectados | **0** | 0 | 0 |
| Escritas oferecidas e confirmadas | 3.001 de 3.001 | 3.001 de 3.001 | Todas |
| Tempo de consulta | p95 2,6 ms, p99 3,1 ms, **máximo 1.598,7 ms** | p95 2,6 ms, p99 3,7 ms, máximo 14,6 ms | p95 até 300 ms (projeto) |
| Tempo de registro | p95 6,5 ms, p99 7,5 ms, máximo 23,5 ms | p95 4,6 ms, p99 6,3 ms, máximo 40,6 ms | p95 até 500 ms (projeto) |
| Medidas de atraso concluídas | 272 | 285 | No mínimo 50 (projeto) |
| Atraso de consolidação | mediana 528 ms, p95 1.003 ms, **máximo 2.543 ms** | mediana 495 ms, p95 991 ms, máximo 1.056 ms | Até 5.000 ms em todas as medidas (projeto) |

## 3. Queda e recuperação

Consolidado e seu banco indisponíveis por 600 segundos, com 10 iterações por segundo em Lançamentos.

| Medida | Validação local | Medição anterior | Meta |
| --- | --- | --- | --- |
| Operações durante a queda | 6.601 de 6.601 certas, **sem falhas**, p95 5,7 ms | 6.600 de 6.600 certas, p95 4,5 ms | Nenhuma falha |
| Movimentos consolidados na volta | 6.077 | 6.074 | |
| Tempo de recuperação, com escritas concorrentes | **8.158 ms** após o comando de retorno | 4.995 ms | Até 60 segundos (projeto) |
| Operações durante o retorno | 331 de 331 certas, p95 5,9 ms | 331 de 331 certas, p95 4,6 ms | Nenhuma falha |

## 4. Conferência independente

| Verificação | Depois do pico | Depois da queda |
| --- | --- | --- |
| Lançamentos distintos | 3.573 | 9.875 |
| Estornos | 120 | 750 |
| Dias com movimento | 152 | 152 |
| Diferenças ou lacunas | **Nenhuma** | **Nenhuma** |

Depois da queda, a conferência não encontrou lançamento ausente, divergente ou sem confirmação. Créditos, débitos, resultado e saldo acumulado coincidiram. Os números se acumulam, porque os dois testes usaram os mesmos bancos.

## 5. Alcance e limitações

- **Ambientes locais.** As duas execuções ocorreram em ambientes locais, com serviços, bancos, identidade e gerador de carga juntos. Não garantem o comportamento em produção.
- **O atraso é uma amostra.** As 272 medidas são de um só comerciante, com uma operação por vez. O atraso das outras 3.001 escritas do pico não foi medido uma a uma. Vale o [alcance já declarado](testes-e-resultados.md#alcance-da-amostra-de-atraso).
- **Latência máxima.** Uma consulta levou até 1.598,7 ms, muito acima do p99 e perto do tempo de espera de 2 segundos, a partir do qual contaria como perdida. A causa não foi investigada. A meta é sobre o p95, e nenhuma consulta foi perdida.
- **Maior atraso.** Os 2.543 ms também ficaram bem acima do p95, dentro da meta de 5 segundos. A causa não foi investigada, e a relação com a consulta mais lenta não foi verificada.
- **Uma execução.** Cada ensaio foi informado uma vez. As características da máquina e as saídas completas não fazem parte deste registro.
- **Não informado nesta validação:** o teste de crescimento, a 100 consultas por segundo.
- As demais limitações de [testes e resultados](testes-e-resultados.md#7-o-que-não-foi-verificado) continuam valendo.

## 6. Situação da revisão

A revisão independente da implementação foi **favorável**. Na data deste ensaio, a homologação formal ainda estava pendente. Em 30/12/2026, Rogério Lamarques aprovou a solução para entrega e autorizou o merge, conforme o [registro de homologação manual](validacao-manual.md). Este registro é evidência para essa decisão, e não a substitui.
