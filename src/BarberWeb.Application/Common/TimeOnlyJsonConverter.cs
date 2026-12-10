using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BarberWeb.Application.Common;

/// <summary>
/// Aceita horários como "HH:mm" (ex.: "20:00"), além de "HH:mm:ss". O conversor padrão do
/// System.Text.Json exige os segundos e rejeita "20:00". A escrita mantém "HH:mm:ss".
/// </summary>
public sealed class TimeOnlyJsonConverter : JsonConverter<TimeOnly>
{
    private static readonly string[] Formats = ["HH:mm", "HH:mm:ss", "HH:mm:ss.FFFFFFF"];

    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Time must be a string in the format HH:mm.");

        var value = reader.GetString();
        if (TimeOnly.TryParseExact(value, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return time;

        throw new JsonException($"'{value}' is not a valid time. Use the format HH:mm (e.g. 14:30).");
    }

    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString("HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture));
}
