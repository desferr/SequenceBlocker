using System.Drawing;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Rendering;

public sealed record FrameLayout(Frame Frame, int Level, RectangleF Rect);
public sealed record AltConditionLabel(string Text, RectangleF Rect);

public sealed class FrameGeometry
{
    private readonly CellGeometry _geo;
    private readonly RenderSettings _s;

    public FrameGeometry(CellGeometry geometry, RenderSettings settings)
    {
        _geo = geometry ?? throw new ArgumentNullException(nameof(geometry));
        _s = settings ?? throw new ArgumentNullException(nameof(settings));

        float slotRoom = Math.Min(_s.SlotTopRatio, 1 - _s.SlotBottomRatio) * _geo.CellHeight;
        if (_s.FrameVerticalInset < 0 || _s.FrameVerticalInset >= slotRoom) throw new ArgumentOutOfRangeException(nameof(settings), "The vertical offset of the frame must be less than the distance from the edge of the cell to the arrow anchor points.");
        if (_s.FrameInset < 0 || _s.FrameMaxInset < 0 || _s.FrameMaxInset >= _geo.CellWidth / 2) throw new ArgumentOutOfRangeException(nameof(settings), "The horizontal margins of the frame must be non-negative and less than half the width of the cell.");
    }

    public IReadOnlyList<FrameLayout> Layout(Canvas canvas)
    {
        ArgumentNullException.ThrowIfNull(canvas);

        var frames = canvas.Frames;
        var result = new List<FrameLayout>(frames.Count);

        for (int i = 0; i < frames.Count; i++)
        {
            int level = 0;
            for (int j = 0; j < frames.Count; j++) if (j != i && Encloses(frames[j], j, frames[i], i)) level++;
            result.Add(new FrameLayout(frames[i], level, Rect(frames[i], level)));
        }
        return result.OrderBy(l => l.Level).ToList();
    }

    public RectangleF Rect(Frame frame, int level)
    {
        float h = Math.Min(_s.FrameInset * (level + 1), _s.FrameMaxInset);
        float v = _s.FrameVerticalInset;
        float left = frame.FromCell.PosX * _geo.CellWidth + h;
        float top = frame.FromCell.PosY * _geo.CellHeight + v;
        float right = (frame.ToCell.PosX + 1) * _geo.CellWidth - h;
        float bottom = (frame.ToCell.PosY + 1) * _geo.CellHeight - v;
        return new RectangleF(left, top, Math.Max(right - left, 1), Math.Max(bottom - top, 1));
    }
    private static bool Encloses(Frame outer, int outerIndex, Frame inner, int innerIndex)
    {
        bool contains = outer.FromCell.PosX <= inner.FromCell.PosX && outer.FromCell.PosY <= inner.FromCell.PosY && outer.ToCell.PosX >= inner.ToCell.PosX && outer.ToCell.PosY >= inner.ToCell.PosY;
        if (!contains) return false;

        bool same = outer.FromCell.PosX == inner.FromCell.PosX && outer.FromCell.PosY == inner.FromCell.PosY && outer.ToCell.PosX == inner.ToCell.PosX && outer.ToCell.PosY == inner.ToCell.PosY;

        return !same || outerIndex < innerIndex;
    }

