using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Apoio;
using Lancamentos.Api.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Plataforma.Web;

namespace Sistema.Testes;

/// <summary>Swagger UI: desligado por padrão e, quando ligado, sem abrir nenhuma API nem descrever o que não existe.</summary>
public class SwaggerTestes(Plataforma plataforma) : IClassFixture<Plataforma>
{
    private static readonly string[] Enderecos = ["/swagger", "/swagger/index.html", "/swagger/openapi.json", "/swagger/swagger-ui-bundle.js"];

    private HttpClient Cliente(string servico, bool ligado) => servico == "lancamentos"
        ? Criar(plataforma.Lancamentos, ligado) : Criar(plataforma.Consolidado, ligado);

    private static HttpClient Criar<T>(WebApplicationFactory<T> fabrica, bool ligado) where T : class =>
        (ligado ? fabrica.WithWebHostBuilder(b => b.UseSetting("Demonstracao:Swagger", "true")) : fabrica).CreateClient();

    private async Task<JsonElement> Especificacao(string servico)
    {
        using var http = Cliente(servico, ligado: true);
        return JsonDocument.Parse(await http.GetStringAsync("/swagger/openapi.json", TestContext.Current.CancellationToken)).RootElement;
    }

    [Theory(DisplayName = "Desligado por padrão: /swagger responde como um endereço desconhecido")]
    [InlineData("lancamentos")]
    [InlineData("consolidado")]
    public async Task Desligado(string servico)
    {
        using var anonimo = Cliente(servico, ligado: false);
        using var comerciante = Cliente(servico, ligado: false).Com(CredenciaisDeTeste.Comerciante("a"));
        foreach (var endereco in Enderecos.Append("/endereco-desconhecido"))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(endereco, TestContext.Current.CancellationToken)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await comerciante.GetAsync(endereco, TestContext.Current.CancellationToken)).StatusCode);
        }
    }

    [Theory(DisplayName = "Ligado: a página abre sem credencial, e as APIs continuam exigindo uma")]
    [InlineData("lancamentos", "/v1/lancamentos?inicio=2026-12-01&fim=2026-12-01", "/interno/v1/movimentos?depoisDe=0")]
    [InlineData("consolidado", "/v1/consolidados/2026-12-01", "/interno/v1/consolidacao")]
    public async Task Ligado(string servico, string rota, string interna)
    {
        using var http = Cliente(servico, ligado: true);
        foreach (var endereco in Enderecos)
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(endereco, TestContext.Current.CancellationToken)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(rota, TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(interna, TestContext.Current.CancellationToken)).StatusCode);
        http.Com(CredenciaisDeTeste.Comerciante("a"));
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync(interna, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Theory(DisplayName = "A especificação tem todas as rotas do comerciante, protegidas, e nenhuma interna")]
    [InlineData("lancamentos")]
    [InlineData("consolidado")]
    public async Task Rotas(string servico)
    {
        var servicos = servico == "lancamentos" ? plataforma.Lancamentos.Services : plataforma.Consolidado.Services;
        var reais = servicos.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(r => r.RoutePattern.RawText!.StartsWith("/v1/"))
            .SelectMany(r => r.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(m => $"{m} {Regex.Replace(r.RoutePattern.RawText!, ":[a-z]+}", "}")}"));

        var especificacao = await Especificacao(servico);
        var descritas = especificacao.GetProperty("paths").EnumerateObject().SelectMany(p => p.Value.EnumerateObject()
            .Select(m => $"{m.Name.ToUpperInvariant()} {p.Name}")).ToList();
        Assert.Equal(reais.Order(), descritas.Order());

        // A exigência de credencial é geral, e nenhuma operação a dispensa.
        Assert.True(especificacao.GetProperty("security")[0].TryGetProperty("comerciante", out _));
        Assert.All(especificacao.GetProperty("paths").EnumerateObject().SelectMany(p => p.Value.EnumerateObject()),
            m => Assert.False(m.Value.TryGetProperty("security", out _)));
        Assert.DoesNotMatch("(?i)interno/|segredo|client_secret|eyJ[A-Za-z0-9]", especificacao.GetRawText());
    }

    [Fact(DisplayName = "Os campos e os códigos de erro descritos são os do contrato real")]
    public async Task Contratos()
    {
        var (lancamentos, consolidado) = (await Especificacao("lancamentos"), await Especificacao("consolidado"));
        foreach (var (especificacao, nome, tipo) in new[]
                 {
                     (lancamentos, "PedidoDeLancamento", typeof(CorpoDoLancamento)),
                     (lancamentos, "LancamentoRegistrado", typeof(LancamentoRegistrado)),
                     (lancamentos, "LancamentoConsultado", typeof(LancamentoConsultado)),
                     (lancamentos, "PaginaDeLancamentos", typeof(PaginaDeLancamentos)),
                     (consolidado, "RelatorioDiario", typeof(Consolidado.Api.Api.RelatorioDiario)),
                 })
            Assert.Equal(
                tipo.GetProperties().Select(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name)).Order(),
                especificacao.GetProperty("components").GetProperty("schemas").GetProperty(nome).GetProperty("properties")
                    .EnumerateObject().Select(p => p.Name).Order());

        var recusas = typeof(Lancamentos.Api.Dominio.Recusas).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(c => ((Recusa)c.GetValue(null)!).Codigo).Distinct();
        Assert.All(recusas, codigo => Assert.Contains($"\"{codigo}\"", lancamentos.GetRawText()));
        Assert.All(["DATA_INVALIDA", "CONSOLIDADO_EM_CONSTRUCAO"], codigo => Assert.Contains($"\"{codigo}\"", consolidado.GetRawText()));
    }
}
