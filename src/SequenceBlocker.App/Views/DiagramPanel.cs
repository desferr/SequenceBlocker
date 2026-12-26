using SequenceBlocker.Core.Model;

namespace SequenceBlocker.App.Views;

internal sealed class DiagramPanel : UserControl
{
    private readonly TextBox _name = new() { Dock = DockStyle.Top, PlaceholderText = "Diagram name" };
    private readonly TextBox _description = new() { Dock = DockStyle.Top, Multiline = true, Height = 80, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Description" };
    private readonly NumericUpDown _width = new() { Minimum = Canvas.MinSize, Maximum = Canvas.MaxSize, Width = 60 };
    private readonly NumericUpDown _height = new() { Minimum = Canvas.MinSize, Maximum = Canvas.MaxSize, Width = 60 };
    private Diagram? _diagram;
    private bool _updating;

    public event Action<string, string>? InfoEdited;
    public event Action<int, int>? SizeEdited;

    public DiagramPanel()
    {
        AutoSize = true;
        Padding = new Padding(6);
        Enabled = false;
        _name.Font = new Font(Font.FontFamily, 13f);

        var size = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
        size.Controls.AddRange(
        [
            new Label { Text = "Size:", AutoSize = true, Anchor = AnchorStyles.Left },
            _width,
            new Label { Text = "x", AutoSize = true, Anchor = AnchorStyles.Left },
            _height
        ]);

        Controls.Add(size);
        Controls.Add(_description);
        Controls.Add(_name);

        _name.Leave += (_, _) => CommitInfo();
        _description.Leave += (_, _) => CommitInfo();
        _name.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { CommitInfo(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { ShowDiagram(_diagram); e.SuppressKeyPress = true; }
        };
        _description.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { ShowDiagram(_diagram); e.SuppressKeyPress = true; }
        };
        _width.ValueChanged += (_, _) => CommitSize();
        _height.ValueChanged += (_, _) => CommitSize();
    }

    public void ShowDiagram(Diagram? diagram)
    {
        _diagram = diagram;
        Enabled = diagram is not null;
        if (diagram is null) return;

        _updating = true;
        _name.Text = diagram.Name;
        _description.Text = diagram.Description.ReplaceLineEndings(Environment.NewLine);
        _width.Value = diagram.Canvas.SizeWidth;
        _height.Value = diagram.Canvas.SizeHeight;
        _updating = false;
    }

    public void Commit()
    {
        if (_diagram is null) return;

        string name = _name.Text;
        string description = _description.Text;
        _updating = true;
        int width = (int)_width.Value;
        int height = (int)_height.Value;
        _updating = false;

        InfoEdited?.Invoke(name, description);
        SizeEdited?.Invoke(width, height);
        ShowDiagram(_diagram);
    }

    private void CommitInfo()
    {
        if (_updating || _diagram is null) return;
        InfoEdited?.Invoke(_name.Text, _description.Text);
        ShowDiagram( _diagram);
    }
    private void CommitSize()
    {
        if (_updating || _diagram is null) return;
        SizeEdited?.Invoke((int)_width.Value, (int)_height.Value);
        ShowDiagram(_diagram);
    }
}