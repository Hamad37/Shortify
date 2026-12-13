using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shortify.API;

internal sealed class OffsetDateTimeConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTimeOffset(out var value))
            throw new JsonException();

        // The default reader assumes the server's time zone when the offset is missing.
        var text = reader.GetString()!;
        if (!text.EndsWith('Z') && text.AsSpan(10).IndexOfAny('+', '-') < 0)
            throw new JsonException();

        return value;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
