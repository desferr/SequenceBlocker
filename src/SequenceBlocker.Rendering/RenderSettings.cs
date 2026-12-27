using System.ComponentModel;
using System.Drawing;

namespace SequenceBlocker.Rendering;

public class RenderSettings
{
    [Category("Cells")] public float CellWidth { get; init; } = 140;
    [Category("Cells")] public float CellHeight { get; init; } = 70;
    [Category("Cells")] public float SlotTopRatio { get; init; } = 0.12f;
    [Category("Cells")] public float SlotBottomRatio { get; init; } = 0.88f;

    [Category("Activities")] public float ActivityWidth { get; init; } = 14;
    [Category("Activities")] public int MaxVisualDepth { get; init; } = 6;
    [Category("Activities")] public float DepthRightMargin { get; init; } = 8;

    [Category("Lifelines and objects")] public float ObjectBoxWidthRatio { get; init; } = 0.8f;
    [Category("Lifelines and objects")] public float ObjectBoxHeightRatio { get; init; } = 0.5f;
    [Category("Lifelines and objects")] public float ObjectBoxTopMarginRatio { get; init; } = 0.1f;
    [Category("Lifelines and objects")] public float ObjectTextPaddingX { get; init; } = 4f;
    [Category("Lifelines and objects")] public float ObjectTextPaddingY { get; init; } = 2f;
    [Category("Lifelines and objects")] public float EndCrossSize { get; init; } = 12;

    [Category("Messages")] public float ArrowHeadLength { get; init; } = 10;
    [Category("Messages")] public float ArrowHeadWidth { get; init; } = 8;
    [Category("Messages")] public float SelfCallLoopWidth { get; init; } = 22;
    [Category("Messages")] public float SelfCallLabelMaxWidth { get; init; } = 280;
    [Category("Messages")] public float LabelGap { get; init; } = 3;
    [Category("Messages")] public float LabelPadding { get; init; } = 2;
    [Category("Messages")] public float LabelMinWidth { get; init; } = 24;
    [Category("Messages")] public float LabelMaxLines { get; init; } = 2;
    [Browsable(false)] public float LabelMaxHeight => LabelMaxLines * FontSize * 1.5f;

    [Category("Frames")] public float FrameInset { get; init; } = 4;
    [Category("Frames")] public float FrameMaxInset { get; init; } = 40;
    [Category("Frames")] public float FrameVerticalInset { get; init; } = 2;
    [Category("Frames")] public float FrameLineWidth { get; init; } = 1.5f;
    [Category("Frames")] public float FrameTabHeight { get; init; } = 20;
    [Category("Frames")] public float FrameTabCut { get; init; } = 6;
    [Category("Frames")] public float FrameTabPaddingX { get; init; } = 6;
    [Category("Frames")] public float FrameTabMinWidth { get; init; } = 36;
    [Category("Frames")] public float FrameTabRightMargin { get; init; } = 8;
    [Category("Frames")] public float FrameTextPadding { get; init; } = 4;
    [Category("Frames")] public float FrameCharWidthRatio { get; init; } = 0.66f;

    [Category("Text")] public string FontFamily { get; init; } = "Segoe UI";
    [Category("Text")] public float FontSize { get; init; } = 12;
    [Category("Text")] public Color TextColor { get; init; } = Color.Black;

    [Category("Lines and colors")] public Color BackgroundColor { get; init; } = Color.White;
    [Category("Lines and colors")] public Color LineColor { get; init; } = Color.Black;
    [Category("Lines and colors")] public Color FillColor { get; init; } = Color.White;
    [Category("Lines and colors")] public Color GridColor { get; init; } = Color.FromArgb(225, 225, 225);
    [Category("Lines and colors")] public float LineWidth { get; init; } = 1.5f;
    [Category("Lines and colors")] public float GridLineWidth { get; init; } = 1f;
    [Category("Lines and colors")] public float[] DashPattern { get; init; } = [4f, 3f];

    [Category("Selection")] public Color SelectionColor { get; init; } = Color.FromArgb(0, 120, 215);
    [Category("Selection")] public float SelectionLineWidth { get; init; } = 2f;
    [Category("Selection")] public int SelectionFillAlpha { get; init; } = 40;
}