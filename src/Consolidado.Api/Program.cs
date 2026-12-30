using Consolidado.Api.Api;
using Consolidado.Api.Aplicacao;
using Consolidado.Api.Infraestrutura;
using Plataforma.Web;

var builder = WebApplication.CreateBuilder(args);
builder.AddBaseDoServico();
builder.Services
    .AddSingleton<IProjecao, ProjecaoPostgres>()
    .AddSingleton<Consolidador>()
    .AddSingleton<CredencialDoServico>()
    .AddTransient<ComCredencialDoServico>()
    .AddSingleton(s => s.GetRequiredService<IConfiguration>().GetRequiredSection("Origem").Get<OpcoesDaOrigem>()!);
builder.Services.AddHttpClient(nameof(CredencialDoServico), h => h.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddHttpClient<IFonteDeMovimentos, FonteHttp>((s, h) =>
    {
        h.BaseAddress = s.GetRequiredService<OpcoesDaOrigem>().Endereco;
        h.Timeout = TimeSpan.FromSeconds(10);
    })
    // O consolidador vive tanto quanto o processo. A troca periódica fica nas conexões, para acompanhar o DNS.
    .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
    .AddHttpMessageHandler<ComCredencialDoServico>();
if (builder.Configuration.GetValue("Consolidacao:Ativa", true))
    builder.Services.AddHostedService<ConsolidacaoContinua>();

var app = builder.Build();

if (args is ["reconstruir", ..])
    return await ComandoReconstruir.Executar(app.Services.GetRequiredService<IProjecao>(), args[1..]);

app.UseBaseDoServico();
app.MapConsolidado();
app.Run();
return 0;
