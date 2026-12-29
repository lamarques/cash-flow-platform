using System.Globalization;
using Plataforma.Web;

namespace Lancamentos.Api.Dominio;

/// <summary>O pedido como foi recebido, antes de qualquer interpretação. O valor é o texto do número JSON.</summary>
public sealed record PedidoDeLancamento(string? Tipo, string? Valor, string? DataEfetiva, string? Descricao)
{
    public const int TamanhoMaximoDaDescricao = 500;

    /// <summary>Aplica as regras de RF-001. Devolve o lançamento pronto para gravar ou o motivo da recusa.</summary>
    public (NovoLancamento? Novo, Recusa? Recusa) Validar(string comercianteId, DateOnly hoje)
    {
        // Comparação exata: Enum.TryParse aceitaria "0" ou "credito, debito".
        TipoLancamento? tipo = Tipo switch
        {
            nameof(TipoLancamento.CREDITO) => TipoLancamento.CREDITO,
            nameof(TipoLancamento.DEBITO) => TipoLancamento.DEBITO,
            _ => null,
        };
        if (tipo is null) return (null, Recusas.TipoInvalido);

        var (valor, recusaDoValor) = ValorInformado.Interpretar(Valor);
        if (recusaDoValor is not null) return (null, recusaDoValor);

        var data = hoje;
        if (DataEfetiva is not null &&
            !DateOnly.TryParseExact(DataEfetiva, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out data))
            return (null, Recusas.DataInvalida);
        if (data > hoje) return (null, Recusas.DataFutura);

        if (Descricao?.Length > TamanhoMaximoDaDescricao || Descricao?.Contains('\0') == true)
            return (null, Recusas.DescricaoInvalida);

        return (new NovoLancamento(Guid.CreateVersion7(), comercianteId, tipo.Value, valor, data, Descricao, null), null);
    }
}
