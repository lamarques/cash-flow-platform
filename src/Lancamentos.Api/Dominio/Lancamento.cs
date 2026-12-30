namespace Lancamentos.Api.Dominio;

public enum TipoLancamento { CREDITO, DEBITO }

/// <summary>RN-021. A situação é deduzida da existência de um estorno. Nunca é gravada.</summary>
public enum Situacao { ATIVO, ESTORNADO, LANCAMENTO_DE_ESTORNO }

/// <summary>Um fato do razão. Depois de confirmado, nada aqui muda (RN-008).</summary>
public sealed record Lancamento(
    Guid Id,
    string ComercianteId,
    TipoLancamento Tipo,
    decimal Valor,
    DateOnly DataEfetiva,
    DateTime RegistradoEm,
    string? Descricao,
    Guid? EstornoDe)
{
    public bool EhEstorno => EstornoDe is not null;

    /// <summary>
    /// Situação no momento em que o registro foi confirmado. É a única que a resposta do registro pode informar
    /// sem mudar entre a primeira resposta e um reenvio (RF-001 com DEC-023).
    /// </summary>
    public Situacao SituacaoNoRegistro => EhEstorno ? Situacao.LANCAMENTO_DE_ESTORNO : Situacao.ATIVO;
}

/// <summary>Um lançamento como aparece no histórico, com a situação atual e o vínculo com o estorno.</summary>
public sealed record LancamentoNoHistorico(Lancamento Lancamento, Guid? EstornadoPor)
{
    public Situacao Situacao =>
        EstornadoPor is not null ? Situacao.ESTORNADO : Lancamento.SituacaoNoRegistro;
}

/// <summary>O que será gravado. A sequência e o momento do registro são atribuídos pelo banco.</summary>
public sealed record NovoLancamento(
    Guid Id,
    string ComercianteId,
    TipoLancamento Tipo,
    decimal Valor,
    DateOnly DataEfetiva,
    string? Descricao,
    Guid? EstornoDe)
{
    /// <summary>Estorno integral: mesmo valor, tipo oposto, data efetiva do original (RN-008, RN-015, RN-022).</summary>
    public static NovoLancamento EstornoDoLancamento(Lancamento original) => new(
        Guid.CreateVersion7(),
        original.ComercianteId,
        original.Tipo == TipoLancamento.CREDITO ? TipoLancamento.DEBITO : TipoLancamento.CREDITO,
        original.Valor,
        original.DataEfetiva,
        Descricao: null,
        EstornoDe: original.Id);
}
