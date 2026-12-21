using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering.Drawers;

namespace SequenceBlocker.Rendering;

public sealed class DiagramRenderer : IDisposable
{
    public const int MaxBitmapSide = 20000;

    private readonly RenderResources _resources;
    private readonly IDrawer[] _layers;

    public RenderSettings Settings { get; }
    public CellGeometry Geometry { get; }
    public ArrowGeometry ArrowGeometry { get; }
    public FrameGeometry FrameGeometry { get; }

    public DiagramRenderer(RenderSettings settings)
    {
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Geometry = new CellGeometry(settings);
        FrameGeometry = new FrameGeometry(Geometry, settings);
        ArrowGeometry = new ArrowGeometry(Geometry, settings, FrameGeometry);
        _resources = new RenderResources(settings);

        _layers = [new GridDrawer(), new LifelineDrawer(), new ActivityDrawer(), new ArrowDrawer(), new FrameDrawer()];
    }

    public void Render(Graphics g, Diagram diagram, RectangleF visibleArea, bool showGrid = true, bool showFrames = true)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(diagram);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        var canvas = diagram.Canvas;
        var canvasRect = new RectangleF(PointF.Empty, Geometry.CanvasSize(canvas.SizeWidth, canvas.SizeHeight));

        var area = RectangleF.Intersect(visibleArea, canvasRect);
        if (area.IsEmpty) return;
        g.FillRectangle(_resources.Background, area);

        var range = Geometry.VisibleRange(area, canvas.SizeWidth, canvas.SizeHeight);
        if (range.IsEmpty) return;

        var arrows = MessageChecker.Resolve(canvas).Arrows;

        IReadOnlyList<FrameLayout> frames = showFrames ? FrameGeometry.Layout(canvas) : Array.Empty<FrameLayout>();

        var context = new RenderContext(g, Settings, _resources, Geometry, canvas, range, showGrid, area, arrows, ArrowGeometry, showFrames, frames, FrameGeometry);
        foreach (var layer in _layers) layer.Draw(context);
    }

    public Bitmap RenderToBitmap(Diagram diagram, float scale = 1f, bool showGrid = false, bool showFrames = true)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale));

        var size = Geometry.CanvasSize(diagram.Canvas.SizeWidth, diagram.Canvas.SizeHeight);
        int pixelWidth = (int)Math.Ceiling(size.Width * scale);
        int pixelHeight = (int)Math.Ceiling(size.Height * scale);
        if (pixelWidth > MaxBitmapSide || pixelHeight > MaxBitmapSide) throw new InvalidOperationException($"The image {pixelWidth}x{pixelHeight} is too large (the limit is {MaxBitmapSide} pixels per side). Reduce the scale or the canvas size.");

        var bitmap = new Bitmap(pixelWidth, pixelHeight, PixelFormat.Format32bppArgb);
        try
        {
            using var g = Graphics.FromImage(bitmap);
            g.ScaleTransform(scale, scale);
            Render(g, diagram, new RectangleF(PointF.Empty, size), showGrid, showFrames);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    public void Dispose() => _resources.Dispose();
}