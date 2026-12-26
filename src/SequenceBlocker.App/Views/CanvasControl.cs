using SequenceBlocker.Core.Model;
using SequenceBlocker.Rendering;
using System.ComponentModel;

namespace SequenceBlocker.App.Views;

public sealed class CellMouseEventArgs(Point cell, MouseButtons button, Point location) : EventArgs
{
    public Point Cell { get; } = cell;
    public MouseButtons Button { get; } = button;
    public Point Location { get; } = location;
}

public sealed class CanvasControl : Control
{
    private const float WheelScrollPixels = 60f;
    private const float ZoomPerNotch = 1.1f;
    private static readonly Color WorkspaceColor = Color.FromArgb(232, 232, 232);

    private readonly HScrollBar _hBar = new();
    private readonly VScrollBar _vBar = new();
    private readonly ViewTransform _view = new();

    private RenderSettings _renderSettings = new();
    private DiagramRenderer _renderer;
    private Diagram? _diagram;
    private bool _showGrid = true;
    private bool _showFrames = true;

    private bool _panning;
    private Point _panLast;
    private Point? _hoveredCell;
    private Point? _selectedCell;

    public event EventHandler? ViewChanged;
    public event EventHandler? HoveredCellChanged;
    public event EventHandler<CellMouseEventArgs>? CellMouseDown;
    public event EventHandler<CellMouseEventArgs>? CellDoubleClicked;

    public CanvasControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = WorkspaceColor;
        _renderer = new DiagramRenderer(_renderSettings);

        _hBar.Scroll += (_, e) =>
        {
            _view.ScrollToPixels(e.NewValue, _view.OffsetPixelsY);
            AfterViewChanged(updateBars: false);
        };
        _vBar.Scroll += (_, e) =>
        {
            _view.ScrollToPixels(_view.OffsetPixelsX, e.NewValue);
            AfterViewChanged(updateBars: false);
        };

