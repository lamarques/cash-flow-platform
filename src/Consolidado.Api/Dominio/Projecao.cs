namespace Consolidado.Api.Dominio;

/// <summary>
/// Até onde a projeção chegou. Geração e posição formam a licença para gravar: quem leu uma posição antes de uma
/// reconstrução tem a geração antiga e não grava mais nada.
/// </summary>
public sealed record PosicaoDaProjecao(long Geracao, long Posicao, Guid? UltimoMovimento);

/// <summary>Motivo para parar de atualizar. Repetir a leitura não resolve, e pular produziria um saldo errado (ADR-0010).</summary>
public sealed record Defeito(string Codigo, string Motivo)
{
    public const string HistoricoDivergente = "HISTORICO_DIVERGENTE";
    public const string TotalNegativo = "TOTAL_NEGATIVO";
}

public sealed record SituacaoDaConsolidacao(
    string Estado, long PosicaoProcessada, long LimiteObservado, DateTime? UltimaSincronizacao,
    double? SegundosDesdeSincronizacao, Bloqueio? Bloqueio)
{
    /// <summary>Atraso conhecido. Se a busca estiver falhando, o limite observado pode estar defasado.</summary>
    public long MovimentosPendentes => Math.Max(0, LimiteObservado - PosicaoProcessada);
}

public sealed record Bloqueio(long Posicao, string Codigo, string Motivo, DateTime Desde);