    public string TabText(Frame frame) => frame switch
    {
        OptFrame f => $"opt [{f.Condition}]",
        LoopFrame f => $"loop [{f.Condition}]",
        BreakFrame f => $"break [{f.Condition}]",
        AltFrame f => "alt",
        RefFrame f => "ref",
        MainFrame f => $"sd {MainSignature(f)}",
        _ => throw new ArgumentOutOfRangeException(nameof(frame), frame.FrameType, "Unknown frame type.")
    };
    public RectangleF TabRect(FrameLayout layout)
    {
        float wanted = ApproxTextWidth(TabText(layout.Frame)) + 2 * _s.FrameTabPaddingX;
        float max = Math.Max(layout.Rect.Width - _s.FrameTabRightMargin, 1);
        float width = Math.Min(Math.Max(wanted, _s.FrameTabMinWidth), max);
        float height = Math.Min(_s.FrameTabHeight, layout.Rect.Height);
        return new RectangleF(layout.Rect.Left, layout.Rect.Top, width, height);
    }
    public PointF[] TabPolygon(RectangleF tab)
    {
        float cut = Math.Min(_s.FrameTabCut, Math.Min(tab.Width, tab.Height));
        return [new PointF(tab.Left, tab.Top), new PointF(tab.Right, tab.Top), new PointF(tab.Right, tab.Bottom - cut), new PointF(tab.Right - cut, tab.Bottom), new PointF(tab.Left, tab.Bottom)];
    }
    public RectangleF TabTextArea(RectangleF tab)
    {
        float left = tab.Left + _s.FrameTabPaddingX;
        float right = Math.Max(tab.Right - _s.FrameTabPaddingX, left + 1);
        return RectangleF.FromLTRB(left, tab.Top, right, tab.Bottom);
    }

    public static string MainSignature(MainFrame m)
    {
        string prefix = m.CalledBy.Length > 0 ? m.CalledBy + "." : "";
        string args = string.Join(", ", m.Arguments.Select(a => $"{a.Name}: {a.Type}"));
        string result = m.ResultType.Length > 0 ? $": {m.ResultType}" : "";
        return $"{prefix}{m.Name}({args}){result}";
    }
    public static string RefBodyText(RefFrame f)
    {
        bool hasCaller = !string.IsNullOrWhiteSpace(f.CalledBy);
        bool hasResult = !string.IsNullOrWhiteSpace(f.Result);
        if (!hasCaller && f.Arguments is null && !hasResult) return f.Name;

        string prefix = hasCaller ? f.CalledBy + "." : "";
        string args = string.Join(", ", f.Arguments ?? []);
        string result = hasResult ? $": {f.Result}" : "";
        return $"sd {prefix}{f.Name}({args}){result}";
    }

    public IReadOnlyList<float> DividerYs(FrameLayout layout)
    {
        if (layout.Frame is not AltFrame alt) throw new ArgumentException("Only AltFrame has segment boundaries.", nameof(layout));
        return alt.Delimiters.Select(d => DividerY(alt, d)).ToList();
    }
    public IReadOnlyList<AltConditionLabel> AltConditions(FrameLayout layout)
    {
        if (layout.Frame is not AltFrame alt) throw new ArgumentException("Only AltFrame has segment conditions.", nameof(layout));

        var tab = TabRect(layout);
        float pad = _s.FrameTextPadding;
        float lineHeight = _s.FontSize * 1.4f;
        float maxWidth = Math.Max(layout.Rect.Width - 2 * pad, 1);
        float centerX = layout.Rect.Left + layout.Rect.Width / 2;

        var result = new List<AltConditionLabel>(alt.CondAmount);
        for (int i = 0; i < alt.CondAmount; i++)
        {
            float segmentTop = i == 0 ? layout.Rect.Top : DividerY(alt, alt.Delimiters[i - 1]);
            string condition = alt.Conditions[i];
            string text = condition.Length == 0 ? "[else]" : $"[{condition}]";

            float width = Math.Min(ApproxTextWidth(text) + 2 * pad, maxWidth);
            var rect = new RectangleF(centerX - width / 2, segmentTop + pad, width, lineHeight);
            if (i == 0 && rect.IntersectsWith(tab)) rect.Y = tab.Bottom + pad;

            result.Add(new AltConditionLabel(text, rect));
        }

        return result;
    }
    private float DividerY(AltFrame alt, int delimiter) => (alt.FromCell.PosY + delimiter) * _geo.CellHeight;
    private float ApproxTextWidth(string text) => text.Length * _s.FontSize * _s.FrameCharWidthRatio;
}