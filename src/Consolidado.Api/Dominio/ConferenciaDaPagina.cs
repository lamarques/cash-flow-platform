namespace Consolidado.Api.Dominio;

/// <summary>A página como chegou. Tudo é opcional, porque nada foi conferido ainda.</summary>
public sealed record PaginaRecebida(
    int Versao, Guid? IdAnterior, long LimiteSeguro, DateTime LidoEm, IReadOnlyList<MovimentoRecebido>? Movimentos);

public sealed record MovimentoRecebido(
    long Sequencia, Guid Id, string? ComercianteId, string? Tipo, decimal? Valor, DateOnly? DataEfetiva, Guid? EstornoDe);

/// <param name="Aplicaveis">Movimentos contínuos a partir da posição. Vêm antes do defeito, se houver um.</param>
/// <param name="AlcancouOLimite">Verdadeiro só se nada confirmado até a leitura ficou de fora.</param>
public sealed record PaginaConferida(IReadOnlyList<Movimento> Aplicaveis, bool AlcancouOLimite, Defeito? Defeito);

/// <summary>
/// Decide o que pode ser aplicado. O Consolidado não confia na página: confere se ela continua o mesmo histórico,
/// se não tem lacuna e se está completa em relação ao limite que ela mesma declara.
/// </summary>
public static class ConferenciaDaPagina
{
    public const int VersaoConhecida = 1;

    public static PaginaConferida Conferir(PosicaoDaProjecao posicao, PaginaRecebida pagina)
    {
        if (pagina.Versao != VersaoConhecida)
            return Parar("VERSAO_DESCONHECIDA", $"A página tem versão {pagina.Versao}. Esperada: {VersaoConhecida}.");

        // O histórico de origem tem de conter a posição já processada, com o mesmo movimento nela.
        if (pagina.LimiteSeguro < posicao.Posicao)
            return Parar(Defeito.HistoricoDivergente,
                $"A origem termina em {pagina.LimiteSeguro}, antes da posição processada {posicao.Posicao}. " +
                "O banco de Lançamentos pode ter sido restaurado para um ponto anterior.");
        if (posicao.Posicao > 0 && pagina.IdAnterior != posicao.UltimoMovimento)
            return Parar(Defeito.HistoricoDivergente,
                $"O movimento {posicao.Posicao} da origem não é o que foi processado. " +
                "O banco de Lançamentos pode ter sido restaurado e recebido novos registros.");

        var movimentos = pagina.Movimentos ?? [];
        // Vazia, mas com movimentos confirmados depois da posição: não é "sem novidade", é uma página incompleta.
        if (movimentos.Count == 0 && pagina.LimiteSeguro > posicao.Posicao)
            return Parar("PAGINA_INCOMPLETA",
                $"A página veio vazia, mas a origem declara movimentos até {pagina.LimiteSeguro}.");

        var aplicaveis = new List<Movimento>(movimentos.Count);
        var esperada = posicao.Posicao;
        foreach (var recebido in movimentos)
        {
            esperada++;
            if (recebido.Sequencia != esperada)
                return Parar("LACUNA_NA_SEQUENCIA", $"Esperado o movimento {esperada}, recebido o {recebido.Sequencia}.", aplicaveis);
            if (recebido.Sequencia > pagina.LimiteSeguro)
                return Parar("LIMITE_INCOERENTE",
                    $"O movimento {recebido.Sequencia} passa do limite declarado, {pagina.LimiteSeguro}.", aplicaveis);
            if (Interpretar(recebido) is not { } movimento)
                return Parar("MOVIMENTO_INVALIDO", $"O movimento {recebido.Sequencia} tem conteúdo inválido.", aplicaveis);
            aplicaveis.Add(movimento);
        }

        // Uma página parcial e contínua é aceita, e a busca segue. Ela só não conta como sincronização.
        return new PaginaConferida(aplicaveis, AlcancouOLimite: esperada == pagina.LimiteSeguro, null);
    }

    private static PaginaConferida Parar(string codigo, string motivo, IReadOnlyList<Movimento>? aplicaveis = null) =>
        new(aplicaveis ?? [], AlcancouOLimite: false, new Defeito(codigo, motivo));

    private static Movimento? Interpretar(MovimentoRecebido m)
    {
        TipoMovimento? tipo = m.Tipo switch
        {
            nameof(TipoMovimento.CREDITO) => TipoMovimento.CREDITO,
            nameof(TipoMovimento.DEBITO) => TipoMovimento.DEBITO,
            _ => null,
        };
        return tipo is null || m.Id == Guid.Empty || string.IsNullOrWhiteSpace(m.ComercianteId) || m.DataEfetiva is null
               || m.Valor is not > 0 || decimal.Round(m.Valor.Value, 2) != m.Valor
            ? null
            : new Movimento(m.Sequencia, m.Id, m.ComercianteId, tipo.Value, m.Valor.Value, m.DataEfetiva.Value,
                EhEstorno: m.EstornoDe is not null);
    }
}
