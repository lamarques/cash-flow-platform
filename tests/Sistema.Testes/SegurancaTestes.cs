using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Apoio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Sistema.Testes;

/// <summary>CA-015, RNF-005: quem entra em cada rota. Cada linha da matriz é uma rota, e cada coluna, um perfil.</summary>
public class CredenciaisTestes(Plataforma plataforma) : IClassFixture<Plataforma>
{
    private const string Id = "0199a000-0000-7000-8000-000000000000";

    /// <summary>Serviço, método, rota, e se comerciante, serviço e operação são aceitos.</summary>
    public static TheoryData<string, string, string, bool, bool, bool> Rotas => new()
    {
        { "lancamentos", "POST", "/v1/lancamentos", true, false, false },
        { "lancamentos", "POST", $"/v1/lancamentos/{Id}/estorno", true, false, false },
        { "lancamentos", "GET", "/v1/lancamentos?inicio=2026-12-01&fim=2026-12-01", true, false, false },
        { "lancamentos", "GET", $"/v1/lancamentos/{Id}", true, false, false },
        { "lancamentos", "GET", "/interno/v1/movimentos?depoisDe=0", false, true, false },
        { "consolidado", "GET", "/v1/consolidados/2026-12-01", true, false, false },
        { "consolidado", "GET", "/interno/v1/consolidacao", false, false, true },
    };

    private async Task<HttpStatusCode> Chamar(string servico, string metodo, string rota, string? credencial)
    {
        using var http = servico == "lancamentos" ? plataforma.Lancamentos.CreateClient() : plataforma.Consolidado.CreateClient();
        if (credencial is not null) http.Com(credencial);
        using var pedido = new HttpRequestMessage(new HttpMethod(metodo), rota);
        if (metodo == "POST") pedido.Content = JsonContent.Create(new { });
        return (await http.SendAsync(pedido)).StatusCode;
    }

    [Theory(DisplayName = "Cada perfil só entra nas próprias rotas")]
    [MemberData(nameof(Rotas))]
    public async Task Separacao_dos_perfis(string servico, string metodo, string rota, bool comerciante, bool doServico, bool operacao)
    {
        // Emitidas para os dois destinatários: a recusa tem de vir da permissão, e não só do destinatário.
        string[] todos = ["lancamentos-api", "consolidado-api"];
        var perfis = new[]
        {
            (Aceito: comerciante, Credencial: CredenciaisDeTeste.Comerciante("a")),
            (Aceito: doServico, Credencial: CredenciaisDeTeste.Emitir("movimentos:ler", null, todos)),
            (Aceito: operacao, Credencial: CredenciaisDeTeste.Emitir("operacao:ler", null, todos)),
        };
        foreach (var (aceito, credencial) in perfis)
        {
            var status = await Chamar(servico, metodo, rota, credencial);
            if (aceito) Assert.DoesNotContain(status, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
            else Assert.Equal(HttpStatusCode.Forbidden, status);
        }
    }

    [Theory(DisplayName = "CA-015: credencial ausente ou que não vale é recusada em todas as rotas")]
    [MemberData(nameof(Rotas))]
#pragma warning disable xUnit1026
    public async Task Credencial_invalida(string servico, string metodo, string rota, bool _1, bool _2, bool _3)
#pragma warning restore xUnit1026
    {
        const string tudo = "lancamentos:escrever lancamentos:ler consolidado:ler movimentos:ler operacao:ler";
        string?[] invalidas =
        [
            null,
            "isto.nao.e-um-jwt",
            CredenciaisDeTeste.Emitir(tudo, "a", validade: TimeSpan.FromSeconds(-1)), // sem tolerância de relógio
            CredenciaisDeTeste.Emitir(tudo, "a", assinaturaErrada: true),
            CredenciaisDeTeste.Emitir(tudo, "a", emissor: "http://outro/realms/cash-flow"),
            CredenciaisDeTeste.Emitir(tudo, "a", destinatarios: [servico == "lancamentos" ? "consolidado-api" : "lancamentos-api"]),
        ];
        foreach (var credencial in invalidas)
            Assert.Equal(HttpStatusCode.Unauthorized, await Chamar(servico, metodo, rota, credencial));
    }

    [Fact(DisplayName = "Permissão sozinha não basta: a rota de comerciante exige a referência, e a técnica recusa quem a tem")]
    public async Task Referencia_do_comerciante()
    {
        const string rota = "/v1/lancamentos?inicio=2026-12-01&fim=2026-12-01";
        Assert.Equal(HttpStatusCode.Forbidden, await Chamar("lancamentos", "GET", rota, CredenciaisDeTeste.Emitir("lancamentos:ler", null)));
        Assert.Equal(HttpStatusCode.Forbidden, await Chamar("lancamentos", "GET", rota, CredenciaisDeTeste.Emitir("lancamentos:ler", " ")));
        Assert.Equal(HttpStatusCode.Forbidden, await Chamar("lancamentos", "GET", "/interno/v1/movimentos?depoisDe=0",
            CredenciaisDeTeste.Emitir("movimentos:ler", "a")));
        Assert.Equal(HttpStatusCode.Forbidden, await Chamar("consolidado", "GET", "/interno/v1/consolidacao",
            CredenciaisDeTeste.Emitir("operacao:ler", "a")));
    }

    [Fact(DisplayName = "Quem só lê não registra")]
    public async Task Leitura_nao_escreve() => Assert.Equal(HttpStatusCode.Forbidden,
        await Chamar("lancamentos", "POST", "/v1/lancamentos", CredenciaisDeTeste.Emitir("lancamentos:ler", "a")));

    [Fact(DisplayName = "Toda rota declara quem pode entrar, e só a saúde é aberta")]
    public void Nenhuma_rota_esquecida()
    {
        var rotas = new[] { plataforma.Lancamentos.Services, plataforma.Consolidado.Services }
            .SelectMany(s => s.GetRequiredService<EndpointDataSource>().Endpoints).OfType<RouteEndpoint>().ToList();
        var abertas = rotas.Where(r => r.Metadata.GetMetadata<IAllowAnonymous>() is not null).Select(r => r.RoutePattern.RawText);
        Assert.Equal(["/health/live", "/health/ready"], abertas.Distinct().Order());
        // Uma rota nova precisa entrar também na matriz acima.
        Assert.Equal(Rotas.Count, rotas.Count(r => r.Metadata.GetMetadata<AuthorizationPolicy>() is not null));
        Assert.Equal(rotas.Count, Rotas.Count + 4);
    }
}

/// <summary>CA-008, CA-025, RNF-009: um comerciante não alcança nada do outro.</summary>
public class IsolamentoTestes(Plataforma plataforma) : IClassFixture<Plataforma>
{
    private const string Dia = "2026-12-01";

