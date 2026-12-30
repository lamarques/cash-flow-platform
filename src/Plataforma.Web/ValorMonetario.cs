using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Plataforma.Web;

/// <summary>Escreve valores sempre com duas casas (0.00, 150.00), sem passar por ponto flutuante.</summary>
public sealed class ValorMonetario : JsonConverter<decimal>
{
    public override decimal Read(ref Utf8JsonReader leitor, Type tipo, JsonSerializerOptions opcoes) => leitor.GetDecimal();

    public override void Write(Utf8JsonWriter escritor, decimal valor, JsonSerializerOptions opcoes) =>
        escritor.WriteRawValue(valor.ToString("0.00", CultureInfo.InvariantCulture));
}
