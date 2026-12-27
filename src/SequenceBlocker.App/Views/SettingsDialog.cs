using SequenceBlocker.App.Settings;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.App.Views;

internal sealed class SettingsDialog : Form
{
    private readonly PropertyGrid _editorGrid = new() { Dock = DockStyle.Fill };
    private readonly PropertyGrid _renderGrid = new() { Dock = DockStyle.Fill };

    public EditorSettings Editor => (EditorSettings)_editorGrid.SelectedObject!;
    public RenderSettings Render_ => (RenderSettings)_renderGrid.SelectedObject!;

    public SettingsDialog(UserSettings settings)
    {
        Text = "Settings";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 560);

        _editorGrid.SelectedObject = UserSettings.Copy(settings.Editor);
        _renderGrid.SelectedObject = UserSettings.Copy(settings.Render);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var editorPage = new TabPage("Editor");
        var renderPage = new TabPage("Diagram");
        editorPage.Controls.Add(_editorGrid);
        renderPage.Controls.Add(_renderGrid);
        tabs.TabPages.AddRange([editorPage, renderPage]);

        var ok = new Button { Text = "OK", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        var reset = new Button { Text = "Defaults", AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (UserSettings.Check(Render_) is { } error)
            {
                MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Editor.Normalize();
            DialogResult = DialogResult.OK;
        };
        reset.Click += (_, _) =>
        {
            _editorGrid.SelectedObject = new EditorSettings();
            _renderGrid.SelectedObject = new RenderSettings();
        };
        AcceptButton = ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.AddRange([cancel, ok, reset]);

        Controls.Add(tabs);
        Controls.Add(buttons);
    }
}