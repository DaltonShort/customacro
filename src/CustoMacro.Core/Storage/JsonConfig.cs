using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using CustoMacro.Core.Input;

namespace CustoMacro.Core.Storage;

public static class JsonConfig
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new KeyJsonConverter(), new KeyChordJsonConverter(), new JsonStringEnumConverter() },
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException("JSON was null.");

    private sealed class KeyJsonConverter : JsonConverter<Key>
    {
        public override Key Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            KeyInfo.TryParse(reader.GetString(), out var key) ? key : throw new JsonException($"Unknown key '{reader.GetString()}'.");

        public override void Write(Utf8JsonWriter writer, Key value, JsonSerializerOptions options) =>
            writer.WriteStringValue(KeyInfo.GetName(value));
    }

    private sealed class KeyChordJsonConverter : JsonConverter<KeyChord>
    {
        public override KeyChord Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            KeyChord.TryParse(reader.GetString(), out var chord) ? chord : throw new JsonException($"Invalid hotkey '{reader.GetString()}'.");

        public override void Write(Utf8JsonWriter writer, KeyChord value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
