using SequenceBlocker.App.Presenters;

namespace SequenceBlocker.App.Views;

internal sealed class ToolboxPanel : UserControl
{
    private sealed class Item(EditorTool tool)
    {
        public EditorTool Tool { get; } = tool;
        public override string ToString() => $"{EditorTools.Digit(Tool)}   {EditorTools.Title(Tool)}";
    }

    private readonly ListBox _list = new() { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None };
    private bool _updating;

    public event EventHandler<EditorTool>? ToolSelected;

    public ToolboxPanel()
    {
        var caption = new Label { Text = "Tools (keys 1-9, 0; Space applies)", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6, 6, 0, 6) };

        foreach (var tool in EditorTools.All) _list.Items.Add(new Item(tool));
        _list.SelectedIndex = 0;
        _list.SelectedIndexChanged += (_, _) => { if (!_updating && _list.SelectedItem is Item item) ToolSelected?.Invoke(this, item.Tool); };

        Controls.Add(_list);
        Controls.Add(caption);
    }

    public void SetActiveTool(EditorTool tool)
    {
        _updating = true;
        try
        {
            _list.SelectedIndex = (int)tool;
        }
        finally
        {
            _updating = false;
        }
    }
}