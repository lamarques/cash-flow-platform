using Microsoft.AspNetCore.Hosting;

namespace Apoio;

public static class ServicoDeTeste
{
    public static void ConfigurarParaTeste(this IWebHostBuilder builder, BancoDeTeste banco) => builder
        .UseSetting("ConnectionStrings:Banco", banco.DoServico)
        .UseSetting("Identidade:ExigirHttps", "false")
        .UseSetting("Logging:LogLevel:Default", Environment.GetEnvironmentVariable("TESTES_LOG") ?? "None");
}
