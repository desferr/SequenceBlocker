using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Settings;

namespace SequenceBlocker.App.Views;

internal sealed class WinFormsDialogs(IWin32Window owner, UserSettings settings) : IDialogs
{
    private const string Filter = "SequenceBlocker diagrams (*.seqd)|*.seqd|All files (*.*)|*.*";
    private const string Caption = "SequenceBlocker";

    public NewDiagramRequest? AskNewDiagram()
    {
        using var dialog = new NewDiagramDialog(settings.Editor);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Result : null;
    }

    public string? AskOpenPath()
    {
        using var dialog = new OpenFileDialog { Filter = Filter, Title = "Open diagram" };
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    }

    public string? AskSavePath(string suggestedFileName)
    {
        using var dialog = new SaveFileDialog { Filter = Filter, Title = "Save diagram", FileName = suggestedFileName, DefaultExt = "seqd", AddExtension = true, OverwritePrompt = true };
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    }

    public UnsavedChangesChoice AskSaveChanges(string documentName) => MessageBox.Show(owner, $"Save changes to \"{documentName}\"?", Caption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
    {
        DialogResult.Yes => UnsavedChangesChoice.Save,
        DialogResult.No => UnsavedChangesChoice.Discard,
        _ => UnsavedChangesChoice.Cancel
    };

    public void ShowError(string message) => MessageBox.Show(owner, message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
}