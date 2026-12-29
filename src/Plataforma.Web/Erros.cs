using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Plataforma.Web;

/// <summary>Recusa prevista por uma regra. O código é estável e pode ser usado por programas.</summary>
public sealed record Recusa(int Http, string Codigo, string Motivo)
{
    public IResult ParaResposta() => Results.Problem(
        statusCode: Http, title: Motivo, extensions: new Dictionary<string, object?> { ["codigo"] = Codigo });
}

public static class Erros
{
    public static IServiceCollection AddErros(this IServiceCollection servicos) =>
        servicos
            // Sem isto, fora de desenvolvimento, um pedido ilegível receberia 400 sem o código do erro.
            .Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true)
            .AddProblemDetails()  // inclui traceId, o identificador de correlação dos registros técnicos
            .AddExceptionHandler<TratadorDeFalhas>();

    /// <summary>Respostas de erro no mesmo formato, inclusive 401 e 403, que o ASP.NET devolve sem corpo.</summary>
    public static WebApplication UseErros(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }

    private sealed class TratadorDeFalhas(IProblemDetailsService problemas, ILogger<TratadorDeFalhas> log)
        : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception falha, CancellationToken cancelamento)
        {
            var (status, codigo, motivo) = falha switch
            {
                BadHttpRequestException f => (f.StatusCode, "PEDIDO_INVALIDO", "O pedido não pôde ser lido."),
                NpgsqlException or TimeoutException =>
                    (503, "SERVICO_INDISPONIVEL", "Serviço indisponível no momento. Repita o pedido com a mesma identificação."),
                _ => (500, "ERRO_INTERNO", "Erro inesperado."),
            };
            if (status >= 500)
                log.LogError(falha, "Pedido não atendido: {Codigo}", codigo);

            http.Response.StatusCode = status;
            return await problemas.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = http,
                ProblemDetails = { Status = status, Title = motivo, Extensions = { ["codigo"] = codigo } },
            });
        }
    }
}
