using System.Drawing;
using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Tests.AppLogic;

internal sealed class FakeEditorView : IEditorView
{
    public Point? Selection { get; private set; }
    public Point? LastVisible { get; private set; }
    public EditorTool Tool { get; private set; } = EditorTool.Select;
    public List<(string Text, MessageKind Kind)> Messages { get; } = [];

    public string LastText => Messages.Count == 0 ? "" : Messages[^1].Text;
    public MessageKind LastKind => Messages.Count == 0 ? MessageKind.Info : Messages[^1].Kind;

    public void SetSelection(Point? cell) => Selection = cell;
    public void EnsureCellVisible(Point cell) => LastVisible = cell;
    public void SetActiveTool(EditorTool tool) => Tool = tool;
    public void ShowMessage(string text, MessageKind kind) => Messages.Add((text, kind));
}

internal sealed class FakeEditorDialogs : IEditorDialogs
{
    public ObjectInfo? ObjectInfoAnswer { get; set; }
    public bool ConfirmAnswer { get; set; } = true;

    public int ObjectInfoAsked { get; private set; }
    public int ConfirmAsked { get; private set; }
    public ObjectInfo? LastInitial { get; private set; }

    public ObjectInfo? AskObjectInfo(string title, ObjectInfo? initial)
    {
        ObjectInfoAsked++;
        LastInitial = initial;
        return ObjectInfoAnswer;
    }

    public bool Confirm(string message)
    {
        ConfirmAsked++;
        return ConfirmAnswer;
    }
}