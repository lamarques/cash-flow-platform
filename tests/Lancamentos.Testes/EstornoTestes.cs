using System.Net;

namespace Lancamentos.Testes;

public class EstornoTestes(ServicoDeLancamentos servico) : IClassFixture<ServicoDeLancamentos>
{
    [Fact(DisplayName = "CA-010, CA-026: o estorno referencia o original, que muda só de situação")]
    public async Task Estorna()
    {
        var comerciante = servico.NovoComerciante();
        var original = await comerciante.RegistrarComSucesso("CREDITO", 50m, "2026-12-01");
        var antes = (await comerciante.Historico())[0];

        var estorno = await comerciante.Estornar(original);
        Assert.Equal(HttpStatusCode.Created, estorno.Status);
        Assert.Equal("LANCAMENTO_DE_ESTORNO", estorno.Json.GetProperty("situacao").GetString());

        var historico = await comerciante.Historico();
        Assert.Equal(2, historico.Length);
        var (o, e) = (historico[0], historico[1]);
        Assert.Equal(("ESTORNADO", estorno.Id), (o.GetProperty("situacao").GetString(), o.GetProperty("estornadoPor").GetGuid()));
        Assert.Equal(("LANCAMENTO_DE_ESTORNO", original), (e.GetProperty("situacao").GetString(), e.GetProperty("estornoDe").GetGuid()));
        Assert.Equal(("DEBITO", 50m, "2026-12-01"),
            (e.GetProperty("tipo").GetString(), e.GetProperty("valor").GetDecimal(), e.GetProperty("dataEfetiva").GetString()));
        Assert.NotEqual(o.GetProperty("registradoEm").GetString(), e.GetProperty("registradoEm").GetString());
        foreach (var campo in new[] { "id", "tipo", "valor", "dataEfetiva", "descricao", "registradoEm" })
            Assert.Equal(antes.GetProperty(campo).GetRawText(), o.GetProperty(campo).GetRawText());
    }

    [Fact(DisplayName = "CA-019, CA-028, CA-030, CA-032: repetição, segundo estorno, estorno de estorno e conflito")]
    public async Task Recusas()
    {
        var comerciante = servico.NovoComerciante();
        var original = await comerciante.RegistrarComSucesso("DEBITO", 50m);
        var outro = await comerciante.RegistrarComSucesso("DEBITO", 50m);
        var estorno = await comerciante.Estornar(original, "e1");

        var reenvio = await comerciante.Estornar(original, "e1");
        Assert.Equal((HttpStatusCode.Created, estorno.Texto, true), (reenvio.Status, reenvio.Texto, reenvio.Repetida));

        Assert.Equal("LANCAMENTO_JA_ESTORNADO", (await comerciante.Estornar(original, "e2")).Codigo);
        Assert.Equal("ESTORNO_NAO_PODE_SER_ESTORNADO", (await comerciante.Estornar(estorno.Id)).Codigo);
        Assert.Equal("CONFLITO_DE_OPERACAO", (await comerciante.Estornar(outro, "e1")).Codigo);
        Assert.Equal("CONFLITO_DE_OPERACAO", (await comerciante.Registrar("""{"tipo":"CREDITO","valor":50}""", "e1")).Codigo);
        Assert.Equal((HttpStatusCode.NotFound, "LANCAMENTO_NAO_ENCONTRADO"),
            (await comerciante.Estornar(Guid.NewGuid())) is var r ? (r.Status, r.Codigo) : default);
        Assert.Equal(3, (await comerciante.Historico()).Length);
    }

    [Fact(DisplayName = "CA-019: de vinte estornos distintos e simultâneos, só um é confirmado")]
    public async Task Estornos_simultaneos()
    {
        var comerciante = servico.NovoComerciante();
        var original = await comerciante.RegistrarComSucesso("CREDITO", 50m);
        var respostas = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => comerciante.Estornar(original)));
        Assert.Single(respostas, r => r.Status == HttpStatusCode.Created);
        Assert.Equal(19, respostas.Count(r => r.Codigo == "LANCAMENTO_JA_ESTORNADO"));
        Assert.Equal(2, (await comerciante.Historico()).Length);
    }

    [Fact(DisplayName = "CA-030: vinte reenvios simultâneos do mesmo estorno recebem a mesma resposta")]
    public async Task Reenvios_simultaneos()
    {
        var comerciante = servico.NovoComerciante();
        var original = await comerciante.RegistrarComSucesso("CREDITO", 50m);
        var respostas = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => comerciante.Estornar(original, "e1")));
        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.Created, r.Status));
        Assert.Single(respostas.Select(r => r.Texto).Distinct());
    }
}
