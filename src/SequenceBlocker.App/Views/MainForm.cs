using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Model;

namespace SequenceBlocker.App.Views;

public sealed class MainForm : Form, IMainView
{
    private const float ButtonZoomStep = 1.25f;

    private readonly MainPresenter _presenter;
    private readonly UserSettings _userSettings = UserSettings.Load(UserSettings.DefaultPath);

    private readonly CanvasControl _canvas = new() { Dock = DockStyle.Fill };
    private readonly SplitContainer _outerSplit = new() { Dock = DockStyle.Fill };
    private readonly SplitContainer _innerSplit = new() { Dock = DockStyle.Fill };

    private readonly ToolStripStatusLabel _cellLabel = new("Cell: -") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _sizeLabel = new("");
    private readonly ToolStripStatusLabel _zoomLabel = new("Zoom: 100%");

    private readonly ToolStripMenuItem _showGridItem = new("Show &Grid") { CheckOnClick = true };
    private readonly ToolStripMenuItem _showFramesItem = new("Show &Frames") { CheckOnClick = true };

    private readonly List<ToolStripItem> _needsDiagram = [];

    public MainForm(string? initialPath = null)
    {
        Text = MainPresenter.AppName;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(640, 400);

        BuildUi();
        RestoreWindow();
        ApplyViewSettings();

        _presenter = new MainPresenter(this, new WinFormsDialogs(this));

        if (initialPath is not null) Shown += (_, _) => _presenter.OpenPath(initialPath);
    }

    public void SetDiagram(Diagram diagram)
    {
        _canvas.Diagram = diagram;
        UpdateCanvasStatus();
    }
    public void RefreshDiagram()
    {
        _canvas.RefreshDiagram();
        UpdateCanvasStatus();
    }
    public void SetTitle(string title) => Text = title;
    public void SetCommandsEnabled(bool hasDiagram)
    {
        foreach (var item in _needsDiagram) item.Enabled = hasDiagram;
    }

    private void BuildUi()
    {
        SuspendLayout();

        _outerSplit.FixedPanel = FixedPanel.Panel1;
        _innerSplit.FixedPanel = FixedPanel.Panel2;
        _outerSplit.Panel1.Controls.Add(Placeholder("Toolbox\n(Not yet created)"));
        _outerSplit.Panel2.Controls.Add(_innerSplit);
        _innerSplit.Panel1.Controls.Add(_canvas);
        _innerSplit.Panel2.Controls.Add(Placeholder("Properties\n(Not yet created)"));

        var menu = BuildMenu();
        var toolbar = BuildToolbar();
        var status = new StatusStrip();
        status.Items.AddRange([_cellLabel, _sizeLabel, _zoomLabel]);

        Controls.Add(_outerSplit);
        Controls.Add(toolbar);
        Controls.Add(menu);
        Controls.Add(status);
        MainMenuStrip = menu;

        _canvas.HoveredCellChanged += (_, _) => _cellLabel.Text = _canvas.HoveredCell is { } c ? $"Cell: ({c.X}, {c.Y})" : "Cell: -";
        _canvas.ViewChanged += (_, _) => UpdateZoomLabel();

        ResumeLayout(performLayout: false);
    }

    private static Label Placeholder(string text) => new() { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = SystemColors.GrayText };

