using System.Drawing;
using SequenceBlocker.App.Presenters;

namespace SequenceBlocker.App.Interfaces;

public enum MessageKind { Info, Error }

public interface IEditorView
{
    void SetSelection(Point? cell);
    void EnsureCellVisible(Point cell);
    void SetActiveTool(EditorTool tool);
    void ShowMessage(string text, MessageKind kind);
    void FocusProperties();
}