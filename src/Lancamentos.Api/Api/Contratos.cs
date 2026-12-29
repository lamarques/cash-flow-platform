using System.Text.Json;
using Lancamentos.Api.Aplicacao;
using Lancamentos.Api.Dominio;

namespace Lancamentos.Api.Api;

/// <summary>O valor fica como elemento JSON para que o texto original do número seja preservado.</summary>
public sealed record CorpoDoLancamento(string? Tipo, JsonElement? Valor, string? DataEfetiva, string? Descricao)
{
    public PedidoDeLancamento ParaPedido() =>
        new(Tipo, Valor is { ValueKind: not JsonValueKind.Null } v ? v.GetRawText() : null, DataEfetiva, Descricao);
}

/// <summary>
/// Resposta do registro e do estorno. <c>Situacao</c> é a do momento da confirmação, igual em todo reenvio.
/// A situação atual está na consulta.
/// </summary>
public sealed record LancamentoRegistrado(
    Guid Id, string Tipo, decimal Valor, DateOnly DataEfetiva, string? Descricao, DateTime RegistradoEm,
    string Situacao, Guid? EstornoDe)
{
    public static LancamentoRegistrado De(Lancamento l) => new(l.Id, l.Tipo.ToString(), l.Valor, l.DataEfetiva,
        l.Descricao, l.RegistradoEm, l.SituacaoNoRegistro.ToString(), l.EstornoDe);
}

public sealed record LancamentoConsultado(
    Guid Id, string Tipo, decimal Valor, DateOnly DataEfetiva, string? Descricao, DateTime RegistradoEm,
    string Situacao, Guid? EstornoDe, Guid? EstornadoPor)
{
    public static LancamentoConsultado De(LancamentoNoHistorico h) => new(h.Lancamento.Id, h.Lancamento.Tipo.ToString(),
        h.Lancamento.Valor, h.Lancamento.DataEfetiva, h.Lancamento.Descricao, h.Lancamento.RegistradoEm,
        h.Situacao.ToString(), h.Lancamento.EstornoDe, h.EstornadoPor);
}

public sealed record PaginaDeLancamentos(IReadOnlyList<LancamentoConsultado> Itens, string? ProximoCursor);

/// <summary>Contrato de integração, versão 1. Mudança de significado ou remoção de campo exige outra versão.</summary>
public sealed record PaginaDeIntegracao(
    int Versao, Guid? IdAnterior, long LimiteSeguro, DateTime LidoEm, IReadOnlyList<MovimentoDeIntegracao> Movimentos)
{
    public static PaginaDeIntegracao De(PaginaDeMovimentos p) =>
        new(1, p.IdAnterior, p.LimiteSeguro, p.LidoEm, [.. p.Movimentos.Select(MovimentoDeIntegracao.De)]);
}

/// <summary>Só o que a consolidação usa. A descrição, por exemplo, não sai do serviço.</summary>
public sealed record MovimentoDeIntegracao(
    long Sequencia, Guid Id, string ComercianteId, string Tipo, decimal Valor, DateOnly DataEfetiva, Guid? EstornoDe)
{
    public static MovimentoDeIntegracao De(MovimentoNumerado m) => new(m.Sequencia, m.Lancamento.Id,
        m.Lancamento.ComercianteId, m.Lancamento.Tipo.ToString(), m.Lancamento.Valor, m.Lancamento.DataEfetiva,
        m.Lancamento.EstornoDe);
}
