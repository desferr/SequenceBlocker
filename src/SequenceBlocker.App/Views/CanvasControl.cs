using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering;
using SequenceBlocker.App.Settings;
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
    private EditorSettings _options = new();
    private RenderSettings _invalidPreview = new() { SelectionColor = Color.Firebrick };

    private readonly HScrollBar _hBar = new();
    private readonly VScrollBar _vBar = new();
    private readonly ViewTransform _view = new();
    private readonly System.Windows.Forms.Timer _autoScroll = new() { Interval = 30 };

    private RenderSettings _renderSettings = new();
    private DiagramRenderer _renderer;
    private Diagram? _diagram;
    private bool _showGrid = true;
    private bool _showFrames = true;

    private bool _panning;
    private bool _dragMoved;
    private Point _panLast;
    private Point? _hoveredCell;
    private Point? _selectedCell;
    private Point _dragOrigin;
    private enum Drag { None, Cells, MoveFrame, ResizeFrame }
    private Drag _drag;
    private Point _dragStart;
    private Point _dragLast;
    private Rectangle? _selectedArea;
    private Rectangle? _preview;
    private Frame? _selectedFrame;

    public event EventHandler? ViewChanged;
    public event EventHandler? HoveredCellChanged;
    public event EventHandler<CellMouseEventArgs>? CellMouseDown;
    public event EventHandler<CellMouseEventArgs>? CellDoubleClicked;
    public event Action<Point>? CellDragged;
    public event Action<Frame, Rectangle>? FrameDragged;

    public CanvasControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = _options.WorkspaceColor;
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
        _autoScroll.Tick += (_, _) => AutoScrollStep();

        Controls.Add(_hBar);
        Controls.Add(_vBar);
        LayoutBars();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EditorSettings Options
    {
        get => _options;
        set
        {
            _options = value;
            _view.SetZoomLimits(value.MinZoom, value.MaxZoom);
            _autoScroll.Interval = value.AutoScrollInterval;
            _invalidPreview = new RenderSettings { SelectionColor = value.InvalidColor };
            AfterViewChanged(updateBars: true);
        }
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
            _selectedArea = null;
            _selectedFrame = null;
            _preview = null;
            _drag = Drag.None;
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

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Frame, bool>? FrameTabPressed { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rectangle? SelectedArea
    {
        get => _selectedArea;
        set 
        {
            _selectedArea = value;
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Frame? SelectedFrame
    {
        get => _selectedFrame;
        set
        {
            _selectedFrame = value;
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

    public void ReplaceDiagram(Diagram diagram)
    {
        _diagram = diagram;
        _drag = Drag.None;
        _preview = null;
        _selectedFrame = null;
        RefreshDiagram();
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
        _view.FitToViewport(_options.FitMargin);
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
        g.Clear(_options.WorkspaceColor);

        var viewport = ViewportRect;
        if (_diagram is null || viewport.Width <= 0 || viewport.Height <= 0) return;

        var state = g.Save();
        g.IntersectClip(viewport);
        g.ScaleTransform(_view.Zoom, _view.Zoom);
        g.TranslateTransform(-_view.OffsetX, -_view.OffsetY);
        _renderer.Render(g, _diagram, _view.VisibleArea, _showGrid, _showFrames);

        var area = _selectedArea ?? (_selectedCell is { } c ? new Rectangle(c.X, c.Y, 1, 1) : (Rectangle?)null);
        if (area is { } a) SelectionOverlay.Draw(g, _renderer.Geometry, _renderSettings, a.X, a.Y, a.Width, a.Height);

        if (SelectedLayout() is { } layout)
        {
            using var pen = new Pen(_renderSettings.SelectionColor, _options.SelectedFrameWidth);
            g.DrawRectangle(pen, layout.Rect.X, layout.Rect.Y, layout.Rect.Width, layout.Rect.Height);
            if (HandleRect() is { } handle)
            {
                using var brush = new SolidBrush(_renderSettings.SelectionColor);
                g.FillRectangle(brush, handle);
            }
        }

        if (_preview is { } p) SelectionOverlay.Draw(g, _renderer.Geometry, PreviewAllowed(p) ? _renderSettings : _invalidPreview, p.X, p.Y, p.Width, p.Height);

        g.Restore(state);
    }
    private bool PreviewAllowed(Rectangle cells)
    {
        if (_diagram is null || _selectedFrame is not { } frame) return false;
        var canvas = _diagram.Canvas;
        if (canvas.TryGetCell(cells.X, cells.Y) is not { } from || canvas.TryGetCell(cells.Right - 1, cells.Bottom - 1) is not { } to) return false;
        if (frame is AltFrame alt && alt.Delimiters[^1] >= cells.Height) return false;
        return FrameRules.CheckPlacement(canvas, frame, from, to) is null;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
        if (_diagram is null) return;

        float notches = e.Delta / 120f;
        if ((ModifierKeys & Keys.Control) != 0) _view.ScrollByPixels(0, -notches * _options.WheelScrollPixels);
        else if ((ModifierKeys & Keys.Shift) != 0) _view.ScrollByPixels(-notches * _options.WheelScrollPixels, 0);
        else _view.ZoomAt(new PointF(e.X, e.Y), MathF.Pow(_options.WheelZoomStep, notches));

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
        else if (e.Button == MouseButtons.Left && HandleRect() is { } handle && handle.Contains(Logical(e.Location)))
        {
            StartDrag(Drag.ResizeFrame, e.Location);
        }
        else if (e.Button == MouseButtons.Left && TabAt(e.Location) is { } frame && FrameTabPressed?.Invoke(frame) == true)
        {
            if (frame is not MainFrame && ReferenceEquals(frame, _selectedFrame)) StartDrag(Drag.MoveFrame, e.Location);
        }
        else if (e.Button is MouseButtons.Left or MouseButtons.Right && CellAt(e.Location) is { } cell)
        {
            CellMouseDown?.Invoke(this, new CellMouseEventArgs(cell, e.Button, e.Location));
            if (e.Button == MouseButtons.Left) StartDrag(Drag.Cells, e.Location);
        }
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (_selectedFrame is not null && TabAt(e.Location) is not null) return;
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
        else if (_drag != Drag.None)
        {
            ContinueDrag(e.Location);
            UpdateHover(e.Location);
        }
        else
        {
            UpdateHover(e.Location);
            Cursor = HandleRect() is { } h && h.Contains(Logical(e.Location)) ? Cursors.SizeNWSE : TabAt(e.Location) is not null ? Cursors.Hand : Cursors.Default;
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Middle) StopPanning();
        if (e.Button == MouseButtons.Left && _drag != Drag.None) EndDrag();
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
    private void UpdateBar(ScrollBar bar, float contentPixels, float viewportPixels, float offsetPixels)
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
        bar.SmallChange = (int)_options.WheelScrollPixels;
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

    private PointF Logical(Point screen) => _view.ScreenToLogical(screen);

    private Point ClampedCell(Point screen)
    {
        var (x, y) = _renderer.Geometry.CellAt(Logical(screen));
        return new Point(Math.Clamp(x, 0, _diagram!.Canvas.SizeWidth - 1), Math.Clamp(y, 0, _diagram.Canvas.SizeHeight - 1));
    }

    private Frame? TabAt(Point screen)
    {
        if (_diagram is null || !_showFrames || !ViewportRect.Contains(screen)) return null;
        var geometry = _renderer.FrameGeometry;
        var point = Logical(screen);
        return geometry.Layout(_diagram.Canvas).Reverse().FirstOrDefault(l => geometry.TabRect(l).Contains(point))?.Frame;
    }
    private FrameLayout? SelectedLayout() => _diagram is null || !_showFrames || _selectedFrame is null ? null : _renderer.FrameGeometry.Layout(_diagram.Canvas).FirstOrDefault(l => ReferenceEquals(l.Frame, _selectedFrame));
    private RectangleF? HandleRect()
    {
        if (SelectedLayout() is not { } layout || layout.Frame is MainFrame) return null;
        float size = _options.ResizeHandleSize / _view.Zoom;
        return new RectangleF(layout.Rect.Right - size / 2, layout.Rect.Bottom - size / 2, size, size);
    }

    private void StartDrag(Drag kind, Point screen)
    {
        if ((MouseButtons & MouseButtons.Left) == 0) return;
        _drag = kind;
        _dragStart = _dragLast = ClampedCell(screen);
        Capture = true;
        _dragOrigin = screen;
        _dragMoved = false;
        _autoScroll.Start();
    }
    private void ContinueDrag(Point screen)
    {
        var cell = ClampedCell(screen);
        if (cell == _dragLast) return;
        _dragLast = cell;

        if (_drag == Drag.Cells)
        {
            CellDragged?.Invoke(cell);
            return;
        }

        var f = _selectedFrame!;
        int x = f.FromCell.PosX;
        int y = f.FromCell.PosY;
        int w = f.ColumnCount;
        int h = f.RowCount;
        if (_drag == Drag.MoveFrame)
        {
            x = Math.Clamp(x + cell.X - _dragStart.X, 0, _diagram!.Canvas.SizeWidth - w);
            y = Math.Clamp(y + cell.Y - _dragStart.Y, 0, _diagram.Canvas.SizeHeight - h);
        }
        else
        {
            w = Math.Max(cell.X - x + 1, 1);
            h = Math.Max(cell.Y - y + 1, 1);
        }
        _preview = new Rectangle(x, y, w, h);
        Invalidate();
    }
    private void EndDrag()
    {
        _autoScroll.Stop();
        var preview = _preview;
        var frame = _selectedFrame;
        _drag = Drag.None;
        _preview = null;
        Invalidate();
        if (preview is { } cells && frame is not null) FrameDragged?.Invoke(frame, cells);
    }

    private void AutoScrollStep()
    {
        if (_drag == Drag.None || (MouseButtons & MouseButtons.Left) == 0)
        {
            _autoScroll.Stop();
            _drag = Drag.None;
            _preview = null;
            Invalidate();
            return;
        }

        var mouse = PointToClient(MousePosition);
        var threshold = SystemInformation.DragSize;
        _dragMoved |= Math.Abs(mouse.X - _dragOrigin.X) > threshold.Width || Math.Abs(mouse.Y - _dragOrigin.Y) > threshold.Height;
        if (!_dragMoved) return;

        var view = ViewportRect;
        float dx = EdgeSpeed(mouse.X, view.Width);
        float dy = EdgeSpeed(mouse.Y, view.Height);
        if (dx == 0 && dy == 0) return;

        _view.ScrollByPixels(dx, dy);
        AfterViewChanged(updateBars: true);
        ContinueDrag(new Point(Math.Clamp(mouse.X, 0, Math.Max(view.Width - 1, 0)), Math.Clamp(mouse.Y, 0, Math.Max(view.Height - 1, 0))));
    }
    private float EdgeSpeed(int position, int length)
    {
        int over = position < _options.EdgeScrollZone ? position - _options.EdgeScrollZone : position > length - _options.EdgeScrollZone ? position - (length - _options.EdgeScrollZone) : 0;
        return Math.Clamp(over, -_options.EdgeScrollMaxDistance, _options.EdgeScrollMaxDistance) * _options.EdgeScrollSpeed;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _renderer.Dispose();
            _autoScroll.Dispose();
        }
        base.Dispose(disposing);
    }
}