// File: Infrastructure/Json/FlexibleTimeSpanJsonConverter.cs
using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Brasa.Infrastructure.Json;

/// <summary>
/// Serializes and deserializes <see cref="TimeSpan"/> values supporting both <c>HH:mm</c> and <c>HH:mm:ss</c> formats.
/// </summary>
public sealed class FlexibleTimeSpanJsonConverter : JsonConverter<TimeSpan>
{
    private static readonly string[] AcceptedFormats = { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss", @"c" };

    /// <inheritdoc />
    public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Expected string value for TimeSpan.");
        }

        string? raw = reader.GetString();
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new JsonException("TimeSpan value cannot be empty.");
        }

        if (TimeSpan.TryParseExact(raw.Trim(), AcceptedFormats, CultureInfo.InvariantCulture, out TimeSpan parsed) ||
            TimeSpan.TryParse(raw.Trim(), CultureInfo.InvariantCulture, out parsed))
        {
            return parsed;
        }

        throw new JsonException($"Invalid TimeSpan format '{raw}'. Expected HH:mm or HH:mm:ss.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)
    {
        string formatted = value.Seconds == 0 && value.Days == 0
            ? value.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
            : value.ToString("c", CultureInfo.InvariantCulture);

        writer.WriteStringValue(formatted);
    }
}
