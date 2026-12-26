using System.Drawing;
using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.App.Presenters;

public sealed class EditingPresenter
{
    private readonly IEditorView _view;
    private readonly IEditorDialogs _dialogs;
    private readonly Func<DiagramEditor?> _getEditor;
    private readonly UserSettings _settings;
    private Block? _clipboard;

    public EditingPresenter(IEditorView view, IEditorDialogs dialogs, Func<DiagramEditor?> getEditor, UserSettings settings)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _getEditor = getEditor ?? throw new ArgumentNullException(nameof(getEditor));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public EditorTool ActiveTool { get; private set; } = EditorTool.Select;
    public Point? SelectedCell { get; private set; }
    public bool HasClipboard => _clipboard is not null;

    public Block? SelectedBlock => SelectedCell is { } c ? _getEditor()?.Canvas.TryGetCell(c.X, c.Y)?.Block : null;

    public void SetTool(EditorTool tool)
    {
        if (!Enum.IsDefined(tool)) throw new ArgumentOutOfRangeException(nameof(tool), tool, "Unknown tool.");
        ActiveTool = tool;
        _view.SetActiveTool(tool);
    }

    public void Select(Point? cell)
    {
        var editor = _getEditor();
        if (editor is null) return;
        if (cell is { } c && !editor.Canvas.InBounds(c.X, c.Y)) return;

        SelectedCell = cell;
        _view.SetSelection(cell);
    }
    public void Reset()
    {
        SelectedCell = null;
        _view.SetSelection(null);
    }
    public void Escape()
    {
        SetTool(EditorTool.Select);
        Reset();
    }
    public void MoveSelection(int dx, int dy)
    {
        var editor = _getEditor();
        if (editor is null) return;

        var canvas = editor.Canvas;
        var next = SelectedCell is { } c ? new Point(Math.Clamp(c.X + dx, 0, canvas.SizeWidth - 1), Math.Clamp(c.Y + dy, 0, canvas.SizeHeight - 1)) : new Point(0, 0);

        Select(next);
        _view.EnsureCellVisible(next);
    }

    public void CellClicked(Point cell)
    {
        var editor = _getEditor();
        if (editor is null || !editor.Canvas.InBounds(cell.X, cell.Y)) return;

        Select(cell);
        switch (ActiveTool)
        {
            case EditorTool.Select:
                break;
            case EditorTool.Eraser:
                Erase(editor, cell);
                break;
            default:
                Place(editor, cell, ActiveTool);
                break;
        }
    }
    public void CellRightClicked(Point cell) => Select(cell);
    public void CellDoubleClicked(Point cell)
    {
        if (ActiveTool != EditorTool.Select) return;
        Select(cell);
        if (SelectedBlock is not null) EditSelected();
    }

    public void PlaceBlock(EditorTool tool)
    {
        if (!EditorTools.IsBlockTool(tool)) throw new ArgumentException($"Tool {tool} does not place blocks.", nameof(tool));
        if (Target() is not { } t) return;

        Place(t.Editor, t.Cell, tool);
    }
    public void DeleteSelected()
    {
        if (Target() is not { } t) return;
        Erase(t.Editor, t.Cell);
    }
    public void EditSelected()
    {
        if (Target() is not { } t) return;

        var block = BlockAt(t.Editor, t.Cell);
        if (block is null)
        {
            Info("The cell is empty.");
            return;
        }

        if (block is Lifeline { Type: LifelineType.Start or LifelineType.Newborn, ObjectInfo: { } info } lifeline)
        {
            var updated = _dialogs.AskObjectInfo($"Edit object ({EditorTools.Title(ToolFor(lifeline.Type))})", info);
            if (updated is null || updated == info) return;

            Report(t.Editor.SetBlock(t.Cell.X, t.Cell.Y, new Lifeline(lifeline.Type, updated)));
            return;
        }

        Info("This block has no editable parameters yet.");
    }
    public void Copy()
    {
        if (Target() is not { } t) return;
        CopyBlock(t.Editor, t.Cell);
    }
    public void Cut()
    {
        if (Target() is not { } t) return;
        if (!CopyBlock(t.Editor, t.Cell)) return;

        Report(t.Editor.RemoveBlock(t.Cell.X, t.Cell.Y));
    }
    public void Paste()
    {
        if (Target() is not { } t) return;
        if (_clipboard is null)
        {
            Info("The clipboard is empty.");
            return;
        }

        if (!ConfirmDiscard(BlockAt(t.Editor, t.Cell))) return;
        Report(t.Editor.SetBlock(t.Cell.X, t.Cell.Y, _clipboard.Clone()));
    }

