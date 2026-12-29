using Plataforma.Web;

var builder = WebApplication.CreateBuilder(args);
builder.AddBaseDoServico();

var app = builder.Build();
app.UseBaseDoServico();
app.Run();
