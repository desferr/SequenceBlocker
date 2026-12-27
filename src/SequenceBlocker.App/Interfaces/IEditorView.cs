using System.Drawing;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.App.Interfaces;

public enum MessageKind { Info, Error }

public interface IEditorView
{
    void SetSelection(Point? cell);
    void EnsureCellVisible(Point cell);
    void SetActiveTool(EditorTool tool);
    void ShowMessage(string text, MessageKind kind);
    void FocusProperties();
    void SetSelectedArea(Rectangle? cells);
    void SetSelectedFrame(Frame? frame);
}