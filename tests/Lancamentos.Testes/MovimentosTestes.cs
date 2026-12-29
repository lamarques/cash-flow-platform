using System.Net.Http.Json;
using System.Text.Json;
using Apoio;

namespace Lancamentos.Testes;

/// <summary>O lado de Lançamentos no contrato de integração: ordem, continuidade e limite seguro (ADR-0003).</summary>
public class MovimentosTestes(ServicoDeLancamentos servico) : IClassFixture<ServicoDeLancamentos>
{
    [Fact(DisplayName = "ADR-0003: com escrita e leitura simultâneas, nenhuma página tem lacuna e o estorno vem depois do original")]
    public async Task Sequencia_sem_lacunas()
    {
        var cancelamento = TestContext.Current.CancellationToken;
        var leitor = servico.CreateClient().Com(CredenciaisDeTeste.ServicoConsolidado());
        var escrita = Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            var comerciante = servico.NovoComerciante();
            for (var i = 0; i < 25; i++)
            {
                var id = await comerciante.RegistrarComSucesso("CREDITO", 1m);
                if (i % 3 == 0) await comerciante.Estornar(id);
                // Tentativas desfeitas não podem deixar lacuna.
                if (i % 5 == 0) await Task.WhenAll(comerciante.Estornar(id), comerciante.Estornar(id));
            }
        }));

        long posicao = 0;
        Guid? ultimo = null;
        var vistos = new HashSet<Guid>();
        while (true)
        {
            var terminou = escrita.IsCompleted;
            var pagina = await leitor.GetFromJsonAsync<JsonElement>($"/interno/v1/movimentos?depoisDe={posicao}&limite=20", cancelamento);
            Assert.Equal(ultimo?.ToString(), pagina.GetProperty("idAnterior").GetString());
            var limite = pagina.GetProperty("limiteSeguro").GetInt64();
            var movimentos = pagina.GetProperty("movimentos").EnumerateArray().ToList();
            Assert.Equal(Math.Min(20, limite - posicao), movimentos.Count);
            foreach (var m in movimentos)
            {
                Assert.Equal(++posicao, m.GetProperty("sequencia").GetInt64());
                ultimo = m.GetProperty("id").GetGuid();
                Assert.True(vistos.Add(ultimo.Value));
                if (m.GetProperty("estornoDe").ValueKind != JsonValueKind.Null)
                    Assert.Contains(m.GetProperty("estornoDe").GetGuid(), vistos);
            }
            if (terminou && posicao == limite) break;
        }
        await escrita;
        Assert.Equal(await servico.Banco.Obter<long>("select count(*) from lancamento"), posicao);
        Assert.Equal(posicao, await servico.Banco.Obter<long>("select ultima from controle_sequencia"));
    }
}
