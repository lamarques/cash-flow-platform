using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Plataforma.Web;

/// <summary>
/// Quem chama. Os três perfis não se substituem: cada um tem permissões próprias, e só o comerciante
/// carrega a referência de comerciante.
/// </summary>
public static class Permissoes
{
    public const string LancamentosEscrever = "lancamentos:escrever";
    public const string LancamentosLer = "lancamentos:ler";
    public const string ConsolidadoLer = "consolidado:ler";

    /// <summary>Credencial do serviço Consolidado.</summary>
    public const string MovimentosLer = "movimentos:ler";

    /// <summary>Credencial de operação.</summary>
    public const string OperacaoLer = "operacao:ler";
}

public static class Credenciais
{
    public const string ClaimDoComerciante = "comerciante_id";

    public static IServiceCollection AddCredenciais(this IServiceCollection servicos, IConfiguration configuracao)
    {
        servicos.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(opcoes =>
        {
            var identidade = configuracao.GetRequiredSection("Identidade");
            opcoes.MetadataAddress = identidade["Metadados"]!;
            opcoes.RequireHttpsMetadata = identidade.GetValue("ExigirHttps", true);
            opcoes.MapInboundClaims = false;
            opcoes.TokenValidationParameters.ValidIssuer = identidade["Emissor"]!;
            opcoes.TokenValidationParameters.ValidAudience = identidade["Destinatario"]!;
            opcoes.TokenValidationParameters.ValidAlgorithms = ["RS256"];
            // O padrão da biblioteca aceitaria a credencial por mais 5 minutos depois de expirada.
            opcoes.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
        });

        // Negar por padrão: uma rota nova sem permissão declarada não fica aberta.
        servicos.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return servicos;
    }

    /// <summary>Exige a permissão e uma credencial que identifique o comerciante.</summary>
    public static T ExigirComerciante<T>(this T rota, string permissao) where T : IEndpointConventionBuilder =>
        rota.RequireAuthorization(p => p.RequireAuthenticatedUser().RequireAssertion(c =>
            c.User.TemPermissao(permissao) && c.User.ReferenciaDoComerciante() is not null));

    /// <summary>Exige a permissão e recusa credencial de comerciante, mesmo que ela receba a permissão por engano.</summary>
    public static T ExigirCredencialTecnica<T>(this T rota, string permissao) where T : IEndpointConventionBuilder =>
        rota.RequireAuthorization(p => p.RequireAuthenticatedUser().RequireAssertion(c =>
            c.User.TemPermissao(permissao) && !c.User.HasClaim(x => x.Type == ClaimDoComerciante)));

    /// <summary>A referência vem sempre da credencial. Nenhuma rota a aceita no pedido.</summary>
    public static string Comerciante(this ClaimsPrincipal usuario) =>
        usuario.ReferenciaDoComerciante() ?? throw new InvalidOperationException("Rota sem exigência de comerciante.");

    private static string? ReferenciaDoComerciante(this ClaimsPrincipal usuario) =>
        usuario.FindAll(ClaimDoComerciante).ToArray() is [{ Value: var valor }] && !string.IsNullOrWhiteSpace(valor)
            ? valor
            : null;

    private static bool TemPermissao(this ClaimsPrincipal usuario, string permissao) =>
        usuario.FindFirst("scope")?.Value.Split(' ').Contains(permissao) ?? false;
}