    [Fact(DisplayName = "CA-025: consulta, período, cursor e estorno não alcançam o lançamento de outro comerciante")]
    public async Task Lancamentos()
    {
        var (a, b) = (plataforma.NovoComerciante(), plataforma.NovoComerciante());
        var deA = await a.Registrar("CREDITO", 100, Dia);
        await a.Registrar("CREDITO", 100, Dia);
        var deB = await b.Registrar("DEBITO", 7, Dia);

        Assert.Equal(deB, Assert.Single(await b.Historico(Dia, Dia)).GetProperty("id").GetGuid());

        // Alheio e inexistente têm respostas iguais: a existência também não é revelada.
        var inexistente = Guid.CreateVersion7();
        foreach (var (metodo, sufixo) in new[] { (HttpMethod.Get, ""), (HttpMethod.Post, "/estorno") })
        {
            var alheio = await b.Enviar(metodo, $"/v1/lancamentos/{deA}{sufixo}");
            Assert.Equal(HttpStatusCode.NotFound, alheio.StatusCode);
            Assert.Equal(await SemCorrelacao(await b.Enviar(metodo, $"/v1/lancamentos/{inexistente}{sufixo}")), await SemCorrelacao(alheio));
        }

        var paginaDeA = JsonDocument.Parse(await (await a.Enviar(HttpMethod.Get, $"/v1/lancamentos?inicio={Dia}&fim={Dia}&limite=1")).Content.ReadAsStringAsync());
        var cursorDeA = paginaDeA.RootElement.GetProperty("proximoCursor").GetString();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await b.Enviar(HttpMethod.Get, $"/v1/lancamentos?inicio={Dia}&fim={Dia}&cursor={cursorDeA}")).StatusCode);

        Assert.All(await a.Historico(Dia, Dia), i => Assert.Equal("ATIVO", i.GetProperty("situacao").GetString()));
    }

    [Fact(DisplayName = "CA-008: o saldo de cada um só tem os próprios lançamentos, e o pedido não escolhe o comerciante")]
    public async Task Consolidado()
    {
        var (a, b) = (plataforma.NovoComerciante(), plataforma.NovoComerciante());
        await a.Registrar("CREDITO", 100, Dia);
        await b.Registrar("DEBITO", 7, Dia);
        await plataforma.EsperarConsolidacao();
        Assert.Equal([0, 100, 0, 100, 100], await a.Saldo(Dia));
        Assert.Equal([0, 0, 7, -7, -7], await b.Saldo(Dia));

        // Tentativas de indicar outro comerciante por consulta e por cabeçalho são ignoradas.
        using var http = plataforma.Consolidado.CreateClient().Com(CredenciaisDeTeste.Comerciante(b.Id));
        http.DefaultRequestHeaders.Add("comerciante_id", a.Id);
        var resposta = await http.GetStringAsync($"/v1/consolidados/{Dia}?comerciante_id={a.Id}&comercianteId={a.Id}");
        Assert.Contains("\"totalCreditos\":0.00,\"totalDebitos\":7.00", resposta);
    }

    private static async Task<string> SemCorrelacao(HttpResponseMessage resposta) =>
        Regex.Replace(await resposta.Content.ReadAsStringAsync(), "\"traceId\":\"[^\"]*\"", "");
}
