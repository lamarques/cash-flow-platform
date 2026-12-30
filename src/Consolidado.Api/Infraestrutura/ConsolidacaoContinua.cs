using Consolidado.Api.Aplicacao;

namespace Consolidado.Api.Infraestrutura;

/// <summary>Repete o ciclo. Só decide quando tentar de novo. O que fazer está no <see cref="Consolidador"/>.</summary>
public sealed class ConsolidacaoContinua(Consolidador consolidador, ILogger<ConsolidacaoContinua> log) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EsperaMaximaAposFalha = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan EsperaBloqueada = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken parada)
    {
        var falhasSeguidas = 0;
        while (!parada.IsCancellationRequested)
        {
            TimeSpan espera;
            try
            {
                espera = await consolidador.ExecutarCiclo(parada) switch
                {
                    ResultadoDoCiclo.HaMais or ResultadoDoCiclo.PosicaoMudou => TimeSpan.Zero,
                    ResultadoDoCiclo.Bloqueada => EsperaBloqueada,
                    _ => Intervalo,
                };
                falhasSeguidas = 0;
            }
            catch (OperationCanceledException) when (parada.IsCancellationRequested)
            {
                return;
            }
            catch (Exception falha)
            {
                // Rede, banco ou provedor fora do ar. Nada foi gravado, e a próxima tentativa parte da mesma posição.
                espera = EsperaAposFalha(++falhasSeguidas);
                log.LogWarning(falha, "Consolidação não avançou. Nova tentativa em {Segundos} s", espera.TotalSeconds);
            }
            if (espera > TimeSpan.Zero) await Task.Delay(espera, parada).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>1, 2, 4 e 5 segundos. O teto é baixo porque ele também limita a demora para voltar depois da falha.</summary>
    private static TimeSpan EsperaAposFalha(int falhasSeguidas) => TimeSpan.FromSeconds(
        Math.Min(EsperaMaximaAposFalha.TotalSeconds, Math.Pow(2, Math.Min(falhasSeguidas, 10) - 1)));
}
