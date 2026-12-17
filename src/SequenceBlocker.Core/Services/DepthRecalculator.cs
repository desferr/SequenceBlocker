using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Core.Services;

public sealed record DepthIssue(int X, int Y, string Description);

public static class DepthRecalculator
{
    public static IReadOnlyList<DepthIssue> RecalculateAll(Canvas canvas)
    {
        Guard.NotNull(canvas, nameof(canvas));
        var issues = new List<DepthIssue>();
        for (int x = 0; x < canvas.SizeWidth; x++) issues.AddRange(RecalculateColumn(canvas, x));
        return issues;
    }
    public static IReadOnlyList<DepthIssue> RecalculateColumn(Canvas canvas, int x)
    {
        Guard.NotNull(canvas, nameof(canvas));
        var issues = new List<DepthIssue>();
        int d = 0;

        for (int y = 0; y < canvas.SizeHeight; y++)
        {
            if (canvas.GetCell(x, y).Block is not Activity activity)
            {
                if (d != 0) issues.Add(new DepthIssue(x, y, $"The activity has been cut off, but the nesting has not been closed (depth {d})."));
                d = 0;
                continue;
            }
            d += Count(activity, MessageType.AddDepthFromRight) - Count(activity, MessageType.RemoveDepthFromRight);
            d = FixNegative(d, x, y, issues);
            activity.Depth = d;
            d += Count(activity, MessageType.AddDepth) - Count(activity, MessageType.RemoveDepth);
            d = FixNegative(d, x, y, issues);
        }
        if (d != 0) issues.Add(new DepthIssue(x, canvas.SizeHeight - 1, $"The column has ended, but the nesting has not been closed (depth {d})."));

        return issues;
    }

    private static int Count(Activity activity, MessageType type) => activity.Messages.Count(m => m.Type == type);
    private static int FixNegative(int d, int x, int y, List<DepthIssue> issues)
    {
        if (d >= 0) return d;
        issues.Add(new DepthIssue(x, y, "There are more messages that decrease the depth than there are messages that increase the depth."));
        return 0;
    }
}