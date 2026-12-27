using System.Drawing.Drawing2D;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Views;

internal sealed class SlotDiagram : Panel
{
    private readonly int Half;
    private readonly int BodyHeight;
    private const int BodyTop = 12;

    private readonly Block _block;
    private readonly IReadOnlyList<SlotInfo> _slots;

    public SlotDiagram(Block block, IReadOnlyList<SlotInfo> slots, int width, EditorSettings options, Action<MessageSlot, bool> toggled)
    {
        Half = options.SlotDiagramHalfWidth;
        BodyHeight = options.SlotDiagramHeight;

        _block = block;
        _slots = slots;
        Size = new Size(width, BodyHeight + 2 * BodyTop);
        DoubleBuffered = true;

        foreach (var s in slots)
        {
            var box = new CheckBox { Size = new Size(16, 16), Checked = s.Message is not null, Enabled = s.Enabled, Location = new Point(width / 2 + (IsRight(s.Slot) ? Half + 4 : -Half - 20), Y(s.Slot) - 8) };
            box.CheckedChanged += (_, _) => toggled(s.Slot, box.Checked);
            Controls.Add(box);
        }
    }
    private static bool IsRight(MessageSlot s) => s is MessageSlot.TopRight or MessageSlot.CenterRight or MessageSlot.BottomRight;
    private int Y(MessageSlot s) => BodyTop + (int)(BodyHeight * s switch
    {
        MessageSlot.TopLeft or MessageSlot.TopRight => 0.12,
        MessageSlot.BottomLeft or MessageSlot.BottomRight => 0.88,
        _ => 0.5
    });

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int cx = Width / 2;
        int bottom = BodyTop + BodyHeight;

        using var line = new Pen(ForeColor, 1.5f);
        using var dashed = new Pen(ForeColor, 1.5f) { DashStyle = DashStyle.Dash };

        if (_block is Activity a)
        {
            g.DrawLine(line, cx - Half, BodyTop, cx - Half, bottom);
            g.DrawLine(line, cx + Half, BodyTop, cx + Half, bottom);
            if (a.Type is ActivityType.Start or ActivityType.Single) g.DrawLine(line, cx - Half, BodyTop, cx + Half, BodyTop);
            if (a.Type is ActivityType.End or ActivityType.Single) g.DrawLine(line, cx - Half, bottom, cx + Half, bottom);
        }
        else g.DrawLine(dashed, cx, BodyTop, cx, bottom);

        using var cap = new AdjustableArrowCap(4, 5);
        foreach (var s in _slots)
        {
            if (s.Message is not { } m) continue;
            int side = IsRight(s.Slot) ? 1 : -1;
            int near = cx + side * (Half + 24);
            int far = cx + side * (Half + 70);
            using var pen = new Pen(ForeColor, 1.5f) { DashStyle = m.Type.IsDashed() ? DashStyle.Dash : DashStyle.Solid };
            pen.CustomEndCap = cap;

            if (m.Type == MessageType.InlineSelf) g.DrawLines(pen, new Point[] { new(near, Y(s.Slot)), new(far, Y(s.Slot)), new(far, Y(MessageSlot.BottomRight)), new(near, Y(MessageSlot.BottomRight)) });
            else if (InspectorPresenter.IsSource(m.Type) || m.Type is MessageType.AddDepth or MessageType.RemoveDepth) g.DrawLine(pen, near, Y(s.Slot), far, Y(s.Slot));
            else g.DrawLine(pen, far, Y(s.Slot), near, Y(s.Slot));
        }
    }
}