using SequenceBlocker.App.Interfaces;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Views;

internal sealed class WinFormsEditorDialogs(IWin32Window owner) : IEditorDialogs
{
    public ObjectInfo? AskObjectInfo(string title, ObjectInfo? initial)
    {
        using var dialog = new ObjectInfoDialog(title, initial);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Result : null;
    }

    public bool Confirm(string message) => MessageBox.Show(owner, message, "SequenceBlocker", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
}