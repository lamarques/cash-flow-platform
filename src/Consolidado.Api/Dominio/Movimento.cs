namespace Consolidado.Api.Dominio;

public enum TipoMovimento { CREDITO, DEBITO }

/// <summary>Um movimento já conferido. Só existe depois de passar por <see cref="ConferenciaDaPagina"/>.</summary>
public sealed record Movimento(
    long Sequencia, Guid Id, string ComercianteId, TipoMovimento Tipo, decimal Valor, DateOnly DataEfetiva, bool EhEstorno);

/// <summary>Quanto os totais de um dia mudam.</summary>
public sealed record EfeitoNoDia(string ComercianteId, DateOnly Dia, decimal Creditos, decimal Debitos)
{
    /// <summary>
    /// O lançamento soma no total do seu tipo. O estorno tem o tipo oposto ao do original, e retira o valor do total
    /// em que o original entrou. Ele nunca soma no lado oposto (RN-018).
    /// </summary>
    public static EfeitoNoDia De(Movimento m) => (m.Tipo, m.EhEstorno) switch
    {
        (TipoMovimento.CREDITO, false) => new(m.ComercianteId, m.DataEfetiva, m.Valor, 0),
        (TipoMovimento.DEBITO, false) => new(m.ComercianteId, m.DataEfetiva, 0, m.Valor),
        (TipoMovimento.DEBITO, true) => new(m.ComercianteId, m.DataEfetiva, -m.Valor, 0),
        (TipoMovimento.CREDITO, true) => new(m.ComercianteId, m.DataEfetiva, 0, -m.Valor),
        _ => throw new ArgumentOutOfRangeException(nameof(m)),
    };

    /// <summary>Junta os efeitos de uma página, uma linha por comerciante e dia.</summary>
    public static IReadOnlyList<EfeitoNoDia> Somar(IEnumerable<Movimento> movimentos) =>
        [.. movimentos.Select(De).GroupBy(e => (e.ComercianteId, e.Dia))
            .Select(g => new EfeitoNoDia(g.Key.ComercianteId, g.Key.Dia, g.Sum(e => e.Creditos), g.Sum(e => e.Debitos)))];
}
