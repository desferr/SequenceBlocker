using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Model;

namespace SequenceBlocker.App.Views;

internal sealed class NewDiagramDialog : Form
{
    private readonly TextBox _name = new() { Text = "Untitled", Dock = DockStyle.Fill };
    private readonly NumericUpDown _width = new() { Minimum = Canvas.MinSize, Maximum = Canvas.MaxSize, Value = 8, Dock = DockStyle.Left, Width = 80 };
    private readonly NumericUpDown _height = new() { Minimum = Canvas.MinSize, Maximum = Canvas.MaxSize, Value = 20, Dock = DockStyle.Left, Width = 80 };
    private readonly TextBox _description = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };

    public NewDiagramRequest? Result { get; private set; }

    public NewDiagramDialog(EditorSettings options)
    {
        Text = "New diagram";
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 290);

        _name.Text = options.DiagramName;
        _width.Value = options.DiagramWidth;
        _height.Value = options.DiagramHeight;

        var ok = new Button { Text = "OK", AutoSize = true, MinimumSize = new Size(80, 28) };
        var cancel = new Button { Text = "Cancel", AutoSize = true, MinimumSize = new Size(80, 28), DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Confirm();
        AcceptButton = ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddRow(table, 0, "Name:", _name);
        AddRow(table, 1, "Width (cells):", _width);
        AddRow(table, 2, "Height (cells):", _height);
        AddRow(table, 3, "Description:", _description, topAligned: true);
        table.Controls.Add(buttons, 0, 4);
        table.SetColumnSpan(buttons, 2);

        Controls.Add(table);
    }

    private static void AddRow(TableLayoutPanel table, int row, string label, Control editor, bool topAligned = false)
    {
        var text = new Label { Text = label, AutoSize = true, Margin = new Padding(0, 6, 8, 6), Anchor = topAligned ? AnchorStyles.Top | AnchorStyles.Left : AnchorStyles.Left };
        editor.Margin = new Padding(0, 3, 0, 3);
        table.Controls.Add(text, 0, row);
        table.Controls.Add(editor, 1, row);
    }

    private void Confirm()
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show(this, "Enter a diagram name.", "New diagram", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _name.Focus();
            return;
        }

        Result = new NewDiagramRequest(_name.Text.Trim(), (int)_width.Value, (int)_height.Value, _description.Text.Trim());
        DialogResult = DialogResult.OK;
    }
}