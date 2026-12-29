using Consolidado.Api.Dominio;

namespace Consolidado.Api.Aplicacao;

public interface IFonteDeMovimentos
{
    /// <summary>
    /// Busca a próxima página. Falha passageira (rede, tempo esgotado, erro do servidor) é uma exceção.
    /// Resposta que não pode ser lida é <see cref="RespostaIlegivelException"/>.
    /// </summary>
    Task<PaginaRecebida> Buscar(long depoisDe, int limite, CancellationToken cancelamento);
}

public sealed class RespostaIlegivelException(string motivo, Exception? causa = null) : Exception(motivo, causa);

/// <param name="Sincronizacao">Momento da leitura, se ela alcançou o limite seguro.</param>
public sealed record Avanco(
    PosicaoDaProjecao De, IReadOnlyList<Movimento> Movimentos, long? LimiteObservado, DateTime? Sincronizacao, Defeito? Defeito);

public enum ResultadoDoAvanco { Gravado, PosicaoMudou, TotalFicariaNegativo }

public enum ResultadoDaReconstrucao { Iniciada, RecusadaPorHistoricoDivergente }

public interface IProjecao
{
    Task<PosicaoDaProjecao> LerPosicao(CancellationToken cancelamento);

    /// <summary>Posição e totais mudam juntos, em uma transação, e só se a projeção ainda estiver em <c>De</c>.</summary>
    Task<ResultadoDoAvanco> Avancar(Avanco avanco, CancellationToken cancelamento);

    /// <summary>Apaga os totais, volta a posição ao início e muda a geração, em uma transação.</summary>
    Task<ResultadoDaReconstrucao> Reconstruir(bool aceitarPerdaDaOrigem);

    /// <summary>Nulo enquanto a primeira sincronização, ou a de uma reconstrução, não terminar.</summary>
    Task<SaldoDiario?> LerSaldo(string comercianteId, DateOnly data, CancellationToken cancelamento);

    Task<SituacaoDaConsolidacao> LerSituacao(CancellationToken cancelamento);
}
