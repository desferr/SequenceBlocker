using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Presenters;

public enum EditorTool
{
    Select,
    LifelineStart,
    LifelineStandard,
    LifelineEnd,
    LifelineNewborn,
    ActivityStart,
    ActivityStandard,
    ActivityEnd,
    ActivitySingle,
    Eraser
}

public static class EditorTools
{
    public static IReadOnlyList<EditorTool> All { get; } = Enum.GetValues<EditorTool>();

    public static string Title(EditorTool tool) => tool switch
    {
        EditorTool.Select => "Select",
        EditorTool.LifelineStart => "Lifeline: Start",
        EditorTool.LifelineStandard => "Lifeline: Standard",
        EditorTool.LifelineEnd => "Lifeline: End",
        EditorTool.LifelineNewborn => "Lifeline: Newborn",
        EditorTool.ActivityStart => "Activity: Start",
        EditorTool.ActivityStandard => "Activity: Standard",
        EditorTool.ActivityEnd => "Activity: End",
        EditorTool.ActivitySingle => "Activity: Single",
        EditorTool.Eraser => "Eraser",
        _ => throw new ArgumentOutOfRangeException(nameof(tool), tool, "Unknown tool.")
    };

    public static int Digit(EditorTool tool) => ((int)tool + 1) % 10;
    public static EditorTool? FromDigit(int digit)
    {
        if (digit is < 0 or > 9) return null;
        int index = digit == 0 ? 9 : digit - 1;
        return index < All.Count ? All[index] : null;
    }

    public static bool IsBlockTool(EditorTool tool) => tool is not (EditorTool.Select or EditorTool.Eraser);

    public static bool NeedsObjectInfo(EditorTool tool) => tool is EditorTool.LifelineStart or EditorTool.LifelineNewborn;

    public static LifelineType? LifelineTypeOf(EditorTool tool) => tool switch
    {
        EditorTool.LifelineStart => LifelineType.Start,
        EditorTool.LifelineStandard => LifelineType.Standard,
        EditorTool.LifelineEnd => LifelineType.End,
        EditorTool.LifelineNewborn => LifelineType.Newborn,
        _ => null
    };
    public static ActivityType? ActivityTypeOf(EditorTool tool) => tool switch
    {
        EditorTool.ActivityStart => ActivityType.Start,
        EditorTool.ActivityStandard => ActivityType.Standard,
        EditorTool.ActivityEnd => ActivityType.End,
        EditorTool.ActivitySingle => ActivityType.Single,
        _ => null
    };

    public static bool IsSameKind(Block? block, EditorTool tool)
    {
        if (LifelineTypeOf(tool) is { } lifelineType) return block is Lifeline l && l.Type == lifelineType;
        if (ActivityTypeOf(tool) is { } activityType) return block is Activity a && a.Type == activityType;
        return false;
    }

    public static Block CreateBlock(EditorTool tool, ObjectInfo? info)
    {
        if (LifelineTypeOf(tool) is { } lifelineType)
        {
            if (NeedsObjectInfo(tool) && info is null) throw new ArgumentNullException(nameof(info), "This tool needs an object description.");
            return new Lifeline(lifelineType, NeedsObjectInfo(tool) ? info : null);
        }
        if (ActivityTypeOf(tool) is { } activityType) return new Activity(activityType);

        throw new ArgumentException($"Tool {tool} does not create blocks.", nameof(tool));
    }
}