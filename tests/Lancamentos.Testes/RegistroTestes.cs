using System.Net;
using Npgsql;

namespace Lancamentos.Testes;

public class RegistroTestes(ServicoDeLancamentos servico) : IClassFixture<ServicoDeLancamentos>
{
    [Fact(DisplayName = "CA-001, CA-034, RF-001: o registro devolve todos os dados e aparece no histórico")]
    public async Task Registra()
    {
        var comerciante = servico.NovoComerciante();
        var resposta = await comerciante.Registrar("""{"tipo":"CREDITO","valor":150.5}""");

        Assert.Equal(HttpStatusCode.Created, resposta.Status);
        Assert.Contains("\"valor\":150.50,", resposta.Texto);
        Assert.Equal("2026-12-29", resposta.Json.GetProperty("dataEfetiva").GetString());
        Assert.Equal("ATIVO", resposta.Json.GetProperty("situacao").GetString());

        var item = Assert.Single(await comerciante.Historico());
        Assert.Equal(resposta.Id, item.GetProperty("id").GetGuid());
        Assert.Equal("ATIVO", item.GetProperty("situacao").GetString());
        Assert.Equal(resposta.Json.GetProperty("registradoEm").GetString(), item.GetProperty("registradoEm").GetString());
    }

    [Theory(DisplayName = "CA-002, CA-011, CA-012, CA-033: pedido inválido é recusado com o motivo e nada é gravado")]
    [InlineData("""{"valor":10}""", "TIPO_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO"}""", "VALOR_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":"10"}""", "VALOR_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":-10}""", "VALOR_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":10.005}""", "VALOR_COM_PRECISAO_EXCESSIVA")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"dataEfetiva":"2026-12-30"}""", "DATA_FUTURA")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"descricao":"a\u0000b"}""", "PEDIDO_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"descricao":"\ud800"}""", "PEDIDO_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"dataefetiva_":"2026-12-01"}""", "PEDIDO_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"valor":20}""", "PEDIDO_INVALIDO")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"comercianteId":"outro"}""", "PEDIDO_INVALIDO")]
    [InlineData("""{"tipo":""", "PEDIDO_INVALIDO")]
    [InlineData("", "PEDIDO_INVALIDO")]
    public async Task Recusa(string json, string codigo)
    {
        var comerciante = servico.NovoComerciante();
        var resposta = await comerciante.Registrar(json);
        Assert.Equal((HttpStatusCode.BadRequest, codigo), (resposta.Status, resposta.Codigo));
        Assert.Empty(await comerciante.Historico());
    }

    [Theory(DisplayName = "DEC-023: a identificação da operação é obrigatória")]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task Exige_chave(string? chave)
    {
        var comerciante = servico.NovoComerciante();
        chave = chave ?? new string('x', 101);
        var resposta = await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", chave);
        Assert.Equal("CHAVE_OPERACAO_AUSENTE", resposta.Codigo);
    }

    [Fact(DisplayName = "CA-014: reenvio devolve a resposta original; operação distinta com dados iguais cria outra")]
    public async Task Reenvio()
    {
        var comerciante = servico.NovoComerciante();
        const string corpo = """{"tipo":"CREDITO","valor":10.00,"dataEfetiva":"2026-12-01","descricao":"venda"}""";
        var original = await comerciante.Registrar(corpo, "k1");
        var reenvio = await comerciante.Registrar(corpo, "k1");
        var outra = await comerciante.Registrar(corpo, "k2");

        Assert.Equal((HttpStatusCode.Created, original.Texto, true), (reenvio.Status, reenvio.Texto, reenvio.Repetida));
        Assert.False(original.Repetida);
        Assert.NotEqual(original.Id, outra.Id);
        Assert.Equal(2, (await comerciante.Historico()).Length);
    }

    [Fact(DisplayName = "RF-001 com DEC-023: depois do estorno, o reenvio repete a situação do registro, e a consulta mostra a atual")]
    public async Task Situacao_no_reenvio()
    {
        var comerciante = servico.NovoComerciante();
        var original = await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1");
        await comerciante.Estornar(original.Id);

        var reenvio = await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1");
        Assert.Equal(original.Texto, reenvio.Texto);
        Assert.Equal("ATIVO", reenvio.Json.GetProperty("situacao").GetString());

        var atual = await comerciante.Consultar($"/v1/lancamentos/{original.Id}");
        Assert.Equal("ESTORNADO", atual.Json.GetProperty("situacao").GetString());
    }

    [Theory(DisplayName = "CA-032: mesma identificação com dados diferentes é conflito e não muda nada")]
    [InlineData("""{"tipo":"DEBITO","valor":10}""")]
    [InlineData("""{"tipo":"CREDITO","valor":11}""")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"dataEfetiva":"2026-12-29"}""")]
    [InlineData("""{"tipo":"CREDITO","valor":10,"descricao":"x"}""")]
    public async Task Conflito(string outroCorpo)
    {
        var comerciante = servico.NovoComerciante();
        await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1");
        var resposta = await comerciante.Registrar(outroCorpo, "k1");
        Assert.Equal((HttpStatusCode.Conflict, "CONFLITO_DE_OPERACAO"), (resposta.Status, resposta.Codigo));
        Assert.Single(await comerciante.Historico());
    }

    [Fact(DisplayName = "RN-013: pedido recusado não ocupa a identificação")]
    public async Task Recusado_nao_ocupa_a_chave()
    {
        var comerciante = servico.NovoComerciante();
        await comerciante.Registrar("""{"tipo":"CREDITO","valor":0}""", "k1");
        Assert.Equal(HttpStatusCode.Created, (await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1")).Status);
    }

    [Fact(DisplayName = "RNF-009: a identificação da operação pertence ao comerciante")]
    public async Task Chave_por_comerciante()
    {
        var (a, b) = (servico.NovoComerciante(), servico.NovoComerciante());
        var deA = await a.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1");
        var deB = await b.Registrar("""{"tipo":"DEBITO","valor":99}""", "k1");
        Assert.Equal(HttpStatusCode.Created, deB.Status);
        Assert.NotEqual(deA.Id, deB.Id);
    }

    [Fact(DisplayName = "CA-014: vinte envios simultâneos do mesmo pedido criam um só lançamento")]
    public async Task Reenvios_simultaneos()
    {
        var comerciante = servico.NovoComerciante();
        var respostas = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1")));
        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.Created, r.Status));
        Assert.Single(respostas.Select(r => r.Texto).Distinct());
        Assert.Single(respostas, r => !r.Repetida);
        Assert.Single(await comerciante.Historico());
    }

    [Theory(DisplayName = "INV-01: o usuário do serviço não consegue alterar nem excluir um lançamento")]
    [InlineData("update lancamento set valor = 1")]
    [InlineData("delete from lancamento")]
    [InlineData("truncate lancamento")]
    public async Task Razao_imutavel(string sql)
    {
        await using var banco = NpgsqlDataSource.Create(servico.Banco.DoServico);
        await using var comando = banco.CreateCommand(sql);
        var falha = await Assert.ThrowsAsync<PostgresException>(() => comando.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, falha.SqlState);
    }
}

/// <summary>Muda o relógio, por isso usa um serviço só seu.</summary>
public class ViradaDoDiaTestes(ServicoDeLancamentos servico) : IClassFixture<ServicoDeLancamentos>
{
    [Fact(DisplayName = "DEC-021, DEC-023: 23h59 e 0h01 em São Paulo, e reenvio sem data depois da meia-noite")]
    public async Task Virada()
    {
        var comerciante = servico.NovoComerciante();
        servico.Relogio.Agora = DateTimeOffset.Parse("2026-12-29T23:59:00-03:00");
        var antes = await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1");

        servico.Relogio.Agora = DateTimeOffset.Parse("2026-12-30T00:01:00-03:00");
        var reenvio = await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k1");
        var depois = await comerciante.Registrar("""{"tipo":"CREDITO","valor":10}""", "k2");

        Assert.Equal("2026-12-29", antes.Json.GetProperty("dataEfetiva").GetString());
        Assert.Equal(antes.Texto, reenvio.Texto);
        Assert.Equal("2026-12-30", depois.Json.GetProperty("dataEfetiva").GetString());
    }
}
