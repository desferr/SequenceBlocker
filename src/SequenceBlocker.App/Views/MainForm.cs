using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.App.Views;

public sealed class MainForm : Form, IMainView, IEditorView
{
    private readonly MainPresenter _presenter;
    private readonly EditingPresenter _editing;
    private readonly FramePresenter _framePresenter;
    private readonly UserSettings _userSettings = UserSettings.Load(UserSettings.DefaultPath);

    private readonly CanvasControl _canvas = new() { Dock = DockStyle.Fill };
    private readonly DiagramPanel _diagramPanel = new() { Dock = DockStyle.Top };
    private readonly ToolboxPanel _toolbox = new() { Dock = DockStyle.Fill };
    private readonly SplitContainer _outerSplit = new() { Dock = DockStyle.Fill };
    private readonly SplitContainer _innerSplit = new() { Dock = DockStyle.Fill };
    private readonly ContextMenuStrip _cellMenu = new();
    private readonly PropertiesPanel _properties = new() { Dock = DockStyle.Fill };

    private readonly ToolStripStatusLabel _cellLabel = new("Cell: -") { AutoSize = false, Width = 110, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _toolLabel = new("Tool: Select") { AutoSize = false, Width = 170, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _messageLabel = new("") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _sizeLabel = new("");
    private readonly ToolStripStatusLabel _zoomLabel = new("Zoom: 100%");
    private readonly System.Windows.Forms.Timer _messageTimer = new();

    private readonly ToolStripMenuItem _showGridItem = new("Show &Grid") { CheckOnClick = true };
    private readonly ToolStripMenuItem _showFramesItem = new("Show &Frames") { CheckOnClick = true };
    private readonly ToolStripMenuItem _confirmDiscardItem = new("Confirm before deleting &data") { CheckOnClick = true };

    private readonly List<ToolStripItem> _undoItems = [];
    private readonly List<ToolStripItem> _redoItems = [];

    private readonly List<ToolStripItem> _needsDiagram = [];

    public bool IsEditingText => EditedControl() is not null;

    public MainForm(string? initialPath = null)
    {
        Text = MainPresenter.AppName;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(640, 400);

        BuildUi();
        RestoreWindow();
        ApplyViewSettings();
        ApplySettings();

        _presenter = new MainPresenter(this, new WinFormsDialogs(this, _userSettings), () => _userSettings.Editor.HistoryDepth);
        _editing = new EditingPresenter(this, new WinFormsEditorDialogs(this), () => _presenter.Editor, _userSettings);
        _framePresenter = new FramePresenter(this, _editing, () => _presenter.Editor);
        _properties.Attach(new InspectorPresenter(this, new WinFormsEditorDialogs(this), () => _presenter.Editor, _userSettings), _framePresenter, _editing);

        if (initialPath is not null) Shown += (_, _) => _presenter.OpenPath(initialPath);
    }

    public void SetDiagram(Diagram diagram)
    {
        _canvas.Diagram = diagram;
        _editing.Reset();
        UpdateCanvasStatus();
        _diagramPanel.ShowDiagram(diagram);
    }
    public void RestoreDiagram(Diagram previous, Diagram current)
    {
        _canvas.ReplaceDiagram(current);
        _editing.Rebind(previous, current);
        _diagramPanel.ShowDiagram(current);
        _properties.RequestRefresh();
        UpdateCanvasStatus();
    }
    public void RefreshDiagram()
    {
        _canvas.RefreshDiagram();
        UpdateCanvasStatus();
        _editing.Revalidate();
        _diagramPanel.ShowDiagram(_canvas.Diagram);
        _properties.RequestRefresh();
    }
    public void SetTitle(string title) => Text = title;
    public void SetCommandsEnabled(bool hasDiagram)
    {
        foreach (var item in _needsDiagram) item.Enabled = hasDiagram;
    }
    public void SetSelection(Point? cell)
    {
        _canvas.SelectedCell = cell;
        _properties.RequestRefresh();
    }
    public void EnsureCellVisible(Point cell) => _canvas.EnsureCellVisible(cell);
    public void SetActiveTool(EditorTool tool)
    {
        _toolbox.SetActiveTool(tool);
        _toolLabel.Text = $"Tool: {EditorTools.Title(tool)}";
    }
    public void FocusProperties() => _properties.FocusFirst();
    public void SetSelectedArea(Rectangle? cells)
    {
        _canvas.SelectedArea = cells;
        _properties.RequestRefresh();
    }
    public void SetSelectedFrame(Frame? frame)
    {
        _canvas.SelectedFrame = frame;
        _properties.RequestRefresh();
    }
    public void SetHistoryState(bool canUndo, bool canRedo)
    {
        foreach (var item in _undoItems) item.Enabled = canUndo;
        foreach (var item in _redoItems) item.Enabled = canRedo;
    }

    public void ShowMessage(string text, MessageKind kind)
    {
        _messageTimer.Stop();
        _messageLabel.Text = text;
        _messageLabel.ForeColor = kind == MessageKind.Error ? _userSettings.Editor.ErrorColor : SystemColors.ControlText;
        if (text.Length > 0) _messageTimer.Start();
    }

    private void BuildUi()
    {
        SuspendLayout();

        _outerSplit.FixedPanel = FixedPanel.Panel1;
        _innerSplit.FixedPanel = FixedPanel.Panel2;
        _outerSplit.Panel1.Controls.Add(_toolbox);
        _outerSplit.Panel1.Controls.Add(_diagramPanel);
        _diagramPanel.InfoEdited += (name, description) => _editing.SetDiagramInfo(name, description);
        _diagramPanel.SizeEdited += (width, height) => _editing.ResizeCanvas(width, height);
        _outerSplit.Panel2.Controls.Add(_innerSplit);
        _innerSplit.Panel1.Controls.Add(_canvas);
        _innerSplit.Panel2.Controls.Add(_properties);

        var menu = BuildMenu();
        var toolbar = BuildToolbar();
        var status = new StatusStrip();
        status.Items.AddRange([_cellLabel, _toolLabel, _messageLabel, _sizeLabel, _zoomLabel]);
        BuildCellMenu();

        Controls.Add(_outerSplit);
        Controls.Add(toolbar);
        Controls.Add(menu);
        Controls.Add(status);
        MainMenuStrip = menu;

        _toolbox.ToolSelected += (_, tool) => _editing.SetTool(tool);

        _canvas.HoveredCellChanged += (_, _) => _cellLabel.Text = _canvas.HoveredCell is { } c ? $"Cell: ({c.X}, {c.Y})" : "Cell: -";
        _canvas.ViewChanged += (_, _) => UpdateZoomLabel();
        _canvas.CellMouseDown += OnCanvasCellMouseDown;
        _canvas.CellDoubleClicked += (_, e) => _editing.CellDoubleClicked(e.Cell);
        _canvas.KeyDown += OnCanvasKeyDown;
        _canvas.FrameTabPressed = frame => _editing.FrameTabClicked(frame);
        _canvas.CellDragged += cell => _editing.CellDragged(cell);
        _canvas.FrameDragged += (frame, cells) => _framePresenter.SetBounds(frame, cells);

        _messageTimer.Tick += (_, _) =>
        {
            _messageTimer.Stop();
            _messageLabel.Text = "";
        };

        ResumeLayout(performLayout: false);
    }

    private MenuStrip BuildMenu()
    {
        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.AddRange(
        [
            Command("&New...", () => Committed(() => _presenter.NewDiagram()), Keys.Control | Keys.N),
            Command("&Open...", () => Committed(() => _presenter.Open()), Keys.Control | Keys.O),
            new ToolStripSeparator(),
            Command("&Save", () => Committed(() => _presenter.Save()), Keys.Control | Keys.S, needsDiagram: true),
            Command("Save &As...", () => Committed(() => _presenter.SaveAs()), Keys.Control | Keys.Shift | Keys.S, needsDiagram: true),
            new ToolStripSeparator(),
            Command("E&xit", Close, Keys.None, shortcutText: "Alt+F4")
        ]);

        _confirmDiscardItem.CheckedChanged += (_, _) => _userSettings.ConfirmDataLoss = _confirmDiscardItem.Checked;

        var edit = new ToolStripMenuItem("&Edit");
        edit.DropDownItems.AddRange(
        [
            Track(_undoItems, Command("&Undo", Undo, Keys.Control | Keys.Z)),
            Track(_redoItems, Command("&Redo", Redo, Keys.Control | Keys.Y)),
            new ToolStripSeparator(),
            Command("&Apply Tool", () => _editing.ApplyTool(), needsDiagram: true, shortcutText: "Space"),
            new ToolStripSeparator(),
            Command("Cu&t", () => _editing.Cut(), Keys.Control | Keys.X, needsDiagram: true),
            Command("&Copy", () => _editing.Copy(), Keys.Control | Keys.C, needsDiagram: true),
            Command("&Paste", () => _editing.Paste(), Keys.Control | Keys.V, needsDiagram: true),
            Command("&Delete", () => _editing.DeleteSelected(), Keys.Delete, needsDiagram: true),
            new ToolStripSeparator(),
            Command("&Edit Block...", () => _editing.EditSelected(), Keys.F2, needsDiagram: true),
            new ToolStripSeparator(),
            Command("Se&ttings...", ShowSettings),
            new ToolStripSeparator(),
            _confirmDiscardItem
        ]);

        _showGridItem.CheckedChanged += (_, _) => _canvas.ShowGrid = _showGridItem.Checked;
        _showFramesItem.CheckedChanged += (_, _) => _canvas.ShowFrames = _showFramesItem.Checked;

        var view = new ToolStripMenuItem("&View");
        view.DropDownItems.AddRange(
        [
            Command("Zoom &In", () => _canvas.ZoomBy(_userSettings.Editor.ButtonZoomStep), Keys.Control | Keys.Oemplus, needsDiagram: true, shortcutText: "Ctrl++"),
            Command("Zoom &Out", () => _canvas.ZoomBy(1 / _userSettings.Editor.ButtonZoomStep), Keys.Control | Keys.OemMinus, needsDiagram: true, shortcutText: "Ctrl+-"),
            Command("&Actual Size", () => _canvas.SetZoom(1f), Keys.Control | Keys.D0, needsDiagram: true),
            Command("&Fit to Window", () => _canvas.ZoomToFit(), Keys.Control | Keys.D9, needsDiagram: true),
            new ToolStripSeparator(),
            _showGridItem,
            _showFramesItem
        ]);

        var help = new ToolStripMenuItem("&Help");
        help.DropDownItems.Add(Command("&About", ShowAbout));

        var menu = new MenuStrip();
        menu.Items.AddRange([file, edit, view, help]);
        return menu;
    }

    private ToolStrip BuildToolbar()
    {
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        toolbar.Items.AddRange(
        [
            Button("New", () => Committed(() => _presenter.NewDiagram())),
            Button("Open", () => Committed(() => _presenter.Open())),
            Button("Save", () => Committed(() => _presenter.Save()), needsDiagram: true),
            new ToolStripSeparator(),
            Track(_undoItems, Button("Undo", Undo)),
            Track(_redoItems, Button("Redo", Redo)),
            new ToolStripSeparator(),
            Button("Zoom -", () => _canvas.ZoomBy(1 / _userSettings.Editor.ButtonZoomStep), needsDiagram: true),
            Button("Zoom +", () => _canvas.ZoomBy(_userSettings.Editor.ButtonZoomStep), needsDiagram: true),
            Button("100%", () => _canvas.SetZoom(1f), needsDiagram: true),
            Button("Fit", () => _canvas.ZoomToFit(), needsDiagram: true)
        ]);
        return toolbar;
    }

    private void BuildCellMenu()
    {
        var setBlock = new ToolStripMenuItem("Set &Block");
        foreach (var tool in EditorTools.All.Where(EditorTools.IsBlockTool))
        {
            var item = new ToolStripMenuItem(EditorTools.Title(tool));
            item.Click += (_, _) => _editing.PlaceBlock(tool);
            setBlock.DropDownItems.Add(item);
        }

        var edit = new ToolStripMenuItem("&Edit...");
        var cut = new ToolStripMenuItem("Cu&t");
        var copy = new ToolStripMenuItem("&Copy");
        var paste = new ToolStripMenuItem("&Paste");
        var delete = new ToolStripMenuItem("&Delete");
        edit.Click += (_, _) => _editing.EditSelected();
        cut.Click += (_, _) => _editing.Cut();
        copy.Click += (_, _) => _editing.Copy();
        paste.Click += (_, _) => _editing.Paste();
        delete.Click += (_, _) => _editing.DeleteSelected();

        _cellMenu.Items.AddRange([setBlock, edit, new ToolStripSeparator(), cut, copy, paste, delete]);
        _cellMenu.Opening += (_, _) =>
        {
            bool hasBlock = _editing.SelectedBlock is not null;
            edit.Enabled = cut.Enabled = copy.Enabled = delete.Enabled = hasBlock;
            paste.Enabled = _editing.HasClipboard;
        };
    }

    private ToolStripMenuItem Command(string text, Action action, Keys keys = Keys.None, bool needsDiagram = false, string? shortcutText = null)
    {
        var item = new ToolStripMenuItem(text) { ShortcutKeys = keys };
        if (shortcutText is not null) item.ShortcutKeyDisplayString = shortcutText;
        item.Click += (_, _) => action();
        if (needsDiagram) _needsDiagram.Add(item);
        return item;
    }
    private ToolStripButton Button(string text, Action action, bool needsDiagram = false)
    {
        var button = new ToolStripButton(text);
        button.Click += (_, _) => action();
        if (needsDiagram) _needsDiagram.Add(button);
        return button;
    }

    private void OnCanvasCellMouseDown(object? sender, CellMouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if ((ModifierKeys & Keys.Shift) != 0 && _editing.ActiveTool == EditorTool.Select) _editing.Extend(e.Cell);
            else _editing.CellClicked(e.Cell);
        }
        else
        {
            _editing.CellRightClicked(e.Cell);
            _cellMenu.Show(_canvas, e.Location);
        }
    }
    private void OnCanvasKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Modifiers == Keys.Shift && e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            int dx = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
            int dy = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
            _editing.MoveSelection(dx, dy, extend: true);
            e.Handled = e.SuppressKeyPress = true;
            return;
        }

