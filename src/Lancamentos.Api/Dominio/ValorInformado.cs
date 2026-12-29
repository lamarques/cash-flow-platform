using System.Globalization;
using System.Text.RegularExpressions;
using Plataforma.Web;

namespace Lancamentos.Api.Dominio;

/// <summary>
/// Interpreta o valor a partir do texto enviado. Converter antes para decimal arredondaria em silêncio um número
/// com mais de 28 dígitos, o que RN-010 proíbe.
/// </summary>
public static partial class ValorInformado
{
    /// <summary>Limite técnico, e não regra de negócio: garante que as somas caibam no tipo decimal.</summary>
    public const decimal Maximo = 999_999_999_999.99m;

    [GeneratedRegex(@"^(-?)0*([0-9]+)(?:\.([0-9]*?)0*)?$")]
    private static partial Regex Formato();

    private const int TamanhoMaximo = 64;

    private static Match? Analisar(string? texto) =>
        texto is { Length: <= TamanhoMaximo } && Formato().Match(texto) is { Success: true } partes ? partes : null;

    public static (decimal Valor, Recusa? Recusa) Interpretar(string? texto)
    {
        if (Analisar(texto) is not { } partes)
            return (0, Recusas.ValorInvalido);
        if (partes.Groups[3].Length > 2)
            return (0, Recusas.ValorComPrecisaoExcessiva);
        if (partes.Groups[1].Length > 0 || partes.Groups[2].Length > 12)
            return (0, Recusas.ValorInvalido);

        var valor = decimal.Parse($"{partes.Groups[2].Value}.{partes.Groups[3].Value}0", CultureInfo.InvariantCulture);
        return valor is > 0 and <= Maximo ? (valor, null) : (0, Recusas.ValorInvalido);
    }

    /// <summary>10, 10.0 e 10.00 são o mesmo valor para reconhecer um reenvio.</summary>
    public static string? Normalizar(string? texto)
    {
        if (Analisar(texto) is not { } partes) return texto;
        var casas = partes.Groups[3].Value;
        return partes.Groups[1].Value + partes.Groups[2].Value + (casas.Length > 0 ? "." + casas : "");
    }
}
