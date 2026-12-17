using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;
using System.Drawing;

namespace SequenceBlocker.Core.Services;

public static class FrameRules
{
    public static string? CheckPlacement(Canvas canvas, Frame? self, Cell from, Cell to)
    {
        var candidate = new Rect(from.PosX, from.PosY, to.PosX, to.PosY);

        foreach (var other in canvas.Frames)
        {
            if (ReferenceEquals(other, self)) continue;

            var o = new Rect(other.FromCell.PosX, other.FromCell.PosY, other.ToCell.PosX, other.ToCell.PosY);
            if (!candidate.Intersects(o)) continue;

            if (o.Contains(candidate))
            {
                if (!HasVerticalIndent(o, candidate)) return $"The frame is nested within {Describe(other)}: there must be at least one row between their top and bottom boundaries.";
            }
            else if (candidate.Contains(o))
            {
                if (!HasVerticalIndent(candidate, o)) return $"{Describe(other)} would end up inside the frame, but without a one-line gap from the top and bottom edges.";
            }
            else
            {
                return $"The frame overlaps with {Describe(other)}: frames must either not overlap at all, or one must lie entirely within the other.";
            }
        }
        return null;
    }

    private static bool HasVerticalIndent(Rect outer, Rect inner) => inner.Top >= outer.Top + 1 && inner.Bottom <= outer.Bottom - 1;
    private static string Describe(Frame f) => $"frame {f.FrameType} ({f.FromCell.PosX}, {f.FromCell.PosY})-({f.ToCell.PosX}, {f.ToCell.PosY})";

    private readonly record struct Rect(int Left, int Top, int Right, int Bottom)
    {
        public bool Intersects(Rect o) => Left <= o.Right && o.Left <= Right && Top <= o.Bottom && o.Top <= Bottom;
        public bool Contains(Rect o) => Left <= o.Left && Right >= o.Right && Top <= o.Top && Bottom >= o.Bottom;
    }
}