        Controls.Add(_hBar);
        Controls.Add(_vBar);
        LayoutBars();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Diagram? Diagram
    {
        get => _diagram;
        set
        {
            _diagram = value;
            _hoveredCell = null;
            _selectedCell = null;
            UpdateContent();
            _view.Reset();
            AfterViewChanged(updateBars: true);
            HoveredCellChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RenderSettings RenderSettings
    {
        get => _renderSettings;
        set
        {
            _renderSettings = value ?? throw new ArgumentNullException(nameof(value));
            _renderer.Dispose();
            _renderer = new DiagramRenderer(_renderSettings);
            UpdateContent();
            AfterViewChanged(updateBars: true);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowFrames
    {
        get => _showFrames;
        set
        {
            _showFrames = value;
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Point? SelectedCell
    {
        get => _selectedCell;
        set
        {
            if (value == _selectedCell) return;
            _selectedCell = value;
            Invalidate();
        }
    }

    public float Zoom => _view.Zoom;
    public Point? HoveredCell => _hoveredCell;
    private Rectangle ViewportRect => new(0, 0, Math.Max(ClientSize.Width - _vBar.Width, 0), Math.Max(ClientSize.Height - _hBar.Height, 0));
    private PointF ViewportCenter => new(ViewportRect.Width / 2f, ViewportRect.Height / 2f);

    public void RefreshDiagram()
    {
        UpdateContent();
        AfterViewChanged(updateBars: true);
    }

    public void ZoomBy(float factor)
    {
        _view.ZoomAt(ViewportCenter, factor);
        AfterViewChanged(updateBars: true);
    }
    public void SetZoom(float zoom)
    {
        _view.SetZoomAt(ViewportCenter, zoom);
        AfterViewChanged(updateBars: true);
    }
    public void ZoomToFit()
    {
        _view.FitToViewport();
        AfterViewChanged(updateBars: true);
    }

    public void EnsureCellVisible(Point cell)
    {
        _view.EnsureVisible(_renderer.Geometry.CellRect(cell.X, cell.Y));
        AfterViewChanged(updateBars: true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(WorkspaceColor);

        var viewport = ViewportRect;
        if (_diagram is null || viewport.Width <= 0 || viewport.Height <= 0) return;

        var state = g.Save();
        g.IntersectClip(viewport);
        g.ScaleTransform(_view.Zoom, _view.Zoom);
        g.TranslateTransform(-_view.OffsetX, -_view.OffsetY);
        _renderer.Render(g, _diagram, _view.VisibleArea, _showGrid, _showFrames);
        if (_selectedCell is { } selected && _diagram.Canvas.InBounds(selected.X, selected.Y)) SelectionOverlay.Draw(g, _renderer.Geometry, _renderSettings, selected.X, selected.Y);
        g.Restore(state);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
        if (_diagram is null) return;

        float notches = e.Delta / 120f;
        if ((ModifierKeys & Keys.Control) != 0) _view.ScrollByPixels(0, -notches * WheelScrollPixels);
        else if ((ModifierKeys & Keys.Shift) != 0) _view.ScrollByPixels(-notches * WheelScrollPixels, 0);
        else _view.ZoomAt(new PointF(e.X, e.Y), MathF.Pow(ZoomPerNotch, notches));

        AfterViewChanged(updateBars: true);
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (!Focused && FindForm() is not MainForm { IsEditingText: true }) Focus();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (_diagram is null) return;

        if (e.Button == MouseButtons.Middle)
        {
            _panning = true;
            _panLast = e.Location;
            Capture = true;
            Cursor = Cursors.SizeAll;
        }
        else if (e.Button is MouseButtons.Left or MouseButtons.Right && CellAt(e.Location) is { } cell)
        {
            CellMouseDown?.Invoke(this, new CellMouseEventArgs(cell, e.Button, e.Location));
        }
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && CellAt(e.Location) is { } cell) CellDoubleClicked?.Invoke(this, new CellMouseEventArgs(cell, e.Button, e.Location));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_panning)
        {
            _view.ScrollByPixels(_panLast.X - e.X, _panLast.Y - e.Y);
            _panLast = e.Location;
            AfterViewChanged(updateBars: true);
        }
        else
        {
            UpdateHover(e.Location);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Middle) StopPanning();
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) StopPanning();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHovered(null);
    }
    private void StopPanning()
    {
        if (!_panning) return;
        _panning = false;
        Capture = false;
        Cursor = Cursors.Default;
    }
    private void UpdateHover(Point screen) => SetHovered(CellAt(screen));
    private void SetHovered(Point? cell)
    {
        if (cell == _hoveredCell) return;
        _hoveredCell = cell;
        HoveredCellChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutBars();
    }
    private void LayoutBars()
    {
        int barWidth = SystemInformation.VerticalScrollBarWidth;
        int barHeight = SystemInformation.HorizontalScrollBarHeight;

        _vBar.SetBounds(Math.Max(ClientSize.Width - barWidth, 0), 0, barWidth, Math.Max(ClientSize.Height - barHeight, 0));
        _hBar.SetBounds(0, Math.Max(ClientSize.Height - barHeight, 0), Math.Max(ClientSize.Width - barWidth, 0), barHeight);

        var viewport = ViewportRect;
        _view.SetViewport(new SizeF(viewport.Width, viewport.Height));
        UpdateScrollBars();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & ~Keys.Shift) is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    private void UpdateContent()
    {
        var size = _diagram is null ? SizeF.Empty : _renderer.Geometry.CanvasSize(_diagram.Canvas.SizeWidth, _diagram.Canvas.SizeHeight);
        _view.SetContent(size);
    }
    private void UpdateScrollBars()
    {
        var content = _view.ContentPixels;
        UpdateBar(_hBar, content.Width, _view.Viewport.Width, _view.OffsetPixelsX);
        UpdateBar(_vBar, content.Height, _view.Viewport.Height, _view.OffsetPixelsY);
    }
    private static void UpdateBar(ScrollBar bar, float contentPixels, float viewportPixels, float offsetPixels)
    {
        int total = (int)Math.Ceiling(contentPixels);
        int viewport = (int)Math.Floor(viewportPixels);

        if (viewport <= 0 || total <= viewport)
        {
            bar.Enabled = false;
            bar.Minimum = 0;
            bar.Maximum = 0;
            bar.LargeChange = 1;
            bar.Value = 0;
            return;
        }

        bar.Enabled = true;
        bar.Minimum = 0;
        bar.Maximum = total - 1;
        bar.LargeChange = viewport;
        bar.SmallChange = 40;
        bar.Value = Math.Clamp((int)Math.Round(offsetPixels), 0, total - viewport);
    }

    private void AfterViewChanged(bool updateBars)
    {
        if (updateBars) UpdateScrollBars();
        Invalidate();
        ViewChanged?.Invoke(this, EventArgs.Empty);
        UpdateHover(PointToClient(Cursor.Position));
    }

    private Point? CellAt(Point screen)
    {
        if (_diagram is null || !ViewportRect.Contains(screen)) return null;
        var (x, y) = _renderer.Geometry.CellAt(_view.ScreenToLogical(screen));
        return _diagram.Canvas.InBounds(x, y) ? new Point(x, y) : null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _renderer.Dispose();
        base.Dispose(disposing);
    }
}