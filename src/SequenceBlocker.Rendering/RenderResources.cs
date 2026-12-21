using System.Drawing;
using System.Drawing.Drawing2D;

namespace SequenceBlocker.Rendering;

public sealed class RenderResources : IDisposable
{ 
    public Pen Line { get; }
    public Pen DashedLine { get; }
    public Pen Grid { get; }
    public SolidBrush Background { get; }
    public SolidBrush Fill { get; }
    public SolidBrush Text { get; }
    public Font Font { get; }
    public StringFormat CenteredText { get; }
    public SolidBrush LineBrush { get; }
    public StringFormat LabelCentered { get; }
    public StringFormat LabelLeft { get; }
    public Pen FrameLine { get; }
    public Pen FrameDashedLine { get; }
    public StringFormat FrameTabText { get; }
    public StringFormat NoWrapCentered { get; }

    public RenderResources(RenderSettings s)
    {
        ArgumentNullException.ThrowIfNull(s);

        Line = new Pen(s.LineColor, s.LineWidth);
        DashedLine = new Pen(s.LineColor, s.LineWidth)
        {
            DashStyle = DashStyle.Custom,
            DashPattern = s.DashPattern
        };
        Grid = new Pen(s.GridColor, s.GridLineWidth);

        Background = new SolidBrush(s.BackgroundColor);
        Fill = new SolidBrush(s.FillColor);
        Text = new SolidBrush(s.TextColor);

        Font = new Font(s.FontFamily, s.FontSize, FontStyle.Regular, GraphicsUnit.Pixel);
        CenteredText = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.LineLimit
        };

        LineBrush = new SolidBrush(s.LineColor);

        LabelCentered = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisWord
        };
        LabelLeft = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisWord
        };

        FrameLine = new Pen(s.LineColor, s.FrameLineWidth) { LineJoin = LineJoin.Miter };
        FrameDashedLine = new Pen(s.LineColor, s.FrameLineWidth)
        {
            DashStyle = DashStyle.Custom,
            DashPattern = s.DashPattern
        };

        var noWrap = StringFormat.GenericTypographic.FormatFlags | StringFormatFlags.NoWrap;
        FrameTabText = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = noWrap
        };
        NoWrapCentered = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = noWrap
        };
    }

    public void Dispose()
    {
        Line.Dispose();
        DashedLine.Dispose();
        Grid.Dispose();
        Background.Dispose();
        Fill.Dispose();
        Text.Dispose();
        Font.Dispose();
        CenteredText.Dispose();
        LineBrush.Dispose();
        LabelCentered.Dispose();
        LabelLeft.Dispose();
        FrameLine.Dispose();
        FrameDashedLine.Dispose();
        FrameTabText.Dispose();
        NoWrapCentered.Dispose();
    }
}