using System.Text.Json;
using Apoio;
using Consolidado.Api.Aplicacao;
using Consolidado.Api.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Consolidado.Testes;

/// <summary>
/// O serviço sobre um PostgreSQL real, com a origem simulada. A consolidação contínua fica desligada: cada teste
/// executa os ciclos que quer. Cada teste cria o seu, porque a posição é única por banco.
/// </summary>
public sealed class ServicoConsolidado : WebApplicationFactory<Movimento>
{
    public required BancoDeTeste Banco { get; init; }
    public OrigemSimulada Origem { get; } = new();
    public IProjecao Projecao => Services.GetRequiredService<IProjecao>();

    public static async Task<ServicoConsolidado> Criar() => new() { Banco = await BancoDeTeste.DoConsolidado() };

    /// <summary>Uma instância de consolidador. Duas instâncias disputam a mesma projeção.</summary>
    public Consolidador NovoConsolidador(IFonteDeMovimentos? fonte = null) =>
        new(fonte ?? Origem, Projecao, NullLogger<Consolidador>.Instance);

    public async Task<ResultadoDoCiclo> Consolidar()
    {
        ResultadoDoCiclo resultado;
        do resultado = await NovoConsolidador().ExecutarCiclo(CancellationToken.None);
        while (resultado == ResultadoDoCiclo.HaMais);
        return resultado;
    }

    public async Task<HttpResponseMessage> Consultar(string dia, string comerciante = "a") =>
        await CreateClient().Com(CredenciaisDeTeste.Comerciante(comerciante)).GetAsync($"/v1/consolidados/{dia}");

    /// <summary>Saldo anterior, créditos, débitos, resultado e saldo acumulado.</summary>
    public async Task<decimal[]> Saldo(string dia, string comerciante = "a")
    {
        var resposta = await Consultar(dia, comerciante);
        resposta.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync()).RootElement;
        return [.. new[] { "saldoAnterior", "totalCreditos", "totalDebitos", "resultadoDoDia", "saldoAcumulado" }
            .Select(c => json.GetProperty(c).GetDecimal())];
    }

    public Task<SituacaoDaConsolidacao> Situacao() => Projecao.LerSituacao(CancellationToken.None);

    /// <summary>Os totais como gravados, para comparar projeções inteiras.</summary>
    public Task<string> Totais() => Banco.Obter<string>("""
        select coalesce(string_agg(format('%s %s %s %s', comerciante_id, dia, trim_scale(creditos), trim_scale(debitos)), E'\n'
               order by comerciante_id, dia), '') from total_diario where creditos <> 0 or debitos <> 0
        """);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigurarParaTeste(Banco);
        builder.UseSetting("Consolidacao:Ativa", "false");
        builder.ConfigureTestServices(s =>
        {
            s.UsarChaveDeTeste();
            s.AddSingleton<IFonteDeMovimentos>(Origem);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Banco.DisposeAsync();
    }
}

/// <summary>Um razão em memória que cumpre o contrato, a menos que o teste peça o contrário.</summary>
public sealed class OrigemSimulada : IFonteDeMovimentos
{
    private readonly List<MovimentoRecebido> _movimentos = [];

    /// <summary>Permite estragar a próxima página, atrasá-la ou falhar.</summary>
    public Func<PaginaRecebida, PaginaRecebida> Alterar { get; set; } = p => p;

    public int Total => _movimentos.Count;

    public Guid Lancar(string tipo, decimal valor, string dia, string comerciante = "a", Guid? estornoDe = null)
    {
        lock (_movimentos)
        {
            var id = Guid.NewGuid();
            _movimentos.Add(new(_movimentos.Count + 1, id, comerciante, tipo, valor, DateOnly.Parse(dia), estornoDe));
            return id;
        }
    }

    public Guid Estornar(Guid original)
    {
        MovimentoRecebido m;
        lock (_movimentos) m = _movimentos.Single(x => x.Id == original);
        return Lancar(m.Tipo == "CREDITO" ? "DEBITO" : "CREDITO", m.Valor!.Value, m.DataEfetiva!.Value.ToString("yyyy-MM-dd"), m.ComercianteId!, original);
    }

    /// <summary>Volta o razão a um ponto anterior, como uma restauração de cópia de segurança.</summary>
    public void RestaurarPara(int sequencia)
    {
        lock (_movimentos) _movimentos.RemoveRange(sequencia, _movimentos.Count - sequencia);
    }

    public Task<PaginaRecebida> Buscar(long depoisDe, int limite, CancellationToken cancelamento)
    {
        lock (_movimentos)
        {
            return Task.FromResult(Alterar(new PaginaRecebida(1,
                depoisDe > 0 && depoisDe <= _movimentos.Count ? _movimentos[(int)depoisDe - 1].Id : null,
                _movimentos.Count, DateTime.UtcNow, [.. _movimentos.Skip((int)depoisDe).Take(limite)])));
        }
    }

    /// <summary>Totais esperados, calculados só com os lançamentos ativos e sem usar o código do serviço.</summary>
    public string TotaisEsperados()
    {
        var estornados = _movimentos.Where(m => m.EstornoDe is not null).Select(m => m.EstornoDe!.Value).ToHashSet();
        return string.Join('\n', _movimentos
            .Where(m => m.EstornoDe is null && !estornados.Contains(m.Id))
            .GroupBy(m => (m.ComercianteId, m.DataEfetiva))
            .OrderBy(g => g.Key.ComercianteId, StringComparer.Ordinal).ThenBy(g => g.Key.DataEfetiva)
            .Select(g => FormattableString.Invariant($"{g.Key.ComercianteId} {g.Key.DataEfetiva:yyyy-MM-dd} {Soma(g, "CREDITO")} {Soma(g, "DEBITO")}")));

        static string Soma(IEnumerable<MovimentoRecebido> m, string tipo) =>
            m.Where(x => x.Tipo == tipo).Sum(x => x.Valor!.Value).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }
}
