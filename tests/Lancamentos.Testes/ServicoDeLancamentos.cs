using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Apoio;
using Lancamentos.Api.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Lancamentos.Testes;

/// <summary>O serviço completo sobre um PostgreSQL real, com o usuário restrito.</summary>
public sealed class ServicoDeLancamentos : WebApplicationFactory<Lancamento>, IAsyncLifetime
{
    public BancoDeTeste Banco { get; private set; } = null!;

    /// <summary>Meio-dia em São Paulo.</summary>
    internal RelogioFixo Relogio { get; } = new("2026-12-29T15:00:00Z");

    public async ValueTask InitializeAsync() => Banco = await BancoDeTeste.DeLancamentos();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigurarParaTeste(Banco);
        builder.ConfigureTestServices(s =>
        {
            s.UsarChaveDeTeste();
            s.AddSingleton<TimeProvider>(Relogio);
        });
    }

    /// <summary>Um comerciante novo, para que um teste não veja dados de outro.</summary>
    public Comerciante NovoComerciante() => new(this, $"comerciante-{Guid.NewGuid():N}");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Banco.DisposeAsync();
    }
}

public sealed class Comerciante(ServicoDeLancamentos servico, string id)
{
    public string Id => id;
    public HttpClient Http { get; } = servico.CreateClient().Com(CredenciaisDeTeste.Comerciante(id));

    public Task<Resposta> Registrar(object corpo, string? chave = null) =>
        Registrar(JsonSerializer.Serialize(corpo), chave);

    public Task<Resposta> Registrar(string json, string? chave = null) =>
        Enviar("/v1/lancamentos", new StringContent(json, Encoding.UTF8, "application/json"), chave);

    public Task<Resposta> Estornar(Guid original, string? chave = null) =>
        Enviar($"/v1/lancamentos/{original}/estorno", null, chave);

    public async Task<Guid> RegistrarComSucesso(string tipo, decimal valor, string? data = null)
    {
        var resposta = await Registrar(new { tipo, valor, dataEfetiva = data });
        Assert.Equal(HttpStatusCode.Created, resposta.Status);
        return resposta.Id;
    }

    public async Task<Resposta> Consultar(string caminho) => await Resposta.De(await Http.GetAsync(caminho));

    public async Task<JsonElement[]> Historico(string inicio = "2000-01-01", string fim = "2026-12-31") =>
        [.. (await Consultar($"/v1/lancamentos?inicio={inicio}&fim={fim}&limite=200")).Json.GetProperty("itens").EnumerateArray()];

    private async Task<Resposta> Enviar(string caminho, HttpContent? corpo, string? chave)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Post, caminho) { Content = corpo };
        pedido.Headers.Add("Idempotency-Key", chave ?? Guid.NewGuid().ToString());
        return await Resposta.De(await Http.SendAsync(pedido));
    }
}

public sealed record Resposta(HttpStatusCode Status, string Texto, bool Repetida)
{
    public JsonElement Json => JsonDocument.Parse(Texto).RootElement;
    public Guid Id => Json.GetProperty("id").GetGuid();
    public string? Codigo => Json.TryGetProperty("codigo", out var c) ? c.GetString() : null;

    public static async Task<Resposta> De(HttpResponseMessage http) =>
        new(http.StatusCode, await http.Content.ReadAsStringAsync(), http.Headers.Contains("Idempotency-Replayed"));
}
