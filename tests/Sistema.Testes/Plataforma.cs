using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Apoio;
using Consolidado.Api.Aplicacao;
using Consolidado.Api.Infraestrutura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Sistema.Testes;

/// <summary>
/// Os dois serviços completos, cada um com seu banco, ligados pelo contrato HTTP real. O Consolidado pode ser
/// desligado e religado. Só o provedor de identidade é simulado.
/// </summary>
public sealed class Plataforma : IAsyncLifetime
{
    private BancoDeTeste _bancoDeLancamentos = null!, _bancoDoConsolidado = null!;
    private ServicoConsolidado? _consolidado;

    public ServicoLancamentos Lancamentos { get; private set; } = null!;
    public ServicoConsolidado Consolidado => _consolidado ?? throw new InvalidOperationException("O Consolidado está parado.");

    public async ValueTask InitializeAsync()
    {
        _bancoDeLancamentos = await BancoDeTeste.DeLancamentos();
        _bancoDoConsolidado = await BancoDeTeste.DoConsolidado();
        Lancamentos = new ServicoLancamentos(_bancoDeLancamentos);
        LigarConsolidado();
    }

    public void LigarConsolidado()
    {
        _consolidado = new ServicoConsolidado(_bancoDoConsolidado, Lancamentos);
        _consolidado.CreateClient().Dispose();
    }

    public async Task PararConsolidado()
    {
        if (_consolidado is not null) await _consolidado.DisposeAsync();
        _consolidado = null;
    }

    public Comerciante NovoComerciante() => new(this, $"comerciante-{Guid.NewGuid():N}");

    /// <summary>Espera o Consolidado aplicar tudo o que está confirmado e devolve o tempo gasto.</summary>
    public async Task<TimeSpan> EsperarConsolidacao(int segundos = 20)
    {
        var confirmados = await _bancoDeLancamentos.Obter<long>("select ultima from controle_sequencia");
        var inicio = DateTime.UtcNow;
        while (true)
        {
            var situacao = await Consolidado.Services.GetRequiredService<IProjecao>().LerSituacao(CancellationToken.None);
            if (situacao.PosicaoProcessada >= confirmados && situacao.UltimaSincronizacao is not null) return DateTime.UtcNow - inicio;
            Assert.True(DateTime.UtcNow - inicio < TimeSpan.FromSeconds(segundos), $"Não consolidou: {situacao}");
            await Task.Delay(50);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await PararConsolidado();
        if (Lancamentos is not null) await Lancamentos.DisposeAsync();
        if (_bancoDeLancamentos is not null) await _bancoDeLancamentos.DisposeAsync();
        if (_bancoDoConsolidado is not null) await _bancoDoConsolidado.DisposeAsync();
    }
}

public sealed class ServicoLancamentos(BancoDeTeste banco) : WebApplicationFactory<Lancamentos.Api.Dominio.Lancamento>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigurarParaTeste(banco);
        builder.ConfigureTestServices(s => s.UsarChaveDeTeste());
    }
}

public sealed class ServicoConsolidado(BancoDeTeste banco, ServicoLancamentos lancamentos)
    : WebApplicationFactory<Consolidado.Api.Dominio.Movimento>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigurarParaTeste(banco);
        builder.UseSetting("Origem:Segredo", "teste");
        builder.ConfigureTestServices(s =>
        {
            s.UsarChaveDeTeste();
            // A chamada passa por toda a pilha HTTP de Lançamentos, inclusive a validação da credencial de serviço.
            s.AddHttpClient(nameof(IFonteDeMovimentos)).ConfigurePrimaryHttpMessageHandler(() => lancamentos.Server.CreateHandler());
            s.AddHttpClient(nameof(CredencialDoServico)).ConfigurePrimaryHttpMessageHandler(() => new EmissorDeTeste());
        });
    }

    private sealed class EmissorDeTeste : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelamento) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { access_token = CredenciaisDeTeste.ServicoConsolidado(), expires_in = 900 }),
            });
    }
}

public sealed class Comerciante(Plataforma plataforma, string id)
{
    public string Id => id;
    private readonly HttpClient _lancamentos = plataforma.Lancamentos.CreateClient().Com(CredenciaisDeTeste.Comerciante(id));

    public async Task<Guid> Registrar(string tipo, decimal valor, string? data = null)
    {
        var resposta = await Enviar(HttpMethod.Post, "/v1/lancamentos", new { tipo, valor, dataEfetiva = data });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await Json(resposta)).GetProperty("id").GetGuid();
    }

    public async Task Estornar(Guid original) => Assert.Equal(HttpStatusCode.Created,
        (await Enviar(HttpMethod.Post, $"/v1/lancamentos/{original}/estorno")).StatusCode);

    public async Task<HttpResponseMessage> Enviar(HttpMethod metodo, string caminho, object? corpo = null)
    {
        using var pedido = new HttpRequestMessage(metodo, caminho);
        if (corpo is not null) pedido.Content = new StringContent(JsonSerializer.Serialize(corpo), Encoding.UTF8, "application/json");
        if (metodo == HttpMethod.Post) pedido.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        return await _lancamentos.SendAsync(pedido);
    }

    public async Task<JsonElement[]> Historico(string inicio, string fim) =>
        [.. (await Json(await Enviar(HttpMethod.Get, $"/v1/lancamentos?inicio={inicio}&fim={fim}&limite=200"))).GetProperty("itens").EnumerateArray()];

    /// <summary>Saldo anterior, créditos, débitos, resultado e saldo acumulado.</summary>
    public async Task<decimal[]> Saldo(string dia)
    {
        using var consolidado = plataforma.Consolidado.CreateClient().Com(CredenciaisDeTeste.Comerciante(id));
        var json = await Json(await consolidado.GetAsync($"/v1/consolidados/{dia}"));
        return [.. new[] { "saldoAnterior", "totalCreditos", "totalDebitos", "resultadoDoDia", "saldoAcumulado" }
            .Select(c => json.GetProperty(c).GetDecimal())];
    }

    private static async Task<JsonElement> Json(HttpResponseMessage resposta)
    {
        resposta.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await resposta.Content.ReadAsStringAsync()).RootElement;
    }
}
