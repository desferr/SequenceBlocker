using System.Text.Json.Serialization;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Serialization;

internal sealed class DiagramFileDto
{
    public required int FormatVersion { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = string.Empty;
    public required CanvasDto Canvas { get; init; }
}

internal sealed class CanvasDto
{
    public required int SizeWidth { get; init; }
    public required int SizeHeight { get; init; }
    public List<CellDto> Cells { get; init; } = [];
    public MainFrameDto? MainFrame { get; init; }
    public List<FrameDto> Frames { get; init; } = [];
}

internal sealed class PointDto
{
    public required int X { get; init; }
    public required int Y { get; init; }
}

internal sealed class CellDto
{
    public required int X { get; init; }
    public required int Y { get; init; }
    public required BlockDto Block { get; init; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(LifelineDto), "lifeline")]
[JsonDerivedType(typeof(ActivityDto), "activity")]
internal abstract class BlockDto { }

internal sealed class LifelineDto : BlockDto
{
    public required LifelineType Type { get; init; }
    public ObjectInfoDto? ObjectInfo { get; init; }
    public List<MessageDto>? Messages { get; init; }
}

internal sealed class ObjectInfoDto
{
    public required string Class { get; init; }
    public required string Name { get; init; }
}

internal sealed class ActivityDto : BlockDto
{
    public required ActivityType Type { get; init; }
    public List<MessageDto>? Messages { get; init; }
}

internal sealed class MessageDto
{
    public required MessageType Type { get; init; }
    public string? Name { get; init; }
    public List<string>? Arguments { get; init; }
    public string? ResultVariable { get; init; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(OptFrameDto), "opt")]
[JsonDerivedType(typeof(RefFrameDto), "ref")]
[JsonDerivedType(typeof(AltFrameDto), "alt")]
[JsonDerivedType(typeof(BreakFrameDto), "break")]
[JsonDerivedType(typeof(LoopFrameDto), "loop")]
internal abstract class FrameDto
{
    public required PointDto From { get; init; }
    public required PointDto To { get; init; }
}

internal sealed class OptFrameDto : FrameDto
{
    public required string Condition { get; init; }
}

internal sealed class BreakFrameDto : FrameDto
{
    public required string Condition { get; init; }
}

internal sealed class LoopFrameDto : FrameDto
{
    public required string Condition { get; init; }
}

internal sealed class RefFrameDto : FrameDto
{
    public required string Name { get; init; }
    public string? CalledBy { get; init; }
    public List<string>? Arguments { get; init; }
    public string? Result { get; init; }
}

internal sealed class AltFrameDto : FrameDto
{
    public required List<int> Delimiters { get; init; }
    public required List<string> Conditions { get; init; }
}

internal sealed class MainFrameDto
{
    public required string Name { get; init; }
    public string? CalledBy { get; init; }
    public List<ArgumentDto>? Arguments { get; init; }
    public string? ResultType { get; init; }
}

internal sealed class ArgumentDto
{
    public required string Name { get; init; }
    public required string Type { get; init; }
}