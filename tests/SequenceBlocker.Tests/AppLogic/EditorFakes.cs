using System.Drawing;
using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Tests.AppLogic;

internal sealed class FakeEditorView : IEditorView
{
    public int FocusRequests { get; private set; }
    public Point? Selection { get; private set; }
    public Rectangle? Area { get; private set; }
    public Frame? Frame { get; private set; }
    public Point? LastVisible { get; private set; }
    public EditorTool Tool { get; private set; } = EditorTool.Select;
    public List<(string Text, MessageKind Kind)> Messages { get; } = [];

    public string LastText => Messages.Count == 0 ? "" : Messages[^1].Text;
    public MessageKind LastKind => Messages.Count == 0 ? MessageKind.Info : Messages[^1].Kind;

    public void SetSelection(Point? cell) => Selection = cell;
    public void EnsureCellVisible(Point cell) => LastVisible = cell;
    public void SetActiveTool(EditorTool tool) => Tool = tool;
    public void ShowMessage(string text, MessageKind kind) => Messages.Add((text, kind));
    public void FocusProperties() => FocusRequests++;
    public void SetSelectedArea(Rectangle? cells) => Area = cells;
    public void SetSelectedFrame(Frame? frame) => Frame = frame;
}

internal sealed class FakeEditorDialogs : IEditorDialogs
{
    public bool ConfirmAnswer { get; set; } = true;
    public int ConfirmAsked { get; private set; }

    public bool Confirm(string message)
    {
        ConfirmAsked++;
        return ConfirmAnswer;
    }
}