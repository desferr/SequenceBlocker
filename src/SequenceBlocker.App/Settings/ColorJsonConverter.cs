using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SequenceBlocker.App.Settings;

internal sealed class ColorJsonConverter : JsonConverter<Color>
{
    public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (text is { Length: 9 } && text[0] == '#' && uint.TryParse(text.AsSpan(1), NumberStyles.HexNumber, null, out uint argb)) return Color.FromArgb(unchecked((int)argb));
        throw new JsonException($"Bad color: {text}");
    }

    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) => writer.WriteStringValue($"#{value.ToArgb():X8}");
}