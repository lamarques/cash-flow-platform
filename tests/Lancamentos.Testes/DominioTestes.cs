using Lancamentos.Api.Dominio;

namespace Lancamentos.Testes;

public class DominioTestes
{
    private static readonly DateOnly Hoje = new(2026, 12, 29);

    [Theory]
    [InlineData("0.01", 0.01)]
    [InlineData("10", 10)]
    [InlineData("10.5", 10.5)]
    [InlineData("10.500", 10.5)] // zeros à direita não são precisão superior
    [InlineData("999999999999.99", 999999999999.99)]
    public void Valor_com_ate_duas_casas_e_aceito(string texto, double esperado)
    {
        var (valor, recusa) = ValorInformado.Interpretar(texto);
        Assert.Null(recusa);
        Assert.Equal((decimal)esperado, valor);
    }

    [Theory(DisplayName = "CA-012, CA-033: valor inválido é recusado, sem arredondamento")]
    [InlineData(null, "VALOR_INVALIDO")]
    [InlineData("0", "VALOR_INVALIDO")]
    [InlineData("0.00", "VALOR_INVALIDO")]
    [InlineData("-1", "VALOR_INVALIDO")]
    [InlineData("1e2", "VALOR_INVALIDO")]
    [InlineData("\"10\"", "VALOR_INVALIDO")]
    [InlineData("1000000000000", "VALOR_INVALIDO")]
    [InlineData("10.005", "VALOR_COM_PRECISAO_EXCESSIVA")]
    // Convertido antes para decimal, este valor viraria 10 sem nenhum aviso.
    [InlineData("10.00000000000000000000000000000001", "VALOR_COM_PRECISAO_EXCESSIVA")]
    public void Valor_invalido_e_recusado(string? texto, string codigo) =>
        Assert.Equal(codigo, ValorInformado.Interpretar(texto).Recusa?.Codigo);

    [Theory(DisplayName = "CA-002: só CREDITO e DEBITO são tipos")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("credito")]
    [InlineData("0")]
    [InlineData("CREDITO, DEBITO")]
    public void Tipo_invalido_e_recusado(string? tipo) =>
        Assert.Equal("TIPO_INVALIDO", new PedidoDeLancamento(tipo, "10", null, null).Validar("a", Hoje).Recusa?.Codigo);

    [Theory(DisplayName = "CA-011: data atual e passada valem, futura não")]
    [InlineData("2026-12-29", null)]
    [InlineData("2020-02-29", null)]
    [InlineData("2026-12-30", "DATA_FUTURA")]
    [InlineData("2026-02-30", "PEDIDO_INVALIDO")]
    [InlineData("29/12/2026", "PEDIDO_INVALIDO")]
    public void Data_efetiva(string data, string? codigo) =>
        Assert.Equal(codigo, new PedidoDeLancamento("DEBITO", "10", data, null).Validar("a", Hoje).Recusa?.Codigo);

    [Fact(DisplayName = "CA-034: sem data, vale a atual, e a descrição é opcional")]
    public void Data_ausente_vira_a_atual()
    {
        var (novo, _) = new PedidoDeLancamento("CREDITO", "10", null, null).Validar("a", Hoje);
        Assert.Equal(Hoje, novo!.DataEfetiva);
        Assert.Null(novo.Descricao);
    }

    [Theory(DisplayName = "DEC-021: o dia vira à meia-noite de São Paulo, e não de UTC")]
    [InlineData("2026-12-30T02:59:59Z", "2026-12-29")]
    [InlineData("2026-12-30T03:00:00Z", "2026-12-30")]
    public void Dia_de_negocio(string instante, string esperado) =>
        Assert.Equal(DateOnly.Parse(esperado), new DataDeNegocio(new RelogioFixo(instante)).Hoje());

    [Theory(DisplayName = "CA-010, RN-015, RN-022: estorno integral, de tipo oposto, na data do original")]
    [InlineData(TipoLancamento.CREDITO, TipoLancamento.DEBITO)]
    [InlineData(TipoLancamento.DEBITO, TipoLancamento.CREDITO)]
    public void Estorno_copia_o_original(TipoLancamento tipo, TipoLancamento oposto)
    {
        var original = new Lancamento(Guid.NewGuid(), "a", tipo, 50m, new(2026, 12, 1), DateTime.UtcNow, "x", null);
        var estorno = NovoLancamento.EstornoDoLancamento(original);
        Assert.Equal((oposto, 50m, original.DataEfetiva, original.Id, "a"),
            (estorno.Tipo, estorno.Valor, estorno.DataEfetiva, estorno.EstornoDe, estorno.ComercianteId));
    }

    [Fact(DisplayName = "DEC-023: a impressão distingue pedidos e ignora só a forma de escrever o valor")]
    public void Impressao_do_pedido()
    {
        static string De(PedidoDeLancamento p) => Convert.ToHexString(ImpressaoDoPedido.DeLancamento(p));
        var pedido = new PedidoDeLancamento("CREDITO", "10", null, "a");
        Assert.Equal(De(pedido), De(pedido with { Valor = "10.00" }));

        var outros = new[]
        {
            pedido with { Tipo = "DEBITO" }, pedido with { Valor = "10.01" }, pedido with { DataEfetiva = "2026-12-29" },
            pedido with { Descricao = null }, pedido with { Descricao = "" }, pedido with { DataEfetiva = "a", Descricao = null },
        };
        Assert.Equal(outros.Length + 1, outros.Append(pedido).Select(De).Distinct().Count());
    }
}

internal sealed class RelogioFixo(string instante) : TimeProvider
{
    public DateTimeOffset Agora { get; set; } = DateTimeOffset.Parse(instante);
    public override DateTimeOffset GetUtcNow() => Agora;
}
