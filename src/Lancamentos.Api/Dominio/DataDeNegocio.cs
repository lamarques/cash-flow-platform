namespace Lancamentos.Api.Dominio;

/// <summary>A data atual é a de America/Sao_Paulo, qualquer que seja o fuso do servidor (DEC-021).</summary>
public sealed class DataDeNegocio(TimeProvider relogio)
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public DateOnly Hoje() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), Fuso).DateTime);
}