        if (e.Modifiers != Keys.None) return;

        switch (e.KeyCode)
        {
            case Keys.Left: _editing.MoveSelection(-1, 0); break;
            case Keys.Right: _editing.MoveSelection(1, 0); break;
            case Keys.Up: _editing.MoveSelection(0, -1); break;
            case Keys.Down: _editing.MoveSelection(0, 1); break;
            case Keys.Enter: _editing.EditSelected(); break;
            case Keys.Escape: _editing.Escape(); break;
            case Keys.Space: _editing.ApplyTool(); break;
            default:
                if (DigitOf(e.KeyCode) is not { } digit || EditorTools.FromDigit(digit) is not { } tool) return;
                _editing.SetTool(tool);
                break;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
    }
    private static int? DigitOf(Keys keys) => keys switch
    {
        >= Keys.D0 and <= Keys.D9 => keys - Keys.D0,
        >= Keys.NumPad0 and <= Keys.NumPad9 => keys - Keys.NumPad0,
        _ => null
    };

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        _outerSplit.Panel1MinSize = 120;
        _outerSplit.Panel2MinSize = 300;
        int left = Math.Clamp(_userSettings.Editor.LeftPanelWidth, _outerSplit.Panel1MinSize, Math.Max(_outerSplit.Panel1MinSize, _outerSplit.Width - _outerSplit.Panel2MinSize - _outerSplit.SplitterWidth));
        _outerSplit.SplitterDistance = left;

