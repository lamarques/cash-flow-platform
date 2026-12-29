using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Plataforma.Web;

/// <summary>
/// O que os dois serviços têm de igual e que não é negócio: credenciais, erros, JSON, banco, registros e saúde.
/// Nenhuma regra de domínio entra aqui. O formato dos movimentos também não: cada lado declara o seu.
/// </summary>
public static class BaseDoServico
{
    private const long TamanhoMaximoDoPedido = 16 * 1024;

    public static WebApplicationBuilder AddBaseDoServico(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<KestrelServerOptions>(k => k.Limits.MaxRequestBodySize = TamanhoMaximoDoPedido);
        builder.Logging.ClearProviders().AddJsonConsole(o => { o.IncludeScopes = true; o.UseUtcTimestamp = true; });
        builder.Services
            .AddCredenciais(builder.Configuration)
            .AddErros()
            .AddSingleton(TimeProvider.System)
            .AddNpgsqlDataSource(builder.Configuration.GetConnectionString("Banco")
                ?? throw new InvalidOperationException("Falta a configuração ConnectionStrings:Banco."))
            .ConfigureHttpJsonOptions(o =>
            {
                o.SerializerOptions.Converters.Add(new ValorMonetario());
                // Um campo com nome errado seria ignorado em silêncio. Em um registro financeiro, é recusado.
                o.SerializerOptions.UnmappedMemberHandling =
                    System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
                o.SerializerOptions.AllowDuplicateProperties = false;
            });
        return builder;
    }

    public static WebApplication UseBaseDoServico(this WebApplication app)
    {
        app.UseErros();
        app.UseSwaggerDeDemonstracao();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/health/live", () => Results.Text("ok")).AllowAnonymous();
        app.MapGet("/health/ready", async (NpgsqlDataSource banco, CancellationToken cancelamento) =>
        {
            try
            {
                await using var comando = banco.CreateCommand("select 1");
                await comando.ExecuteScalarAsync(cancelamento);
                return Results.Text("ok");
            }
            catch (NpgsqlException)
            {
                return Results.Text("banco indisponível", statusCode: 503);
            }
        }).AllowAnonymous();
        return app;
    }
}
