using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Consolidado.Api.Aplicacao;
using Consolidado.Api.Dominio;

namespace Consolidado.Api.Infraestrutura;

public sealed class FonteHttp(HttpClient http) : IFonteDeMovimentos
{
    // Campo novo e opcional não muda a versão do contrato, e por isso é ignorado aqui.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = JsonNumberHandling.Strict };

    public async Task<PaginaRecebida> Buscar(long depoisDe, int limite, CancellationToken cancelamento)
    {
        using var resposta = await http.GetAsync($"/interno/v1/movimentos?depoisDe={depoisDe}&limite={limite}", cancelamento);
        resposta.EnsureSuccessStatusCode();
        try
        {
            return await resposta.Content.ReadFromJsonAsync<PaginaRecebida>(Json, cancelamento)
                ?? throw new RespostaIlegivelException("A origem respondeu uma página nula.");
        }
        catch (JsonException falha)
        {
            throw new RespostaIlegivelException("A resposta da origem não segue o contrato de integração.", falha);
        }
    }
}

public sealed record OpcoesDaOrigem
{
    public required Uri Endereco { get; init; }
    public required Uri EmissaoDeCredencial { get; init; }
    public required string Cliente { get; init; }
    public required string Segredo { get; init; }
}

/// <summary>Obtém e reaproveita a credencial própria do serviço (client_credentials). Ela não representa nenhum comerciante.</summary>
public sealed class CredencialDoServico(IHttpClientFactory clientes, OpcoesDaOrigem opcoes, TimeProvider relogio)
{
    private static readonly TimeSpan Antecedencia = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim _emissao = new(1, 1);
    private volatile Tuple<string, DateTimeOffset>? _atual;

    public async Task<string> Obter(CancellationToken cancelamento)
    {
        await _emissao.WaitAsync(cancelamento);
        try
        {
            if (_atual is var (token, renovarEm) && relogio.GetUtcNow() < renovarEm) return token;

            using var pedido = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = opcoes.Cliente,
                ["client_secret"] = opcoes.Segredo,
            });
            using var http = clientes.CreateClient(nameof(CredencialDoServico));
            using var resposta = await http.PostAsync(opcoes.EmissaoDeCredencial, pedido, cancelamento);
            resposta.EnsureSuccessStatusCode();
            var emitida = (await resposta.Content.ReadFromJsonAsync<Emissao>(cancelamento))!;
            _atual = Tuple.Create(emitida.Token, relogio.GetUtcNow().AddSeconds(emitida.Validade) - Antecedencia);
            return emitida.Token;
        }
        finally
        {
            _emissao.Release();
        }
    }

    /// <summary>Uma credencial recusada não é usada de novo, por exemplo depois de uma troca de chaves do provedor.</summary>
    public void Descartar() => _atual = null;

    private sealed record Emissao(
        [property: JsonPropertyName("access_token")] string Token, [property: JsonPropertyName("expires_in")] int Validade);
}

public sealed class ComCredencialDoServico(CredencialDoServico credencial) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelamento)
    {
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await credencial.Obter(cancelamento));
        var resposta = await base.SendAsync(pedido, cancelamento);
        if (resposta.StatusCode == HttpStatusCode.Unauthorized) credencial.Descartar();
        return resposta;
    }
}
