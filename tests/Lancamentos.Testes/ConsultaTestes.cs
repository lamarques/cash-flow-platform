using System.Net;

namespace Lancamentos.Testes;

public class ConsultaTestes(ServicoDeLancamentos servico) : IClassFixture<ServicoDeLancamentos>
{
    [Fact(DisplayName = "CA-021, CA-022, CA-023: período inclusivo, um dia e período vazio")]
    public async Task Periodos()
    {
        var comerciante = servico.NovoComerciante();
        foreach (var dia in new[] { "2026-11-30", "2026-12-01", "2026-12-02", "2026-12-03", "2026-12-01" })
            await comerciante.RegistrarComSucesso("CREDITO", 10m, dia);

        static string?[] Datas(System.Text.Json.JsonElement[] itens) =>
            [.. itens.Select(i => i.GetProperty("dataEfetiva").GetString())];

        Assert.Equal(["2026-12-01", "2026-12-01", "2026-12-02"], Datas(await comerciante.Historico("2026-12-01", "2026-12-02")));
        Assert.Equal(["2026-12-01", "2026-12-01"], Datas(await comerciante.Historico("2026-12-01", "2026-12-01")));
        Assert.Empty(await comerciante.Historico("2020-01-01", "2020-12-31"));
    }

    [Theory(DisplayName = "CA-024: período ou paginação inválidos são recusados com o motivo")]
    [InlineData("inicio=2026-12-02&fim=2026-12-01", "PERIODO_INVALIDO")]
    [InlineData("inicio=2026-12-02", "PERIODO_INVALIDO")]
    [InlineData("inicio=02/12/2026&fim=2026-12-05", "PERIODO_INVALIDO")]
    [InlineData("inicio=2026-12-01&fim=2026-12-01&limite=0", "PEDIDO_INVALIDO")]
    [InlineData("inicio=2026-12-01&fim=2026-12-01&limite=201", "PEDIDO_INVALIDO")]
    [InlineData("inicio=2026-12-01&fim=2026-12-01&cursor=abc", "PEDIDO_INVALIDO")]
    [InlineData("inicio=2026-12-01&fim=2026-12-01&cursor=AAAAAAAAAAAAAAAAAAAAAA", "PEDIDO_INVALIDO")]
    public async Task Recusas(string consulta, string codigo)
    {
        var resposta = await servico.NovoComerciante().Consultar($"/v1/lancamentos?{consulta}");
        Assert.Equal((HttpStatusCode.BadRequest, codigo), (resposta.Status, resposta.Codigo));
    }

    [Fact(DisplayName = "RF-006: as páginas cobrem o período sem repetir nem pular, mesmo com registros no meio")]
    public async Task Paginacao()
    {
        var comerciante = servico.NovoComerciante();
        var ids = new List<Guid>();
        for (var i = 0; i < 7; i++) ids.Add(await comerciante.RegistrarComSucesso("CREDITO", 1m + i, "2026-12-01"));

        var lidos = new List<Guid>();
        string? cursor = null;
        do
        {
            var pagina = (await comerciante.Consultar(
                $"/v1/lancamentos?inicio=2026-12-01&fim=2026-12-01&limite=3{(cursor is null ? "" : $"&cursor={cursor}")}")).Json;
            lidos.AddRange(pagina.GetProperty("itens").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()));
            cursor = pagina.GetProperty("proximoCursor").GetString();
            if (ids.Count == 7) ids.Add(await comerciante.RegistrarComSucesso("CREDITO", 9m, "2026-12-01"));
        } while (cursor is not null);
        Assert.Equal(ids, lidos);
    }
}
