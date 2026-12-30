using Microsoft.AspNetCore.Hosting;

namespace Apoio;

public static class ServicoDeTeste
{
    public static void ConfigurarParaTeste(this IWebHostBuilder builder, BancoDeTeste banco) => builder
        // Como no contêiner. Em desenvolvimento, o ASP.NET trata pedidos inválidos de outra forma.
        .UseEnvironment("Production")
        .UseSetting("ConnectionStrings:Banco", banco.DoServico)
        .UseSetting("Identidade:ExigirHttps", "false")
        .UseSetting("Logging:LogLevel:Default", Environment.GetEnvironmentVariable("TESTES_LOG") ?? "None");
}