    public void SetDiagramInfo(string name, string description)
    {
        if (_getEditor() is { } editor) Report(editor.SetInfo(name, description));
    }

    public void ResizeCanvas(int width, int height)
    {
        if (_getEditor() is not { } editor) return;
        if (width == editor.Canvas.SizeWidth && height == editor.Canvas.SizeHeight) return;

        Report(editor.Resize(width, height));
    }
    public void Revalidate()
    {
        if (SelectedCell is { } c && _getEditor()?.Canvas.InBounds(c.X, c.Y) != true) Reset();
    }

    private void Place(DiagramEditor editor, Point cell, EditorTool tool)
    {
        var existing = BlockAt(editor, cell);
        if (EditorTools.IsSameKind(existing, tool))
        {
            Info("The cell already contains this block. Use Edit to change its parameters.");
            return;
        }

        if (!ConfirmDiscard(existing)) return;

        ObjectInfo? info = null;
        if (EditorTools.NeedsObjectInfo(tool))
        {
            info = _dialogs.AskObjectInfo($"{EditorTools.Title(tool)} - object", null);
            if (info is null) return;
        }

        Report(editor.SetBlock(cell.X, cell.Y, EditorTools.CreateBlock(tool, info)));
    }
    private void Erase(DiagramEditor editor, Point cell)
    {
        var existing = BlockAt(editor, cell);
        if (existing is not null && !ConfirmDiscard(existing)) return;

        Report(editor.RemoveBlock(cell.X, cell.Y));
    }
    private bool CopyBlock(DiagramEditor editor, Point cell)
    {
        var block = BlockAt(editor, cell);
        if (block is null)
        {
            Info("Nothing to copy: the cell is empty.");
            return false;
        }

        _clipboard = block.Clone();
        Info("Block copied.");
        return true;
    }
    private bool ConfirmDiscard(Block? existing)
    {
        int count = existing.MessagesOrEmpty().Count;
        if (!_settings.ConfirmDiscardMessages || count == 0) return true;

        return _dialogs.Confirm($"The block in this cell has {count} message(s) that will be lost. Continue?");
    }
    private (DiagramEditor Editor, Point Cell)? Target()
    {
        var editor = _getEditor();
        if (editor is null) return null;
        if (SelectedCell is not { } cell)
        {
            Info("Select a cell first.");
            return null;
        }
        return (editor, cell);
    }
    private static Block? BlockAt(DiagramEditor editor, Point cell) => editor.Canvas.TryGetCell(cell.X, cell.Y)?.Block;
    private static EditorTool ToolFor(LifelineType type) => type switch
    {
        LifelineType.Start => EditorTool.LifelineStart,
        LifelineType.Newborn => EditorTool.LifelineNewborn,
        LifelineType.Standard => EditorTool.LifelineStandard,
        _ => EditorTool.LifelineEnd
    };
    private void Report(OperationResult result)
    {
        if (result.IsSuccess) _view.ShowMessage("", MessageKind.Info);
        else _view.ShowMessage(result.Error!, MessageKind.Error);
    }
    private void Report<T>(OperationResult<T> result)
    {
        if (result.IsSuccess) _view.ShowMessage("", MessageKind.Info);
        else _view.ShowMessage(result.Error!, MessageKind.Error);
    }
    private void Info(string text) => _view.ShowMessage(text, MessageKind.Info);
}