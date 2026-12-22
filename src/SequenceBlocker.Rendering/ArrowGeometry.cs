using System.Drawing;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Rendering;

public enum LabelPlacement
{
    AboveCentered,
    RightOfAnchor
}

public sealed record ArrowShape(PointF[] Points, PointF Tip, PointF TipDirection, string Text, LabelPlacement LabelPlacement, PointF LabelAnchor, float LabelMaxWidth, RectangleF Bounds);

public sealed class ArrowGeometry
{
    private readonly CellGeometry _geo;
    private readonly RenderSettings _s;
    private readonly FrameGeometry _frames;

    public ArrowGeometry(CellGeometry geometry, RenderSettings settings, FrameGeometry frames)
    { 
        _geo = geometry ?? throw new ArgumentNullException(nameof(geometry));
        _s = settings ?? throw new ArgumentNullException(nameof(settings));
        _frames = frames ?? throw new ArgumentNullException(nameof(frames));
    }

    public ArrowShape Build(ResolvedArrow arrow, Canvas canvas, IReadOnlyList<FrameLayout>? frameLayouts = null)
    {
        ArgumentNullException.ThrowIfNull(arrow);
        ArgumentNullException.ThrowIfNull(canvas);

        if (frameLayouts is null && (arrow.Source?.OnRef is not null || arrow.Target?.OnRef is not null)) frameLayouts = _frames.Layout(canvas);

        return arrow.Direction switch
        {
            ArrowDirection.Right or ArrowDirection.Left => BuildHorizontal(arrow, canvas, frameLayouts),
            ArrowDirection.Down => BuildSelfCall(arrow, canvas),
            ArrowDirection.SelfLoop => BuildInlineSelf(arrow, canvas),
            _ => throw new ArgumentOutOfRangeException(nameof(arrow), arrow.Direction, "Unknown direction of the arrow.")
        };
    }

    public (PointF A, PointF B) HeadCorners(ArrowShape shape)
    {
        var d = shape.TipDirection;
        var baseCenter = new PointF(shape.Tip.X - d.X * _s.ArrowHeadLength, shape.Tip.Y - d.Y * _s.ArrowHeadLength);
        var perp = new PointF(-d.Y, d.X);
        float half = _s.ArrowHeadWidth / 2;
        return (new PointF(baseCenter.X + perp.X * half, baseCenter.Y + perp.Y * half), new PointF(baseCenter.X - perp.X * half, baseCenter.Y - perp.Y * half));
    }

    private ArrowShape BuildHorizontal(ResolvedArrow a, Canvas canvas, IReadOnlyList<FrameLayout>? layouts)
    {
        if (a.Source is null && a.Target is null) throw new ArgumentException("An arrow has neither a source nor a recipient.", nameof(a));

        bool right = a.Direction == ArrowDirection.Right;
        float canvasWidth = canvas.SizeWidth * _geo.CellWidth;

        PointF? source = a.Source is { } s ? EndPoint(s, canvas, layouts) : null;
        PointF? target = a.Target is { } t ? EndPoint(t, canvas, layouts) : null;

        float y = (source ?? target)!.Value.Y;

        float x0 = source?.X ?? (right ? 0 : canvasWidth);
        float x1 = target?.X ?? (right ? canvasWidth : 0);

        var points = new[] { new PointF(x0, y), new PointF(x1, y) };
        var anchor = new PointF((x0 + x1) / 2, y - _s.LabelGap);
        float maxWidth = Math.Max(Math.Abs(x1 - x0) - 2 * _s.LabelPadding - 4, _s.LabelMinWidth);

        return new ArrowShape(points, points[1], new PointF(right ? 1 : -1, 0), a.Text, LabelPlacement.AboveCentered, anchor, maxWidth, MakeBounds(points, a.Text, LabelPlacement.AboveCentered, anchor, maxWidth));
    }
    private ArrowShape BuildSelfCall(ResolvedArrow a, Canvas canvas)
    {
        if (a.Source is not { } source) throw new ArgumentException("A selfcall always has a source", nameof(a));

        var start = EndPoint(source, canvas);
        PointF[] points;
        PointF tip;
        PointF direction;
        float loopX;

        if (a.Target is { } target)
        {
            var end = EndPoint(target, canvas);
            loopX = Math.Max(start.X, end.X) + _s.SelfCallLoopWidth;
            points = [start, new PointF(loopX, start.Y), new PointF(loopX, end.Y), end];
            tip = end;
            direction = new PointF(-1, 0);
        }
        else
        {
            tip = new PointF(start.X, canvas.SizeHeight * _geo.CellHeight);
            points = [start, tip];
            direction = new PointF(0, 1);
            loopX = start.X;
        }

        var anchor = new PointF(loopX + _s.LabelGap, (start.Y + tip.Y) / 2);
        float maxWidth = SelfCallLabelWidth(source, anchor.X, canvas);

        return new ArrowShape(points, tip, direction, a.Text, LabelPlacement.RightOfAnchor, anchor, maxWidth, MakeBounds(points, a.Text, LabelPlacement.RightOfAnchor, anchor, maxWidth));
    }

