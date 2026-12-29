using System.Globalization;
using System.Security.Claims;
using Consolidado.Api.Aplicacao;
using Consolidado.Api.Dominio;
using Plataforma.Web;

namespace Consolidado.Api.Api;

public sealed record RelatorioDiario(
    DateOnly Data, decimal SaldoAnterior, decimal TotalCreditos, decimal TotalDebitos, decimal ResultadoDoDia,
    decimal SaldoAcumulado, DateTime UltimaSincronizacao, string Aviso)
{
    // DEC-028: a data da sincronização não pode ser lida como garantia de que nada falta.
    private const string AvisoFixo = "Movimentos confirmados podem ainda não constar deste saldo.";

    public static RelatorioDiario De(SaldoDiario s) => new(s.Data, s.SaldoAnterior, s.TotalCreditos, s.TotalDebitos,
        s.ResultadoDoDia, s.SaldoAcumulado, s.UltimaSincronizacao, AvisoFixo);
}

public static class Rotas
{
    private static readonly Recusa DataInvalida = new(400, "DATA_INVALIDA", "A data deve estar no formato AAAA-MM-DD.");
    private static readonly Recusa EmConstrucao = new(503, "CONSOLIDADO_EM_CONSTRUCAO",
        "O consolidado ainda não alcançou os lançamentos confirmados. Um saldo parcial seria incorreto. Tente em instantes.");

    public static void MapConsolidado(this WebApplication app)
    {
        app.MapGet("/v1/consolidados/{data}", Relatorio).ExigirComerciante(Permissoes.ConsolidadoLer);
        app.MapGet("/interno/v1/consolidacao", (IProjecao projecao, CancellationToken cancelamento) =>
            projecao.LerSituacao(cancelamento)).ExigirCredencialTecnica(Permissoes.OperacaoLer);
    }

    private static async Task<IResult> Relatorio(
        string data, ClaimsPrincipal usuario, IProjecao projecao, HttpResponse resposta, CancellationToken cancelamento)
    {
        if (!DateOnly.TryParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia))
            return DataInvalida.ParaResposta();
        if (await projecao.LerSaldo(usuario.Comerciante(), dia, cancelamento) is { } saldo)
            return Results.Ok(RelatorioDiario.De(saldo));
        resposta.Headers.RetryAfter = "5";
        return EmConstrucao.ParaResposta();
    }
}
