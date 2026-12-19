using System.Drawing;

namespace SequenceBlocker.Rendering;

public class RenderSettings
{
    public float CellWidth { get; init; } = 140;
    public float CellHeight { get; init; } = 70;

    public float ActivityWidth { get; init; } = 14;
    public int MaxVisualDepth { get; init; } = 6;
    public float DepthRightMargin { get; init; } = 8;

    public float SlotTopRatio { get; init; } = 0.12f;
    public float SlotBottomRatio { get; init; } = 0.88f;

    public float ObjectBoxWidthRatio { get; init; } = 0.8f;
    public float ObjectBoxHeightRatio { get; init; } = 0.5f;
    public float ObjectBoxTopMarginRatio { get; init; } = 0.1f;
    public float ObjectTextPaddingX { get; init; } = 4f;
    public float ObjectTextPaddingY { get; init; } = 2f;

    public float EndCrossSize { get; init; } = 12;

    public Color BackgroundColor {  get; init; } = Color.White;
    public Color LineColor { get; init; } = Color.Black;
    public Color FillColor { get; init; } = Color.White;
    public Color TextColor { get; init; } = Color.Black;
    public Color GridColor { get; init; } = Color.FromArgb(225, 225, 225);

    public float LineWidth { get; init; } = 1.5f;
    public float GridLineWidth { get; init; } = 1f;

    public float[] DashPattern { get; init; } = [4f, 3f];

    public string FontFamily { get; init; } = "Segoe UI";
    public float FontSize { get; init; } = 12;
}