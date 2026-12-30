using Consolidado.Api.Dominio;

namespace Consolidado.Api.Aplicacao;

public enum ResultadoDoCiclo
{
    /// <summary>Nada mais a buscar por enquanto.</summary>
    EmDia,
    /// <summary>Há mais movimentos. O próximo ciclo começa sem pausa.</summary>
    HaMais,
    /// <summary>Outra instância avançou, ou houve uma reconstrução. Nada foi gravado.</summary>
    PosicaoMudou,
    /// <summary>Movimento defeituoso. A projeção parou na última posição correta.</summary>
    Bloqueada,
}

/// <summary>
/// Um ciclo: lê a posição, busca, confere e avança. Não guarda nada em memória entre ciclos. Por isso, voltar de uma
/// queda, recuperar atraso e reconstruir usam este mesmo caminho.
/// </summary>
public sealed class Consolidador(IFonteDeMovimentos fonte, IProjecao projecao, ILogger<Consolidador> log)
{
    public const int TamanhoDaPagina = 500;

    public async Task<ResultadoDoCiclo> ExecutarCiclo(CancellationToken cancelamento)
    {
        var posicao = await projecao.LerPosicao(cancelamento);

        PaginaRecebida pagina;
        try
        {
            pagina = await fonte.Buscar(posicao.Posicao, TamanhoDaPagina, cancelamento);
        }
        catch (RespostaIlegivelException falha)
        {
            return await Gravar(new Avanco(posicao, [], null, null, new Defeito("RESPOSTA_ILEGIVEL", falha.Message)), cancelamento);
        }

        var conferida = ConferenciaDaPagina.Conferir(posicao, pagina);
        return await Gravar(new Avanco(posicao, conferida.Aplicaveis, pagina.LimiteSeguro,
            conferida.AlcancouOLimite ? pagina.LidoEm : null, conferida.Defeito), cancelamento);
    }

    private async Task<ResultadoDoCiclo> Gravar(Avanco avanco, CancellationToken cancelamento)
    {
        var resultado = await projecao.Avancar(avanco, cancelamento);

        if (resultado == ResultadoDoAvanco.TotalFicariaNegativo)
            // Divide até isolar o movimento. Os anteriores a ele são aplicados.
            return await Gravar(avanco.Movimentos.Count > 1
                ? avanco with { Movimentos = [.. avanco.Movimentos.Take(avanco.Movimentos.Count / 2)], Sincronizacao = null, Defeito = null }
                : avanco with { Movimentos = [], Sincronizacao = null, Defeito = new Defeito(Defeito.TotalNegativo,
                    $"O movimento {avanco.Movimentos[0].Sequencia} deixaria um total negativo.") }, cancelamento);

        if (resultado == ResultadoDoAvanco.PosicaoMudou)
        {
            log.LogInformation("Página descartada: a projeção não está mais na posição {Posicao} da geração {Geracao}",
                avanco.De.Posicao, avanco.De.Geracao);
            return ResultadoDoCiclo.PosicaoMudou;
        }

        if (avanco.Defeito is { } defeito)
        {
            log.LogError("Consolidação bloqueada depois da posição {Posicao}: {Codigo}. {Motivo}",
                avanco.De.Posicao + avanco.Movimentos.Count, defeito.Codigo, defeito.Motivo);
            return ResultadoDoCiclo.Bloqueada;
        }

        if (avanco.Movimentos.Count > 0)
            log.LogInformation("Consolidados {Quantidade} movimentos, até a posição {Posicao}",
                avanco.Movimentos.Count, avanco.De.Posicao + avanco.Movimentos.Count);
        return avanco.Sincronizacao is null ? ResultadoDoCiclo.HaMais : ResultadoDoCiclo.EmDia;
    }
}
