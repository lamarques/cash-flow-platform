using System.Security.Cryptography;
using System.Text.Json;

namespace Lancamentos.Api.Dominio;

/// <summary>
/// Resumo do pedido como enviado, para distinguir reenvio de conflito (DEC-023). A data ausente continua ausente:
/// reenviar depois da meia-noite um pedido sem data não gera conflito.
/// </summary>
public static class ImpressaoDoPedido
{
    // A lista em JSON separa os campos sem ambiguidade, qualquer que seja o conteúdo da descrição.
    public static byte[] DeLancamento(PedidoDeLancamento p) =>
        Resumir("LANCAMENTO", p.Tipo, ValorInformado.Normalizar(p.Valor), p.DataEfetiva, p.Descricao);

    public static byte[] DeEstorno(Guid original) => Resumir("ESTORNO", original.ToString());

    private static byte[] Resumir(params string?[] campos) =>
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(campos));
}
