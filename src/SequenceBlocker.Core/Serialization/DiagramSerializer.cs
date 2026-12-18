using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model;

namespace SequenceBlocker.Core.Serialization;

public static class DiagramSerializer
{
    public const int CurrentFormatVersion = 1;
    public const string FileExtension = ".seqd";

    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        AllowOutOfOrderMetadataProperties = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public static void Save(Diagram diagram, Stream stream)
    {
        Guard.NotNull(diagram, nameof(diagram));
        Guard.NotNull(stream, nameof(stream));

        var dto = DiagramMapper.ToDto(diagram);
        JsonSerializer.Serialize(stream, dto, Options);
    }
    public static OperationResult<Diagram> Load(Stream stream)
    {
        Guard.NotNull(stream, nameof(stream));

        try
        {
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object) return Fail("The file does not contain a description of the diagram.");
            if (!root.TryGetProperty("formatVersion", out var versionElement) || !versionElement.TryGetInt32(out int version)) return Fail("The file does not contain a format version number (formatVersion).");
            if (version > CurrentFormatVersion) return Fail($"The file was created with a newer version of the program (format {version}). This version supports formats up to {CurrentFormatVersion}.");
            if (version < 1) return Fail($"Unknown format version: {version}.");

            var dto = root.Deserialize<DiagramFileDto>(Options);
            return dto is null ? Fail("The file does not contain a description of the diagram.") : DiagramMapper.FromDto(dto);
        }
        catch (JsonException ex)
        {
            return Fail(Describe(ex));
        }
        catch (NotSupportedException ex)
        {
            return Fail($"The file contains an unknown type of block or frame. ({ex.Message})");
        }
    }

    public static void Save(Diagram diagram, string path)
    {
        Guard.NotNull(diagram, nameof(diagram));
        Guard.NotBlank(path, nameof(path));

        string tempPath = path + ".tmp";
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None)) Save(diagram, stream);
            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(tempPath); } catch { }
            throw;
        }
    }
    public static OperationResult<Diagram> Load(string path)
    {
        Guard.NotBlank(path, nameof(path));
        using var stream = File.OpenRead(path);
        return Load(stream);
    }

    private static OperationResult<Diagram> Fail(string message) => OperationResult<Diagram>.Fail(message);
    private static string Describe(JsonException ex)
    {
        string where = ex.Path is not null ? $" Location: {ex.Path}." : ex.LineNumber is { } line ? $" Line {line + 1}." : "";
        return $"The file is corrupted or has an invalid format.{where} ({ex.Message})";
    }
}