namespace Consolidado.Api.Dominio;

/// <summary>O relatório de RF-002. Só três parcelas são lidas. As outras são calculadas, e por isso sempre conferem.</summary>
public sealed record SaldoDiario(
    DateOnly Data, decimal SaldoAnterior, decimal TotalCreditos, decimal TotalDebitos, DateTime UltimaSincronizacao)
{
    public decimal ResultadoDoDia => TotalCreditos - TotalDebitos;
    public decimal SaldoAcumulado => SaldoAnterior + ResultadoDoDia;
}
