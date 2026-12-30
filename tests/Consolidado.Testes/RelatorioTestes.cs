using System.Net;
using System.Text.Json;

namespace Consolidado.Testes;

public class RelatorioTestes
{
    private const string Dia1 = "2026-12-01", Dia2 = "2026-12-02", Dia3 = "2026-12-03";

    /// <summary>A situação inicial do exemplo das regras de negócio.</summary>
    private static async Task<(ServicoConsolidado Servico, Guid Credito50, Guid Debito100)> Exemplo()
    {
        var servico = await ServicoConsolidado.Criar();
        servico.Origem.Lancar("CREDITO", 250, Dia1);
        var credito50 = servico.Origem.Lancar("CREDITO", 50, Dia1);
        var debito100 = servico.Origem.Lancar("DEBITO", 100, Dia1);
        servico.Origem.Lancar("CREDITO", 100, Dia2);
        servico.Origem.Lancar("CREDITO", 50, Dia2);
        servico.Origem.Lancar("DEBITO", 30, Dia2);
        await servico.Consolidar();
        return (servico, credito50, debito100);
    }

    [Fact(DisplayName = "CA-003, CA-004, CA-009, CA-029, CA-035: parcelas do relatório, dia a dia")]
    public async Task Parcelas()
    {
        var (servico, _, _) = await Exemplo();
        await using var _ = servico;
        Assert.Equal([0, 0, 0, 0, 0], await servico.Saldo("2026-11-30"));
        Assert.Equal([0, 300, 100, 200, 200], await servico.Saldo(Dia1));
        Assert.Equal([200, 150, 30, 120, 320], await servico.Saldo(Dia2));
        Assert.Equal([320, 0, 0, 0, 320], await servico.Saldo(Dia3));
        Assert.Contains("\"totalDebitos\":0.00", await (await servico.Consultar(Dia3)).Content.ReadAsStringAsync());
    }

    [Fact(DisplayName = "CA-016: crédito retroativo muda o resultado de um dia e o acumulado dos seguintes")]
    public async Task Retroativo()
    {
        var (servico, _, _) = await Exemplo();
        await using var _ = servico;
        servico.Origem.Lancar("CREDITO", 40, Dia1);
        await servico.Consolidar();
        Assert.Equal([0, 340, 100, 240, 240], await servico.Saldo(Dia1));
        Assert.Equal([240, 150, 30, 120, 360], await servico.Saldo(Dia2));
        Assert.Equal([360, 0, 0, 0, 360], await servico.Saldo(Dia3));
    }

    [Theory(DisplayName = "CA-017, CA-027: estorno de crédito e de débito")]
    [InlineData(true, new[] { 250, 100, 150, 150 }, 270)]
    [InlineData(false, new[] { 300, 0, 300, 300 }, 420)]
    public async Task Estornos(bool credito, int[] dia1, int acumuladoSeguinte)
    {
        var (servico, credito50, debito100) = await Exemplo();
        await using var _ = servico;
        servico.Origem.Estornar(credito ? credito50 : debito100);
        await servico.Consolidar();
        Assert.Equal(dia1.Select(v => (decimal)v).Prepend(0), await servico.Saldo(Dia1));
        Assert.Equal([dia1[3], 150, 30, 120, acumuladoSeguinte], await servico.Saldo(Dia2));
        Assert.Equal([acumuladoSeguinte, 0, 0, 0, acumuladoSeguinte], await servico.Saldo(Dia3));
    }

    [Fact(DisplayName = "CA-020: correção no mesmo dia mostra só o lançamento correto")]
    public async Task Correcao_no_mesmo_dia()
    {
        await using var servico = await ServicoConsolidado.Criar();
        servico.Origem.Estornar(servico.Origem.Lancar("CREDITO", 1000, Dia1));
        servico.Origem.Lancar("CREDITO", 100, Dia1);
        await servico.Consolidar();
        Assert.Equal([0, 100, 0, 100, 100], await servico.Saldo(Dia1));
    }

    [Fact(DisplayName = "CA-013, DEC-028: antes da primeira sincronização responde 503, e depois informa a data e o aviso")]
    public async Task Ultima_sincronizacao()
    {
        await using var servico = await ServicoConsolidado.Criar();
        var antes = await servico.Consultar(Dia1);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, antes.StatusCode);
        Assert.Contains("CONSOLIDADO_EM_CONSTRUCAO", await antes.Content.ReadAsStringAsync());

        await servico.Consolidar();
        var json = JsonDocument.Parse(await (await servico.Consultar(Dia1)).Content.ReadAsStringAsync()).RootElement;
        Assert.InRange(json.GetProperty("ultimaSincronizacao").GetDateTime(), DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        Assert.Contains("podem ainda não constar", json.GetProperty("aviso").GetString());
    }

    [Fact]
    public async Task Data_invalida_e_recusada()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Assert.Equal(HttpStatusCode.BadRequest, (await servico.Consultar("01-12-2026")).StatusCode);
    }
}
