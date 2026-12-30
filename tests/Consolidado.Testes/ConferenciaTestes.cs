using Consolidado.Api.Dominio;

namespace Consolidado.Testes;

/// <summary>Continuidade e completude das páginas de integração, sem banco e sem rede.</summary>
public class ConferenciaTestes
{
    private static readonly Guid Ultimo = Guid.NewGuid();
    private static readonly PosicaoDaProjecao NaPosicao100 = new(1, 100, Ultimo);

    private static MovimentoRecebido M(long sequencia) =>
        new(sequencia, Guid.NewGuid(), "a", "CREDITO", 10m, new(2026, 12, 1), null);

    private static PaginaRecebida Pagina(long limite, params MovimentoRecebido[] movimentos) =>
        new(1, Ultimo, limite, DateTime.UtcNow, movimentos);

    [Fact]
    public void Pagina_completa_e_aplicada_e_conta_como_sincronizacao()
    {
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(102, M(101), M(102)));
        Assert.Equal((2, true, null), (c.Aplicaveis.Count, c.AlcancouOLimite, c.Defeito));
    }

    [Fact]
    public void Pagina_vazia_no_limite_e_ausencia_de_novidade()
    {
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(100));
        Assert.Equal((0, true, null), (c.Aplicaveis.Count, c.AlcancouOLimite, c.Defeito));
    }

    [Theory(DisplayName = "Página vazia com movimentos pendentes é defeito, e não sincronização")]
    [InlineData(false)]
    [InlineData(true)]
    public void Pagina_vazia_com_pendentes(bool nula)
    {
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(103) with { Movimentos = nula ? null : [] });
        Assert.Equal(("PAGINA_INCOMPLETA", false), (c.Defeito?.Codigo, c.AlcancouOLimite));
    }

    [Fact(DisplayName = "Página parcial é aplicada, mas não conta como sincronização")]
    public void Pagina_parcial()
    {
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(105, M(101), M(102)));
        Assert.Equal((2, false, null), (c.Aplicaveis.Count, c.AlcancouOLimite, c.Defeito));
    }

    [Theory(DisplayName = "Lacuna, repetição ou troca de ordem param na posição anterior")]
    [InlineData(1, 101, 103)]
    [InlineData(1, 101, 101)]
    [InlineData(0, 102, 101)]
    [InlineData(0, 100, 101)]
    public void Descontinuidade(int aplicaveis, long primeira, long segunda)
    {
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(103, M(primeira), M(segunda)));
        Assert.Equal((aplicaveis, false, "LACUNA_NA_SEQUENCIA"), (c.Aplicaveis.Count, c.AlcancouOLimite, c.Defeito?.Codigo));
    }

    [Fact]
    public void Movimento_alem_do_limite_declarado() =>
        Assert.Equal("LIMITE_INCOERENTE", ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(101, M(101), M(102))).Defeito?.Codigo);

    [Fact(DisplayName = "Origem que termina antes da posição processada foi restaurada ou trocada")]
    public void Origem_mais_curta() =>
        Assert.Equal(Defeito.HistoricoDivergente, ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(99)).Defeito?.Codigo);

    [Fact(DisplayName = "Origem restaurada que voltou a crescer é percebida pelo id do último movimento")]
    public void Origem_com_outro_historico()
    {
        var pagina = Pagina(102, M(101), M(102)) with { IdAnterior = Guid.NewGuid() };
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, pagina);
        Assert.Equal((0, Defeito.HistoricoDivergente), (c.Aplicaveis.Count, c.Defeito?.Codigo));
    }

    [Fact]
    public void Versao_desconhecida() =>
        Assert.Equal("VERSAO_DESCONHECIDA", ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(101, M(101)) with { Versao = 2 }).Defeito?.Codigo);

    public static TheoryData<MovimentoRecebido> Invalidos =>
    [
        M(102) with { Tipo = "OUTRO" }, M(102) with { Tipo = null }, M(102) with { Valor = 0 }, M(102) with { Valor = null },
        M(102) with { Valor = 1.001m }, M(102) with { ComercianteId = " " }, M(102) with { DataEfetiva = null }, M(102) with { Id = Guid.Empty },
    ];

    [Theory(DisplayName = "Conteúdo inválido para, e os movimentos anteriores são aplicados")]
    [MemberData(nameof(Invalidos), DisableDiscoveryEnumeration = true)]
    public void Conteudo_invalido(MovimentoRecebido invalido)
    {
        var c = ConferenciaDaPagina.Conferir(NaPosicao100, Pagina(102, M(101), invalido));
        Assert.Equal((1, "MOVIMENTO_INVALIDO"), (c.Aplicaveis.Count, c.Defeito?.Codigo));
    }

    [Theory(DisplayName = "RN-018: o estorno retira do total do original e nunca soma no oposto")]
    [InlineData(TipoMovimento.CREDITO, false, 10, 0)]
    [InlineData(TipoMovimento.DEBITO, false, 0, 10)]
    [InlineData(TipoMovimento.DEBITO, true, -10, 0)]
    [InlineData(TipoMovimento.CREDITO, true, 0, -10)]
    public void Efeito(TipoMovimento tipo, bool estorno, int creditos, int debitos)
    {
        var e = EfeitoNoDia.De(new Movimento(1, Guid.NewGuid(), "a", tipo, 10m, new(2026, 12, 1), estorno));
        Assert.Equal((creditos, debitos), (e.Creditos, e.Debitos));
    }
}