        int innerWidth = _outerSplit.Width - left - _outerSplit.SplitterWidth;
        _innerSplit.Panel1MinSize = 200;
        _innerSplit.Panel2MinSize = 160;
        _innerSplit.SplitterDistance = Math.Clamp(innerWidth - _userSettings.Editor.RightPanelWidth - _innerSplit.SplitterWidth, _innerSplit.Panel1MinSize, Math.Max(_innerSplit.Panel1MinSize, innerWidth - _innerSplit.Panel2MinSize - _innerSplit.SplitterWidth));
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) return;

        _diagramPanel.Commit();
        _properties.Commit();
        if (!_presenter.ConfirmCanClose())
        {
            e.Cancel = true;
            return;
        }

        SaveUserSettings();
    }

    protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData)
    {
        var edited = EditedControl();
        if (edited is not null && keyData is Keys.Delete or (Keys.Control | Keys.C) or (Keys.Control | Keys.V) or (Keys.Control | Keys.X)) return false;

        if (keyData == (Keys.Control | Keys.Z) && edited is TextBoxBase { CanUndo: true }) return false;

        if (keyData is (Keys.Control | Keys.Y) or (Keys.Control | Keys.Shift | Keys.Z))
        {
            if (edited is not TextBoxBase { CanUndo: true } )Redo();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _messageTimer.Dispose();
        base.Dispose(disposing);
    }

    private void RestoreWindow()
    {
        Size = new Size(1200, 800);
        StartPosition = FormStartPosition.CenterScreen;

        if (_userSettings is { WindowX: { } x, WindowY: { } y, WindowWidth: { } w, WindowHeight: { } h })
        {
            var bounds = new Rectangle(x, y, w, h);
            if (Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(bounds)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = bounds;
            }
        }

        if (_userSettings.WindowMaximized) WindowState = FormWindowState.Maximized;
    }

    private Control? EditedControl()
    {
        Control? c = ActiveControl;
        while (c is not null)
        {
            if (c is TextBoxBase or UpDownBase) return c;
            c = (c as ContainerControl)?.ActiveControl;
        }
        return null;
    }

    private void ApplyViewSettings()
    {
        _showGridItem.Checked = _userSettings.ShowGrid;
        _showFramesItem.Checked = _userSettings.ShowFrames;
        _confirmDiscardItem.Checked = _userSettings.ConfirmDataLoss;
        _canvas.ShowGrid = _userSettings.ShowGrid;
        _canvas.ShowFrames = _userSettings.ShowFrames;
    }

    private void SaveUserSettings()
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _userSettings.WindowX = bounds.X;
        _userSettings.WindowY = bounds.Y;
        _userSettings.WindowWidth = bounds.Width;
        _userSettings.WindowHeight = bounds.Height;
        _userSettings.WindowMaximized = WindowState == FormWindowState.Maximized;
        _userSettings.ShowGrid = _showGridItem.Checked;
        _userSettings.ShowFrames = _showFramesItem.Checked;
        _userSettings.ConfirmDataLoss = _confirmDiscardItem.Checked;
        _userSettings.Save(UserSettings.DefaultPath);
    }

    private void UpdateZoomLabel() => _zoomLabel.Text = $"Zoom: {(int)Math.Round(_canvas.Zoom * 100)}%";
    private void UpdateCanvasStatus() => _sizeLabel.Text = _canvas.Diagram is { } d ? $"Canvas: {d.Canvas.SizeWidth}x{d.Canvas.SizeHeight}" : "";
    private void ShowAbout() => MessageBox.Show(this, "SequenceBlocker\nSequence diagram editor", "About", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void ApplySettings()
    {
        _canvas.Options = _userSettings.Editor;
        _canvas.RenderSettings = _userSettings.Render;
        _messageTimer.Interval = _userSettings.Editor.MessageDurationMs;
        _properties.RequestRefresh();
    }
    private void ShowSettings()
    {
        using var dialog = new SettingsDialog(_userSettings);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _userSettings.Editor = dialog.Editor;
        _userSettings.Render = dialog.Render_;
        ApplySettings();
        _userSettings.Save(UserSettings.DefaultPath);
    }

    private void Undo() => Committed(() => _presenter.Undo());
    private void Redo() => Committed(() => _presenter.Redo());

    private static T Track<T>(List<ToolStripItem> list, T item) where T : ToolStripItem
    {
        list.Add(item);
        return item;
    }

    private void Committed(Action action)
    {
        _diagramPanel.Commit();
        _properties.Commit();
        action();
    }
}
