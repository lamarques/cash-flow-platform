using System.Collections.Concurrent;
using System.Net;
using Consolidado.Api.Aplicacao;
using Consolidado.Api.Dominio;

namespace Consolidado.Testes;

/// <summary>Ausência de perda e de repetição, com falhas, concorrência, bloqueio e reconstrução.</summary>
public class ConsolidacaoTestes
{
    private const string Dia = "2026-12-01";
    private static readonly CancellationToken Sem = CancellationToken.None;

    private static void Popular(OrigemSimulada origem, int quantidade, int semente = 1)
    {
        var sorteio = new Random(semente);
        var ativos = new List<Guid>();
        for (var i = 0; i < quantidade; i++)
            if (ativos.Count > 0 && sorteio.Next(5) == 0)
            {
                var escolhido = sorteio.Next(ativos.Count);
                origem.Estornar(ativos[escolhido]);
                ativos.RemoveAt(escolhido);
            }
            else
                ativos.Add(origem.Lancar(sorteio.Next(2) == 0 ? "CREDITO" : "DEBITO", sorteio.Next(1, 100000) / 100m,
                    $"2026-12-{sorteio.Next(1, 29):00}", $"c{sorteio.Next(4)}"));
    }

    [Fact(DisplayName = "RNF-004: páginas em sequência chegam aos totais calculados do razão")]
    public async Task Varias_paginas()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Popular(servico.Origem, 1700);
        Assert.Equal(ResultadoDoCiclo.HaMais, await servico.NovoConsolidador().ExecutarCiclo(Sem));
        // Durante a recuperação, o relatório não mostra um saldo parcial como se fosse uma sincronização.
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await servico.Consultar(Dia, "c0")).StatusCode);
        Assert.Equal(ResultadoDoCiclo.EmDia, await servico.Consolidar());
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
        Assert.Equal((1700, 0), ((await servico.Situacao()).PosicaoProcessada, (await servico.Situacao()).MovimentosPendentes));
    }

    [Fact(DisplayName = "RNF-004: quatro consolidadores disputam enquanto chegam movimentos, e cada um conta uma vez")]
    public async Task Consolidadores_concorrentes()
    {
        await using var servico = await ServicoConsolidado.Criar();
        var escrita = Task.Run(async () =>
        {
            for (var i = 0; i < 40; i++) { Popular(servico.Origem, 50, semente: i); await Task.Delay(10); }
        });
        var resultados = new ConcurrentBag<ResultadoDoCiclo>();
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            var consolidador = servico.NovoConsolidador();
            while (true)
            {
                var terminou = escrita.IsCompleted;
                var resultado = await consolidador.ExecutarCiclo(Sem);
                resultados.Add(resultado);
                if (terminou && resultado == ResultadoDoCiclo.EmDia) return;
            }
        })));
        await escrita;
        Assert.Contains(ResultadoDoCiclo.PosicaoMudou, resultados); // houve disputa de fato
        Assert.DoesNotContain(ResultadoDoCiclo.Bloqueada, resultados);
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    [Fact(DisplayName = "CA-006: conexão derrubada no meio da transação não grava nada, e o ciclo seguinte recupera")]
    public async Task Queda_antes_da_confirmacao()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Popular(servico.Origem, 300);
        // O gatilho derruba a própria conexão depois de mudar a posição e parte dos totais.
        await servico.Banco.Executar("""
            create function derrubar() returns trigger language plpgsql security definer as
              'begin perform pg_terminate_backend(pg_backend_pid()); return null; end';
            create trigger derrubar after update on total_diario execute function derrubar();
            """);
        await Assert.ThrowsAnyAsync<Exception>(() => servico.NovoConsolidador().ExecutarCiclo(Sem));
        Assert.Equal(0, (await servico.Situacao()).PosicaoProcessada);
        Assert.Equal("", await servico.Totais());

        await servico.Banco.Executar("drop trigger derrubar on total_diario");
        await servico.Consolidar();
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    [Fact(DisplayName = "CA-006: se a confirmação ocorreu e a resposta se perdeu, repetir a página não repete o efeito")]
    public async Task Queda_depois_da_confirmacao()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Popular(servico.Origem, 300);
        var inicio = await servico.Projecao.LerPosicao(Sem);
        await servico.Consolidar();
        var conferida = ConferenciaDaPagina.Conferir(inicio, await servico.Origem.Buscar(0, 500, Sem));
        var repeticao = new Avanco(inicio, conferida.Aplicaveis, 300, DateTime.UtcNow, null);
        Assert.Equal(ResultadoDoAvanco.PosicaoMudou, await servico.Projecao.Avancar(repeticao, Sem));
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    [Fact(DisplayName = "Página vazia com pendentes bloqueia, não atualiza a sincronização e se recupera sozinha")]
    public async Task Pagina_vazia_com_pendentes()
    {
        await using var servico = await ServicoConsolidado.Criar();
        servico.Origem.Lancar("CREDITO", 10, Dia);
        await servico.Consolidar();
        var sincronizada = (await servico.Situacao()).UltimaSincronizacao;

        servico.Origem.Lancar("CREDITO", 5, Dia);
        servico.Origem.Alterar = p => p with { Movimentos = [] };
        Assert.Equal(ResultadoDoCiclo.Bloqueada, await servico.Consolidar());
        var situacao = await servico.Situacao();
        Assert.Equal(("BLOQUEADA", "PAGINA_INCOMPLETA", 1, 1),
            (situacao.Estado, situacao.Bloqueio?.Codigo, situacao.PosicaoProcessada, situacao.MovimentosPendentes));
        Assert.Equal(sincronizada, situacao.UltimaSincronizacao);

        servico.Origem.Alterar = p => p;
        Assert.Equal(ResultadoDoCiclo.EmDia, await servico.Consolidar());
        Assert.Equal(("NORMAL", null), ((await servico.Situacao()).Estado, (await servico.Situacao()).Bloqueio));
        Assert.Equal([0, 15, 0, 15, 15], await servico.Saldo(Dia));
    }

    [Fact(DisplayName = "ADR-0010: defeito no meio da página aplica os anteriores, para, mantém o relatório e retoma")]
    public async Task Movimento_defeituoso()
    {
        await using var servico = await ServicoConsolidado.Criar();
        await servico.Consolidar();
        for (var i = 0; i < 10; i++) servico.Origem.Lancar("CREDITO", 1, Dia);
        servico.Origem.Alterar = p => p with
        {
            Movimentos = [.. p.Movimentos!.Select(m => m.Sequencia == 7 ? m with { Tipo = "PIX" } : m)],
        };
        Assert.Equal(ResultadoDoCiclo.Bloqueada, await servico.Consolidar());
        Assert.Equal(ResultadoDoCiclo.Bloqueada, await servico.Consolidar());
        Assert.Equal((6, "MOVIMENTO_INVALIDO"),
            ((await servico.Situacao()).PosicaoProcessada, (await servico.Situacao()).Bloqueio?.Codigo));
        Assert.Equal([0, 6, 0, 6, 6], await servico.Saldo(Dia));

        servico.Origem.Alterar = p => p;
        await servico.Consolidar();
        Assert.Equal([0, 10, 0, 10, 10], await servico.Saldo(Dia));
    }

    [Fact(DisplayName = "ADR-0010: movimento que deixaria um total negativo é isolado, e nada depois dele é aplicado")]
    public async Task Total_negativo()
    {
        await using var servico = await ServicoConsolidado.Criar();
        for (var i = 0; i < 6; i++) servico.Origem.Lancar("CREDITO", 1, Dia);
        servico.Origem.Lancar("DEBITO", 50, "2026-12-02", estornoDe: Guid.NewGuid());
        for (var i = 0; i < 6; i++) servico.Origem.Lancar("CREDITO", 1, Dia);
        Assert.Equal(ResultadoDoCiclo.Bloqueada, await servico.Consolidar());
        Assert.Equal((6, Defeito.TotalNegativo),
            ((await servico.Situacao()).PosicaoProcessada, (await servico.Situacao()).Bloqueio?.Codigo));
        Assert.Equal($"a {Dia} 6 0", await servico.Totais());
    }

    [Fact(DisplayName = "Reconstrução: chega aos mesmos totais, com o relatório em 503 até terminar")]
    public async Task Reconstrucao()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Popular(servico.Origem, 900);
        await servico.Consolidar();
        await servico.Banco.Executar("update total_diario set creditos = creditos + 1");

        Assert.Equal(ResultadoDaReconstrucao.Iniciada, await servico.Projecao.Reconstruir(false));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await servico.Consultar(Dia, "c0")).StatusCode);
        await servico.Consolidar();
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    [Fact(DisplayName = "Reconstrução exclusiva: quem leu a posição antes não grava, mesmo que a projeção volte à mesma posição")]
    public async Task Consumidor_atrasado()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Popular(servico.Origem, 100);
        await servico.Consolidar();
        Popular(servico.Origem, 50, semente: 2);

        // Este consumidor lê a posição 100, busca a página e fica parado antes de gravar.
        var fonte = new FonteComPausa(servico.Origem);
        var atrasado = Task.Run(() => servico.NovoConsolidador(fonte).ExecutarCiclo(Sem));
        await fonte.Buscou;

        // Enquanto isso, a projeção é reconstruída e outro consumidor a leva de novo à posição 100.
        await servico.Projecao.Reconstruir(false);
        servico.Origem.Alterar = p => p with { Movimentos = [.. p.Movimentos!.Take(100)] };
        await servico.NovoConsolidador().ExecutarCiclo(Sem);
        servico.Origem.Alterar = p => p;
        Assert.Equal(100, (await servico.Situacao()).PosicaoProcessada);

        fonte.Continuar();
        Assert.Equal(ResultadoDoCiclo.PosicaoMudou, await atrasado);
        Assert.Equal(100, (await servico.Situacao()).PosicaoProcessada);
        // A data de uma leitura anterior à reconstrução também não vale como sincronização.
        Assert.Null((await servico.Situacao()).UltimaSincronizacao);

        await servico.Consolidar();
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    [Fact(DisplayName = "Reconstrução exclusiva: repetida durante a consolidação de três instâncias, não perde nem repete")]
    public async Task Reconstrucao_sob_disputa()
    {
        await using var servico = await ServicoConsolidado.Criar();
        Popular(servico.Origem, 3000);
        using var fim = new CancellationTokenSource();
        var consolidadores = Enumerable.Range(0, 3).Select(_ => Task.Run(async () =>
        {
            while (!fim.IsCancellationRequested)
                Assert.NotEqual(ResultadoDoCiclo.Bloqueada, await servico.NovoConsolidador().ExecutarCiclo(Sem));
        })).ToArray();
        for (var i = 0; i < 15; i++)
        {
            await Task.Delay(20 + i * 5);
            await servico.Projecao.Reconstruir(false);
        }
        await fim.CancelAsync();
        await Task.WhenAll(consolidadores);
        await servico.Consolidar();
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    [Theory(DisplayName = "Origem restaurada: a consolidação para, e a reconstrução exige aceitar a perda")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Origem_restaurada(bool voltouACrescer)
    {
        await using var servico = await ServicoConsolidado.Criar();
        for (var i = 0; i < 10; i++) servico.Origem.Lancar("CREDITO", 1, Dia);
        await servico.Consolidar();

        servico.Origem.RestaurarPara(7);
        // Com novos registros, a origem passa da posição processada. Só o id do último movimento revela a troca.
        for (var i = 0; voltouACrescer && i < 5; i++) servico.Origem.Lancar("CREDITO", 100, Dia);

        Assert.Equal(ResultadoDoCiclo.Bloqueada, await servico.Consolidar());
        Assert.Equal(Defeito.HistoricoDivergente, (await servico.Situacao()).Bloqueio?.Codigo);
        Assert.Equal([0, 10, 0, 10, 10], await servico.Saldo(Dia)); // a evidência do que se perdeu continua lá

        Assert.Equal(ResultadoDaReconstrucao.RecusadaPorHistoricoDivergente, await servico.Projecao.Reconstruir(false));
        Assert.Equal([0, 10, 0, 10, 10], await servico.Saldo(Dia));

        Assert.Equal(ResultadoDaReconstrucao.Iniciada, await servico.Projecao.Reconstruir(true));
        await servico.Consolidar();
        // Reconstruir faz a projeção concordar com a origem. Não traz de volta o que a origem perdeu.
        Assert.Equal(servico.Origem.TotaisEsperados(), await servico.Totais());
    }

    private sealed class FonteComPausa(IFonteDeMovimentos origem) : IFonteDeMovimentos
    {
        private readonly TaskCompletionSource _buscou = new(), _continuar = new();
        public Task Buscou => _buscou.Task;
        public void Continuar() => _continuar.SetResult();

        public async Task<PaginaRecebida> Buscar(long depoisDe, int limite, CancellationToken cancelamento)
        {
            var pagina = await origem.Buscar(depoisDe, limite, cancelamento);
            _buscou.SetResult();
            await _continuar.Task;
            return pagina;
        }
    }
}
