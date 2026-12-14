using System.Drawing;

namespace SequenceBlocker.Rendering;

public class RenderSettings
{
    public Color Background { get; set; } = Color.White;
    public Color Stroke { get; set; } = Color.Black;
    public float BlockWidth { get; set; } = 160f;
    public float MessageFontSize { get; set; } = 12f;
}