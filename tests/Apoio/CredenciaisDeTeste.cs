using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Apoio;

/// <summary>
/// Emite credenciais assinadas por uma chave criada para os testes. A validação é a do serviço: muda só de onde
/// vem a chave pública. As credenciais espelham as do provedor de identidade local.
/// </summary>
public static class CredenciaisDeTeste
{
    public const string Emissor = "http://localhost:8080/realms/cash-flow";
    private static readonly RsaSecurityKey Chave = new(RSA.Create(2048)) { KeyId = "teste" };
    private static readonly RsaSecurityKey ChaveDeOutroEmissor = new(RSA.Create(2048)) { KeyId = "teste" };
    private static readonly string[] Todos = ["lancamentos-api", "consolidado-api"];

    public static string Comerciante(string id) =>
        Emitir("lancamentos:escrever lancamentos:ler consolidado:ler", id);

    public static string ServicoConsolidado() => Emitir("movimentos:ler", null, ["lancamentos-api"]);
    public static string Operacao() => Emitir("operacao:ler", null, ["consolidado-api"]);

    public static string Emitir(string permissoes, string? comerciante, string[]? destinatarios = null,
        TimeSpan? validade = null, bool assinaturaErrada = false, string emissor = Emissor)
    {
        var expira = DateTime.UtcNow + (validade ?? TimeSpan.FromMinutes(15));
        var claims = new Dictionary<string, object>
        {
            ["scope"] = permissoes,
            ["aud"] = destinatarios ?? Todos,
        };
        if (comerciante is not null) claims["comerciante_id"] = comerciante;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = emissor,
            IssuedAt = expira.AddHours(-1),
            NotBefore = expira.AddHours(-1),
            Expires = expira,
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                assinaturaErrada ? ChaveDeOutroEmissor : Chave, SecurityAlgorithms.RsaSha256),
        });
    }

    public static void UsarChaveDeTeste(this IServiceCollection servicos) =>
        servicos.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
        {
            var configuracao = new OpenIdConnectConfiguration { Issuer = Emissor };
            configuracao.SigningKeys.Add(Chave);
            o.ConfigurationManager = new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<OpenIdConnectConfiguration>(configuracao);
        });

    public static HttpClient Com(this HttpClient cliente, string credencial)
    {
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", credencial);
        return cliente;
    }
}