    private PointF EndPoint(ArrowEnd end, Canvas canvas, IReadOnlyList<FrameLayout>? layouts = null)
    {
        if (end.OnRef is { } rf)
        {
            var layout = (layouts ?? _frames.Layout(canvas)).FirstOrDefault(l => ReferenceEquals(l.Frame, rf)) ?? throw new InvalidOperationException("The arrow's RefFrame is missing from the canvas.");

            float top = end.Y * _geo.CellHeight;
            float y = end.Slot switch
            {
                MessageSlot.TopLeft => top + _geo.CellHeight * _s.SlotTopRatio,
                MessageSlot.BottomLeft => top + _geo.CellHeight * _s.SlotBottomRatio,
                _ => throw new ArgumentOutOfRangeException(nameof(end), end.Slot, "On RefFrame, the arrow can only be positioned at the top-left or bottom-left points.")
            };
            return new PointF(layout.Rect.Left, y);
        }

        var block = canvas.TryGetCell(end.X, end.Y)?.Block;

        if (block is Lifeline && end.Slot is MessageSlot.TopLeft or MessageSlot.TopRight) return _geo.AxisSlotPoint(end.X, end.Y, end.Slot);

        int depth = block is Activity activity ? activity.Depth : 0;
        return _geo.SlotPoint(end.X, end.Y, end.Slot, depth);
    }
    private float SelfCallLabelWidth(ArrowEnd source, float anchorX, Canvas canvas, bool includeRowBelow = true)
    {
        float limit = canvas.SizeWidth * _geo.CellWidth;

        for (int x = source.X + 1; x < canvas.SizeWidth; x++)
        {
            bool blocked = canvas.GetCell(x, source.Y).Block is not null || (includeRowBelow && canvas.TryGetCell(x, source.Y + 1)?.Block is not null);

            if (blocked)
            {
                limit = x * _geo.CellWidth;
                break;
            }
        }

        float free = limit - anchorX - _s.LabelPadding - 2;
        return Math.Clamp(free, _s.LabelMinWidth, Math.Max(_s.LabelMinWidth, _s.SelfCallLabelMaxWidth));
    }

    private RectangleF MakeBounds(PointF[] points, string text, LabelPlacement placement, PointF anchor, float maxWidth)
    {
        var rect = RectangleF.FromLTRB(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y));

        if (text.Length > 0)
        {
            float h = _s.LabelMaxHeight;
            var label = placement == LabelPlacement.AboveCentered ? new RectangleF(anchor.X - maxWidth / 2, anchor.Y - h, maxWidth, h) : new RectangleF(anchor.X, anchor.Y - h / 2, maxWidth, h);
            rect = RectangleF.Union(rect, label);
        }

        return RectangleF.Inflate(rect, _s.ArrowHeadLength, _s.ArrowHeadWidth);
    }

    private ArrowShape BuildInlineSelf(ResolvedArrow a, Canvas canvas)
    {
        if (a.Source is not { } source || a.Target is not { } target) throw new ArgumentException("An inline self-call always has two ends.", nameof(a));

        var start = EndPoint(source, canvas);
        var end = EndPoint(target, canvas);

        float loopX = Math.Max(start.X, end.X) + _s.SelfCallLoopWidth;
        PointF[] points = [start, new PointF(loopX, start.Y), new PointF(loopX, end.Y), end];

        var anchor = new PointF(loopX + _s.LabelGap, (start.Y + end.Y) / 2);
        float maxWidth = SelfCallLabelWidth(source, anchor.X, canvas, includeRowBelow: false);

        return new ArrowShape(points, end, new PointF(-1, 0), a.Text, LabelPlacement.RightOfAnchor, anchor, maxWidth, MakeBounds(points, a.Text, LabelPlacement.RightOfAnchor, anchor, maxWidth));
    }
}