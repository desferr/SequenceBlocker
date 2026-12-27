using System.Drawing;

namespace SequenceBlocker.Rendering;

public sealed class ViewTransform
{
    private float _min = MinZoom;
    private float _max = MaxZoom;

    public const float MinZoom = 0.25f;
    public const float MaxZoom = 4f;

    public float Zoom { get; private set; } = 1f;
    public float OffsetX { get; private set; }
    public float OffsetY { get; private set; }
    public SizeF Viewport {  get; private set; }
    public SizeF Content { get; private set; }

    public float OffsetPixelsX => OffsetX * Zoom;
    public float OffsetPixelsY => OffsetY * Zoom;
    public SizeF ContentPixels => new(Content.Width * Zoom, Content.Height * Zoom);

    public RectangleF VisibleArea => new(OffsetX, OffsetY, Viewport.Width / Zoom, Viewport.Height / Zoom);

    public void SetViewport(SizeF size)
    {
        Viewport = new SizeF(Math.Max(size.Width, 0), Math.Max(size.Height, 0));
        Clamp();
    }
    public void SetContent(SizeF size)
    {
        Content = new SizeF(Math.Max(size.Width, 0), Math.Max(size.Height, 0));
        Clamp();
    }

    public void SetZoomLimits(float min, float max)
    {
        _min = min;
        _max = Math.Max(min, max);
        Zoom = Math.Clamp(Zoom, _min, _max);
        Clamp();
    }

    public void Reset()
    {
        Zoom = 1f;
        OffsetX = 0;
        OffsetY = 0;
    }

    public PointF ScreenToLogical(PointF screen) => new(screen.X / Zoom + OffsetX, screen.Y / Zoom + OffsetY);
    public PointF LogicalToScreen(PointF logical) => new((logical.X - OffsetX) * Zoom, (logical.Y - OffsetY) * Zoom);

    public void ZoomAt(PointF screen, float factor) => SetZoomAt(screen, Zoom * factor);
    public void SetZoomAt(PointF screen, float zoom)
    {
        float newZoom = Math.Clamp(zoom, _min, _max);
        var anchor = ScreenToLogical(screen);
        Zoom = newZoom;
        OffsetX = anchor.X - screen.X / newZoom;
        OffsetY = anchor.Y - screen.Y / newZoom;
        Clamp();
    }

    public void ScrollByPixels(float dx, float dy)
    {
        OffsetX += dx / Zoom;
        OffsetY += dy / Zoom;
        Clamp();
    }
    public void ScrollToPixels(float x, float y)
    {
        OffsetX = x / Zoom;
        OffsetY = y / Zoom;
        Clamp();
    }

    public void FitToViewport(float marginPixels = 8)
    {
        if (Content.Width <= 0 || Content.Height <= 0 || Viewport.Width <= 0 || Viewport.Height <= 0) return;

        float availableWidth = Math.Max(Viewport.Width - 2 * marginPixels, 1);
        float availableHeight = Math.Max(Viewport.Height - 2 * marginPixels, 1);
        Zoom = Math.Clamp(Math.Min(availableWidth / Content.Width, availableHeight / Content.Height), _min, _max);

        OffsetX = 0;
        OffsetY = 0;
        Clamp();
    }

    private void Clamp()
    {
        float maxX = Math.Max(0, Content.Width - Viewport.Width / Zoom);
        float maxY = Math.Max(0, Content.Height - Viewport.Height / Zoom);
        OffsetX = Math.Clamp(OffsetX, 0, maxX);
        OffsetY = Math.Clamp(OffsetY, 0, maxY);
    }

    public void EnsureVisible(RectangleF logical)
    {
        float width = Viewport.Width / Zoom;
        float height = Viewport.Height / Zoom;

        if (logical.Left < OffsetX || logical.Width > width) OffsetX = logical.Left;
        else if (logical.Right > OffsetX + width) OffsetX = logical.Right - width;

        if (logical.Top < OffsetY || logical.Height > height) OffsetY = logical.Top;
        else if (logical.Bottom > OffsetY + height) OffsetY = logical.Bottom - height;

        Clamp();
    }
}