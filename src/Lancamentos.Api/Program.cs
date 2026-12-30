using Lancamentos.Api.Api;
using Lancamentos.Api.Aplicacao;
using Lancamentos.Api.Dominio;
using Lancamentos.Api.Infraestrutura;
using Plataforma.Web;

var builder = WebApplication.CreateBuilder(args);
builder.AddBaseDoServico();
builder.Services
    .AddSingleton<DataDeNegocio>()
    .AddSingleton<RazaoPostgres>()
    .AddSingleton<IRazao>(s => s.GetRequiredService<RazaoPostgres>())
    .AddSingleton<ILeituraDeMovimentos>(s => s.GetRequiredService<RazaoPostgres>())
    .AddSingleton<RegistroDeLancamentos>();

var app = builder.Build();
app.UseBaseDoServico();
app.MapLancamentos();
app.Run();
