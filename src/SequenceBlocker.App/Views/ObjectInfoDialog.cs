using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Views;

internal sealed class ObjectInfoDialog : Form
{
    private readonly TextBox _class = new() { Dock = DockStyle.Fill };
    private readonly TextBox _name = new() { Dock = DockStyle.Fill };
    private readonly Label _preview = new() { AutoSize = true, ForeColor = SystemColors.GrayText };

    public ObjectInfo? Result { get; private set; }

    public ObjectInfoDialog(string title, ObjectInfo? initial)
    {
        Text = title;
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(380, 170);

        _class.Text = initial?.Class ?? "";
        _name.Text = initial?.Name ?? "";
        _class.TextChanged += (_, _) => UpdatePreview();
        _name.TextChanged += (_, _) => UpdatePreview();

        var ok = new Button { Text = "OK", AutoSize = true, MinimumSize = new Size(80, 28) };
        var cancel = new Button { Text = "Cancel", AutoSize = true, MinimumSize = new Size(80, 28), DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Confirm();
        AcceptButton = ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        AddRow(table, 0, "Class:", _class);
        AddRow(table, 1, "Name (optional):", _name);
        table.Controls.Add(new Label { Text = "Shown as:", AutoSize = true, Margin = new Padding(0, 6, 8, 6) }, 0, 2);
        table.Controls.Add(_preview, 1, 2);
        table.Controls.Add(buttons, 0, 3);
        table.SetColumnSpan(buttons, 2);

        Controls.Add(table);
        UpdatePreview();
    }

    private static void AddRow(TableLayoutPanel table, int row, string label, Control editor)
    {
        editor.Margin = new Padding(0, 3, 0, 3);
        table.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 6, 8, 6), Anchor = AnchorStyles.Left }, 0, row);
        table.Controls.Add(editor, 1, row);
    }
    private void UpdatePreview() => _preview.Text = $"{_name.Text.Trim()}:{_class.Text.Trim()}";
    private void Confirm()
    {
        if (string.IsNullOrWhiteSpace(_class.Text))
        {
            MessageBox.Show(this, "Enter the class of the object.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _class.Focus();
            return;
        }

        Result = new ObjectInfo(_class.Text, _name.Text);
        DialogResult = DialogResult.OK;
    }
}