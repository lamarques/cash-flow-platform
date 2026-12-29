namespace Sistema.Testes;

public class IntegracaoTestes(Plataforma plataforma) : IClassFixture<Plataforma>
{
    // Datas passadas, para que o teste valha em qualquer dia.
    private const string Dia1 = "2026-12-01", Dia2 = "2026-12-02", Dia3 = "2026-12-03";

    [Fact(DisplayName = "CA-005, CA-031: seis operações com o Consolidado parado, e a tabela do cenário de integridade depois")]
    public async Task Cenario_de_integridade()
    {
        var comerciante = plataforma.NovoComerciante();
        await comerciante.Registrar("CREDITO", 250, Dia1);
        var credito50 = await comerciante.Registrar("CREDITO", 50, Dia1);
        await comerciante.Registrar("DEBITO", 100, Dia1);
        await comerciante.Registrar("CREDITO", 150, Dia2);
        await comerciante.Registrar("DEBITO", 30, Dia2);
        await plataforma.EsperarConsolidacao();
        Assert.Equal([200, 150, 30, 120, 320], await comerciante.Saldo(Dia2));

        await plataforma.PararConsolidado();
        await comerciante.Registrar("CREDITO", 500, Dia3);
        await comerciante.Registrar("DEBITO", 500, Dia3);
        await comerciante.Registrar("CREDITO", 40, Dia1);
        await comerciante.Estornar(credito50);
        var incorreto = await comerciante.Registrar("CREDITO", 70, Dia3);
        await comerciante.Estornar(incorreto);
        Assert.Equal(11, (await comerciante.Historico(Dia1, Dia3)).Length);

        plataforma.LigarConsolidado();
        await plataforma.EsperarConsolidacao();
        Assert.Equal([0, 290, 100, 190, 190], await comerciante.Saldo(Dia1));
        Assert.Equal([190, 150, 30, 120, 310], await comerciante.Saldo(Dia2));
        Assert.Equal([310, 500, 500, 0, 310], await comerciante.Saldo(Dia3));

        var situacoes = (await comerciante.Historico(Dia1, Dia3)).GroupBy(i => i.GetProperty("situacao").GetString()!)
            .ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal((7, 2, 2), (situacoes["ATIVO"], situacoes["ESTORNADO"], situacoes["LANCAMENTO_DE_ESTORNO"]));
    }

    [Fact(DisplayName = "CA-006: o Consolidado cai e volta várias vezes durante registros e estornos")]
    public async Task Quedas_repetidas()
    {
        var comerciante = plataforma.NovoComerciante();
        decimal creditos = 0, debitos = 0;
        var escrita = Task.Run(async () =>
        {
            for (var i = 1; i <= 120; i++)
            {
                var id = await comerciante.Registrar(i % 2 == 0 ? "CREDITO" : "DEBITO", i, Dia1);
                if (i % 5 == 0) await comerciante.Estornar(id);
                else if (i % 2 == 0) creditos += i;
                else debitos += i;
            }
        });
        while (!escrita.IsCompleted)
        {
            await plataforma.PararConsolidado();
            await Task.Delay(50);
            plataforma.LigarConsolidado();
            await Task.Delay(100);
        }
        await escrita;
        await plataforma.EsperarConsolidacao();
        Assert.Equal([0, creditos, debitos, creditos - debitos, creditos - debitos], await comerciante.Saldo(Dia1));
    }

    [Fact(DisplayName = "CA-001, CA-018: atual, retroativo e estorno chegam ao saldo em até 5 segundos, sem carga")]
    public async Task Atraso_sem_carga()
    {
        var comerciante = plataforma.NovoComerciante();
        await plataforma.EsperarConsolidacao();
        await comerciante.Registrar("CREDITO", 10);
        Assert.InRange((await plataforma.EsperarConsolidacao()).TotalSeconds, 0, 5);
        var retroativo = await comerciante.Registrar("CREDITO", 10, Dia1);
        Assert.InRange((await plataforma.EsperarConsolidacao()).TotalSeconds, 0, 5);
        await comerciante.Estornar(retroativo);
        Assert.InRange((await plataforma.EsperarConsolidacao()).TotalSeconds, 0, 5);
        Assert.Equal([0, 0, 0, 0, 0], await comerciante.Saldo(Dia1));
    }
}
