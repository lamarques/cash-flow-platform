using Npgsql;
using Testcontainers.PostgreSql;

namespace Apoio;

/// <summary>
/// Um banco PostgreSQL novo e isolado, criado com o SQL do ambiente local. O serviço se conecta com o usuário
/// restrito, como em execução. Sem TESTES_POSTGRES, o servidor é um contêiner temporário.
/// </summary>
public sealed class BancoDeTeste : IAsyncDisposable
{
    private const string SenhaDoServico = "teste";
    private static readonly Lazy<Task<string>> Servidor = new(IniciarServidor);

    private readonly string _nome;
    private readonly string _administrador;

    /// <summary>Conexão com o usuário do serviço.</summary>
    public string DoServico { get; }

    /// <summary>Conexão com o dono das tabelas, para preparar e conferir dados.</summary>
    public NpgsqlDataSource Dono { get; }

    private BancoDeTeste(string administrador, string nome, string usuario)
    {
        _administrador = administrador;
        _nome = nome;
        Dono = NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(administrador) { Database = nome, Pooling = true });
        DoServico = new NpgsqlConnectionStringBuilder(administrador)
        {
            Database = nome, Username = usuario, Password = SenhaDoServico, MaxPoolSize = 20, Pooling = true,
        }.ConnectionString;
    }

    public static Task<BancoDeTeste> DeLancamentos() => Criar("lancamentos-db", "lancamentos_app");
    public static Task<BancoDeTeste> DoConsolidado() => Criar("consolidado-db", "consolidado_app");

    private static async Task<BancoDeTeste> Criar(string pasta, string usuario)
    {
        // Sem reaproveitar conexões: a trava abaixo precisa ser solta quando esta conexão terminar.
        var administrador = new NpgsqlConnectionStringBuilder(await Servidor.Value) { Pooling = false }.ConnectionString;
        var banco = new BancoDeTeste(administrador, $"teste_{Guid.NewGuid():N}", usuario);

        await using var conexao = new NpgsqlConnection(administrador);
        await conexao.OpenAsync();
        // Os papéis valem para o servidor inteiro. A trava evita que duas suítes os criem ao mesmo tempo.
        await Executar(conexao, "select pg_advisory_lock(20261229)");
        await Executar(conexao, $"create database {banco._nome}");
        foreach (var arquivo in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "infra", pasta), "*.sql").Order())
        {
            // O arquivo da senha usa comandos do psql. A senha é definida logo abaixo.
            if (!arquivo.EndsWith("03-senha.sql"))
                await banco.Executar(await File.ReadAllTextAsync(arquivo));
        }
        await Executar(conexao, $"alter role {usuario} password '{SenhaDoServico}'");
        return banco;
    }

    public async Task Executar(string sql)
    {
        await using var comando = Dono.CreateCommand(sql);
        await comando.ExecuteNonQueryAsync();
    }

    public async Task<T> Obter<T>(string sql)
    {
        await using var comando = Dono.CreateCommand(sql);
        return (T)(await comando.ExecuteScalarAsync())!;
    }

    public async ValueTask DisposeAsync()
    {
        await Dono.DisposeAsync();
        await using var conexao = new NpgsqlConnection(_administrador);
        await conexao.OpenAsync();
        await Executar(conexao, $"drop database if exists {_nome} with (force)");
    }

    private static async Task Executar(NpgsqlConnection conexao, string sql)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task<string> IniciarServidor()
    {
        if (Environment.GetEnvironmentVariable("TESTES_POSTGRES") is { Length: > 0 } informado)
            return informado;
        var servidor = new PostgreSqlBuilder("postgres:18-alpine").Build();
        await servidor.StartAsync();
        return servidor.GetConnectionString();
    }
}
