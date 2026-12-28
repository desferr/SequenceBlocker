using System.Drawing;
using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.App.Presenters;

public sealed class EditingPresenter
{
    private readonly IEditorView _view;
    private readonly IEditorDialogs _dialogs;
    private readonly Func<DiagramEditor?> _getEditor;
    private readonly UserSettings _settings;
    private Block? _clipboard;
    private Point? _anchor;

    public EditingPresenter(IEditorView view, IEditorDialogs dialogs, Func<DiagramEditor?> getEditor, UserSettings settings)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _getEditor = getEditor ?? throw new ArgumentNullException(nameof(getEditor));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public UserSettings Settings => _settings;
    public EditorTool ActiveTool { get; private set; } = EditorTool.Select;
    public Point? SelectedCell { get; private set; }
    public Rectangle? SelectedArea => SelectedCell is { } c && _anchor is { } a ? Rectangle.FromLTRB(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y), Math.Max(a.X, c.X) + 1, Math.Max(a.Y, c.Y) + 1) : null;
    public Frame? SelectedFrame { get; private set; }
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

        Apply(cell, cell, null);
    }
    public void SelectFrame(Frame frame) => Apply(null, null, frame);
    public void Extend(Point cell)
    {
        if (_getEditor()?.Canvas.InBounds(cell.X, cell.Y) != true) return;
        Apply(_anchor ?? cell, cell, null);
    }
    public void Reset()
    {
        Apply(null, null, null);
    }
    public void Escape()
    {
        SetTool(EditorTool.Select);
        Reset();
    }
    public void MoveSelection(int dx, int dy, bool extend = false)
    {
        if (_getEditor() is not { } editor) return;

        var next = SelectedCell is { } c ? new Point(Math.Clamp(c.X + dx, 0, editor.Canvas.SizeWidth - 1), Math.Clamp(c.Y + dy, 0, editor.Canvas.SizeHeight - 1)) : new Point(0, 0);

        if (extend) Extend(next);
        else Select(next);
        _view.EnsureCellVisible(next);
    }
    private void Apply(Point? anchor, Point? cell, Frame? frame)
    {
        _anchor = anchor;
        SelectedCell = cell;
        SelectedFrame = frame;
        _view.SetSelection(cell);
        _view.SetSelectedArea(SelectedArea);
        _view.SetSelectedFrame(frame);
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
    public void CellDragged(Point cell)
    {
        if (ActiveTool == EditorTool.Select) Extend(cell);
    }

    public bool FrameTabClicked(Frame frame)
    {
        if (ActiveTool is not (EditorTool.Select or EditorTool.Eraser)) return false;
        SelectFrame(frame);
        if (ActiveTool == EditorTool.Eraser) DeleteSelected();
        return true;
    }

    public void PlaceBlock(EditorTool tool)
    {
        if (!EditorTools.IsBlockTool(tool)) throw new ArgumentException($"Tool {tool} does not place blocks.", nameof(tool));
        if (Target() is not { } t) return;

        Place(t.Editor, t.Cell, tool);
    }
    public void DeleteSelected()
    {
        if (SelectedFrame is { } frame && _getEditor() is { } editor)
        {
            if (frame is not MainFrame && !ConfirmLoss($"the {frame.FrameType} frame")) return;
            Report(editor.RemoveFrame(frame));
            return;
        }
        if (Target() is not { } t) return;
        Erase(t.Editor, t.Cell);
    }
    public void EditSelected()
    {
        if (SelectedFrame is not null)
        {
            _view.FocusProperties();
            return;
        }
        if (Target() is not { } t) return;
        if (BlockAt(t.Editor, t.Cell) is null) Info("The cell is empty");
        else _view.FocusProperties();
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
    public void ApplyTool()
    {
        if (Target() is not { } t) return;
        if (ActiveTool == EditorTool.Select)
        {
            Info("Choose a block tool or the Eraser first.");
            return;
        }

        CellClicked(t.Cell);
    }

    public void SetDiagramInfo(string name, string description)
    {
        if (_getEditor() is { } editor) Report(editor.SetInfo(name, description));
    }

    public void Rebind(Diagram previous, Diagram current)
    {
        if (SelectedFrame is not { } old)
        {
            Revalidate();
            return;
        }

        var frames = current.Canvas.Frames;
        int index = previous.Canvas.Frames.ToList().IndexOf(old);

        var match = frames.FirstOrDefault(f => f.FrameType == old.FrameType && f.FromCell.PosX == old.FromCell.PosX && f.FromCell.PosY == old.FromCell.PosY && f.ToCell.PosX == old.ToCell.PosX && f.ToCell.PosY == old.ToCell.PosY) ?? (index >= 0 && index < frames.Count && frames[index].FrameType == old.FrameType ? frames[index] : null);

        if (match is null) Reset();
        else SelectFrame(match);
    }
    public void ResizeCanvas(int width, int height)
    {
        if (_getEditor() is not { } editor) return;
        if (width == editor.Canvas.SizeWidth && height == editor.Canvas.SizeHeight) return;

        Report(editor.Resize(width, height));
    }
    public void Revalidate()
    {
        if (_getEditor() is not { } editor) return;
        bool cellGone = SelectedCell is { } c && !editor.Canvas.InBounds(c.X, c.Y);
        bool frameGone = SelectedFrame is { } f && !editor.Canvas.Frames.Contains(f);
        bool anchorGone = _anchor is { } a && !editor.Canvas.InBounds(a.X, a.Y);
        if (cellGone || frameGone || anchorGone) Reset();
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

        var info = EditorTools.NeedsObjectInfo(tool) ? new ObjectInfo(_settings.Editor.ClassName, "") : null;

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

    public bool ConfirmLoss(string what) => !_settings.ConfirmDataLoss || _dialogs.Confirm($"This will delete {what}. Continue?");
    private bool ConfirmDiscard(Block? block)
    {
        var parts = new List<string>();
        if (block is Lifeline { ObjectInfo: { } o }) parts.Add($"the object \"{o.Name}:{o.Class}\"");
        int count = block.MessagesOrEmpty().Count;
        if (count > 0) parts.Add($"{count} message(s)");

        return parts.Count == 0 || ConfirmLoss(string.Join(" and ", parts));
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