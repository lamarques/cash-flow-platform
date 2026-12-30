using System.Buffers.Text;
using System.Globalization;
using System.Security.Claims;
using Lancamentos.Api.Aplicacao;
using Lancamentos.Api.Dominio;
using Microsoft.AspNetCore.Mvc;
using Plataforma.Web;

namespace Lancamentos.Api.Api;

public static class Rotas
{
    private const int LimiteDeMovimentos = 500;

    public static void MapLancamentos(this WebApplication app)
    {
        app.MapPost("/v1/lancamentos", Registrar).ExigirComerciante(Permissoes.LancamentosEscrever);
        app.MapPost("/v1/lancamentos/{id:guid}/estorno", Estornar).ExigirComerciante(Permissoes.LancamentosEscrever);
        app.MapGet("/v1/lancamentos", Listar).ExigirComerciante(Permissoes.LancamentosLer);
        app.MapGet("/v1/lancamentos/{id:guid}", Obter).ExigirComerciante(Permissoes.LancamentosLer);
        app.MapGet("/interno/v1/movimentos", LerMovimentos).ExigirCredencialTecnica(Permissoes.MovimentosLer);
    }

    private static async Task<IResult> Registrar(
        CorpoDoLancamento corpo, [FromHeader(Name = "Idempotency-Key")] string? chave,
        ClaimsPrincipal usuario, HttpResponse resposta, RegistroDeLancamentos registro) =>
        ChaveValida(chave)
            ? Responder(resposta, await registro.Registrar(usuario.Comerciante(), chave!, corpo.ParaPedido()))
            : Recusas.ChaveAusente.ParaResposta();

    private static async Task<IResult> Estornar(
        Guid id, [FromHeader(Name = "Idempotency-Key")] string? chave,
        ClaimsPrincipal usuario, HttpResponse resposta, RegistroDeLancamentos registro) =>
        ChaveValida(chave)
            ? Responder(resposta, await registro.Estornar(usuario.Comerciante(), chave!, id))
            : Recusas.ChaveAusente.ParaResposta();

    private static bool ChaveValida(string? chave) => !string.IsNullOrWhiteSpace(chave) && chave.Length <= 100;

    private static IResult Responder(HttpResponse resposta, ResultadoDoRegistro resultado)
    {
        if (resultado.Recusa is { } recusa) return recusa.ParaResposta();
        // Corpo e código são os da operação original. Só este cabeçalho informa que houve reenvio.
        if (resultado.Repetido) resposta.Headers["Idempotency-Replayed"] = "true";
        var lancamento = LancamentoRegistrado.De(resultado.Lancamento!);
        return Results.Created($"/v1/lancamentos/{lancamento.Id}", lancamento);
    }

    private static async Task<IResult> Obter(Guid id, ClaimsPrincipal usuario, IRazao razao) =>
        // Inexistente e de outro comerciante recebem a mesma resposta (CA-025).
        await razao.Buscar(usuario.Comerciante(), id) is { } achado
            ? Results.Ok(LancamentoConsultado.De(achado))
            : Recusas.NaoEncontrado.ParaResposta();

    private static async Task<IResult> Listar(
        string? inicio, string? fim, string? limite, string? cursor,
        ClaimsPrincipal usuario, IRazao razao, CancellationToken cancelamento)
    {
        if (!LerData(inicio, out var de) || !LerData(fim, out var ate) || de > ate)
            return Recusas.PeriodoInvalido.ParaResposta();

        var tamanho = 50;
        if (limite is not null && (!int.TryParse(limite, NumberStyles.None, CultureInfo.InvariantCulture, out tamanho)
                                   || tamanho is < 1 or > 200))
            return Recusas.PaginacaoInvalida.ParaResposta();

        Guid? depoisDe = null;
        if (cursor is not null)
        {
            depoisDe = Cursor.Ler(cursor);
            if (depoisDe is null || await razao.Buscar(usuario.Comerciante(), depoisDe.Value) is null)
                return Recusas.PaginacaoInvalida.ParaResposta();
        }

        // Um item a mais revela se há outra página.
        var itens = await razao.Listar(usuario.Comerciante(), de, ate, tamanho + 1, depoisDe, cancelamento);
        var pagina = itens.Take(tamanho).ToList();
        return Results.Ok(new PaginaDeLancamentos(
            [.. pagina.Select(LancamentoConsultado.De)],
            itens.Count > tamanho ? Cursor.Escrever(pagina[^1].Lancamento.Id) : null));
    }

    private static async Task<IResult> LerMovimentos(
        long depoisDe, ILeituraDeMovimentos leitura, CancellationToken cancelamento, int limite = LimiteDeMovimentos) =>
        depoisDe < 0 || limite is < 1 or > LimiteDeMovimentos
            ? new Recusa(400, "PEDIDO_INVALIDO", "Informe depoisDe a partir de 0 e limite de 1 a 500.").ParaResposta()
            : Results.Ok(PaginaDeIntegracao.De(await leitura.Ler(depoisDe, limite, cancelamento)));

    private static bool LerData(string? texto, out DateOnly data) =>
        DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out data);

    /// <summary>
    /// O cursor leva o id do último item, e não a sequência. A sequência é global e revelaria a um comerciante o
    /// volume de registros dos outros.
    /// </summary>
    private static class Cursor
    {
        public static string Escrever(Guid id) => Base64Url.EncodeToString(id.ToByteArray());

        public static Guid? Ler(string texto) =>
            Base64Url.IsValid(texto, out var tamanho) && tamanho == 16 ? new Guid(Base64Url.DecodeFromChars(texto)) : null;
    }
}