    private MenuStrip BuildMenu()
    {
        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.AddRange(
        [
            Command("&New...", () => _presenter.NewDiagram(), Keys.Control | Keys.N),
            Command("&Open...", () => _presenter.Open(), Keys.Control | Keys.O),
            new ToolStripSeparator(),
            Command("&Save", () => _presenter.Save(), Keys.Control | Keys.S, needsDiagram: true),
            Command("Save &As...", () => _presenter.SaveAs(), Keys.Control | Keys.Shift | Keys.S, needsDiagram: true),
            new ToolStripSeparator(),
            Command("E&xit", Close, Keys.None, shortcutText: "Alt+F4")
        ]);

        _showGridItem.CheckedChanged += (_, _) => _canvas.ShowGrid = _showGridItem.Checked;
        _showFramesItem.CheckedChanged += (_, _) => _canvas.ShowFrames = _showFramesItem.Checked;

        var view = new ToolStripMenuItem("&View");
        view.DropDownItems.AddRange(
        [
            Command("Zoom &In", () => _canvas.ZoomBy(ButtonZoomStep), Keys.Control | Keys.Oemplus, needsDiagram: true, shortcutText: "Ctrl++"),
            Command("Zoom &Out", () => _canvas.ZoomBy(1 / ButtonZoomStep), Keys.Control | Keys.OemMinus, needsDiagram: true, shortcutText: "Ctrl+-"),
            Command("&Actual Size", () => _canvas.SetZoom(1f), Keys.Control | Keys.D0, needsDiagram: true),
            Command("&Fit to Window", () => _canvas.ZoomToFit(), Keys.Control | Keys.D9, needsDiagram: true),
            new ToolStripSeparator(),
            _showGridItem,
            _showFramesItem
        ]);

        var help = new ToolStripMenuItem("&Help");
        help.DropDownItems.Add(Command("&About", ShowAbout));

        var menu = new MenuStrip();
        menu.Items.AddRange([file, view, help]);
        return menu;
    }

    private ToolStrip BuildToolbar()
    {
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        toolbar.Items.AddRange(
        [
            Button("New", () => _presenter.NewDiagram()),
            Button("Open", () => _presenter.Open()),
            Button("Save", () => _presenter.Save(), needsDiagram: true),
            new ToolStripSeparator(),
            Button("Zoom -", () => _canvas.ZoomBy(1 / ButtonZoomStep), needsDiagram: true),
            Button("Zoom +", () => _canvas.ZoomBy(ButtonZoomStep), needsDiagram: true),
            Button("100%", () => _canvas.SetZoom(1f), needsDiagram: true),
            Button("Fit", () => _canvas.ZoomToFit(), needsDiagram: true)
        ]);
        return toolbar;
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        _outerSplit.Panel1MinSize = 120;
        _outerSplit.Panel2MinSize = 300;
        int left = Math.Clamp(200, _outerSplit.Panel1MinSize, Math.Max(_outerSplit.Panel1MinSize, _outerSplit.Width - _outerSplit.Panel2MinSize - _outerSplit.SplitterWidth));
        _outerSplit.SplitterDistance = left;

        int innerWidth = _outerSplit.Width - left - _outerSplit.SplitterWidth;
        _innerSplit.Panel1MinSize = 200;
        _innerSplit.Panel2MinSize = 160;
        _innerSplit.SplitterDistance = Math.Clamp(innerWidth - 260 - _innerSplit.SplitterWidth, _innerSplit.Panel1MinSize, Math.Max(_innerSplit.Panel1MinSize, innerWidth - _innerSplit.Panel2MinSize - _innerSplit.SplitterWidth));
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) return;

        if (!_presenter.ConfirmCanClose())
        {
            e.Cancel = true;
            return;
        }

        SaveUserSettings();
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

    private void ApplyViewSettings()
    {
        _showGridItem.Checked = _userSettings.ShowGrid;
        _showFramesItem.Checked = _userSettings.ShowFrames;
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
        _userSettings.Save(UserSettings.DefaultPath);
    }

    private void UpdateZoomLabel() => _zoomLabel.Text = $"Zoom: {(int)Math.Round(_canvas.Zoom * 100)}%";
    private void UpdateCanvasStatus() => _sizeLabel.Text = _canvas.Diagram is { } d ? $"Canvas: {d.Canvas.SizeWidth}x{d.Canvas.SizeHeight}" : "";
    private void ShowAbout() => MessageBox.Show(this, "SequenceBlocker\nSequence diagram editor", "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
