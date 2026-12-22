using System.Drawing;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Rendering;

public readonly record struct CellRange(int X0, int Y0, int X1, int Y1)
{
    public bool IsEmpty => X1 < X0 || Y1 < Y0;
}

public sealed class CellGeometry
{
    private readonly RenderSettings _s;

    public CellGeometry(RenderSettings settings)
    {
        _s = settings ?? throw new ArgumentNullException(nameof(settings));

        if (_s.CellWidth <= 0 || _s.CellHeight <= 0) throw new ArgumentOutOfRangeException(nameof(settings), "The cell size must be positive.");
        if (_s.ActivityWidth <= 0 || _s.ActivityWidth >= _s.CellWidth) throw new ArgumentOutOfRangeException(nameof(settings), "The width of the activity must be less than the width of the cell.");
        if (_s.MaxVisualDepth < 0 || _s.DepthRightMargin < 0) throw new ArgumentOutOfRangeException(nameof(settings), "Depth parameters cannot be negative.");
        if (_s.SlotTopRatio is < 0 or >= 0.5f || _s.SlotBottomRatio is <= 0.5f or > 1) throw new ArgumentOutOfRangeException(nameof(settings), "The upper slots should be above the center, the lower ones below it.");
        if (_s.ObjectBoxWidthRatio is <= 0 or > 1 || _s.ObjectBoxHeightRatio is <= 0 or > 1) throw new ArgumentOutOfRangeException(nameof(settings), "The proportions of the object's rectangle - from 0 to 1.");
    }

    public float CellWidth => _s.CellWidth;
    public float CellHeight => _s.CellHeight;

    public SizeF CanvasSize(int width, int height) => new(width * CellWidth, height * CellHeight);
    public RectangleF CellRect(int x, int y) => new(x * CellWidth, y * CellHeight, CellWidth, CellHeight);

    public float AxisX(int x) => x * CellWidth + CellWidth / 2;

    public (int X, int Y) CellAt(PointF p) => ((int)Math.Floor(p.X / CellWidth), (int)Math.Floor(p.Y / CellHeight));

    public CellRange VisibleRange(RectangleF area, int canvasWidth, int canvasHeight)
    {
        int x0 = Math.Max(0, (int)Math.Floor(area.Left / CellWidth));
        int y0 = Math.Max(0, (int)Math.Floor(area.Top / CellHeight));
        int x1 = Math.Min(canvasWidth - 1, (int)Math.Ceiling(area.Right / CellWidth) - 1);
        int y1 = Math.Min(canvasHeight - 1, (int)Math.Ceiling(area.Bottom / CellHeight) - 1);
        return new CellRange(x0, y0, x1, y1);
    }

    public float DepthStep
    {
        get
        {
            if (_s.MaxVisualDepth == 0) return 0;
            float room = CellWidth / 2 - _s.ActivityWidth / 2 - _s.DepthRightMargin;
            return Math.Max(0, Math.Min(_s.ActivityWidth / 2, room / _s.MaxVisualDepth));
        }
    }
    public int VisualDepth(int depth) => Math.Clamp(depth, 0, _s.MaxVisualDepth);
    public RectangleF ActivityRect(int x, int y, int depth) => new(AxisX(x) - _s.ActivityWidth / 2 + VisualDepth(depth) * DepthStep, y * CellHeight, _s.ActivityWidth, CellHeight);
    public PointF SlotPoint(int x, int y, MessageSlot slot, int depth)
    {
        if (slot == MessageSlot.CenterLeft)
        {
            var box = ObjectBox(x, y, LifelineType.Newborn);
            return new PointF(box.Left, box.Top + box.Height / 2);
        }

        var r = ActivityRect(x, y, depth);
        float top = y * CellHeight;
        return slot switch
        {
            MessageSlot.TopLeft => new PointF(r.Left, top + CellHeight * _s.SlotTopRatio),
            MessageSlot.BottomLeft => new PointF(r.Left, top + CellHeight * _s.SlotBottomRatio),
            MessageSlot.TopRight => new PointF(r.Right, top + CellHeight * _s.SlotTopRatio),
            MessageSlot.BottomRight => new PointF(r.Right, top + CellHeight * _s.SlotBottomRatio),
            MessageSlot.CenterRight => new PointF(r.Right, top + CellHeight / 2),
            _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown activity slot.")
        };
    }

    public RectangleF ObjectBox(int x, int y, LifelineType type)
    {
        float w = CellWidth * _s.ObjectBoxWidthRatio;
        float h = CellHeight * _s.ObjectBoxHeightRatio;
        float top = type == LifelineType.Newborn ? y * CellHeight + (CellHeight - h) / 2 : y * CellHeight + CellHeight * _s.ObjectBoxTopMarginRatio;
        return new RectangleF(AxisX(x) - w / 2, top, w, h);
    }
    public (PointF From, PointF To) LifelineAxis(int x, int y, LifelineType type)
    {
        float axis = AxisX(x);
        float top = y * CellHeight;
        float bottom = top + CellHeight;

        return type switch
        {
            LifelineType.Standard => (new PointF(axis, top), new PointF(axis, bottom)),
            LifelineType.End => (new PointF(axis, top), new PointF(axis, top + CellHeight / 2)),
            LifelineType.Start or LifelineType.Newborn => (new PointF(axis, ObjectBox(x, y, type).Bottom), new PointF(axis, bottom)),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "An unknown type of lifeline.")
        };
    }
    public PointF EndCrossCenter(int x, int y) => new(AxisX(x), y * CellHeight + CellHeight / 2);

    public PointF AxisSlotPoint(int x, int y, MessageSlot slot) => slot switch
    {
        MessageSlot.TopLeft or MessageSlot.TopRight => new PointF(AxisX(x), y * CellHeight + CellHeight * _s.SlotTopRatio),
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "On the axis of the lifeline, the arrow can only end at the top point.")
    };
}