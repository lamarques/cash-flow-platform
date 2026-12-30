using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Plataforma.Web;

/// <summary>
/// Swagger UI para experimentar a API no navegador. Só existe se a configuração Demonstracao:Swagger for verdadeira,
/// o que apenas docker-compose.demonstracao.yml faz. Sem ela, /swagger é um endereço desconhecido como outro qualquer.
/// </summary>
internal static class DemonstracaoLocal
{
    /// <summary>
    /// A especificação é escrita à mão em cada serviço, e um teste a compara com as rotas e os contratos reais.
    /// São arquivos, e não rotas: nada entra na lista de rotas nem muda quem pode usá-las.
    /// </summary>
    private const string Especificacao = "Api/openapi.json";

    public static void UseSwaggerDeDemonstracao(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Demonstracao:Swagger", false)) return;
        app.Logger.LogWarning("Swagger UI habilitado em /swagger. Use só em demonstração local.");

        var arquivo = app.Environment.ContentRootFileProvider.GetFileInfo(Especificacao);
        app.Map("/swagger/openapi.json", ramo => ramo.Run(http =>
        {
            http.Response.ContentType = "application/json; charset=utf-8";
            return http.Response.SendFileAsync(arquivo);
        }));
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint("openapi.json", app.Environment.ApplicationName);
            o.DocumentTitle = $"{app.Environment.ApplicationName} | Demonstração local";
            o.DisplayRequestDuration();
        });
    }
}
