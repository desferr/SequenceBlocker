using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Core.Services;

public sealed class DiagramEditor
{
    public Diagram Diagram { get; }
    public Canvas Canvas => Diagram.Canvas;
    public event EventHandler? Changed;

    public DiagramEditor(Diagram diagram)
    {
        Diagram = Guard.NotNull(diagram, nameof(diagram));
    }

    public OperationResult CanSetBlock(int x, int y, Block block) => ToResult(CheckSetBlock(x, y, block));
    public OperationResult<Block?> SetBlock(int x, int y, Block block)
    {
        var error = CheckSetBlock(x, y, block);
        if (error is not null) return OperationResult<Block?>.Fail(error);

        var cell = Canvas.GetCell(x, y);
        var previous = cell.Block;
        cell.Block = block;

        DepthRecalculator.RecalculateColumn(Canvas, x);
        OnChanged();
        return OperationResult<Block?>.Ok(previous);
    }
    public OperationResult<Block?> RemoveBlock(int x, int y)
    {
        if (!Canvas.InBounds(x, y)) return OperationResult<Block?>.Fail(OutOfBounds(x, y));

        var cell = Canvas.GetCell(x, y);
        if (cell.Block is null) return OperationResult<Block?>.Fail($"The cell ({x}, {y}) is already empty.");

        var removed = cell.Block;
        cell.Block = null;

        DepthRecalculator.RecalculateColumn(Canvas, x);
        OnChanged();
        return OperationResult<Block?>.Ok(removed);
    }
    private string? CheckSetBlock(int x, int y, Block block)
    {
        Guard.NotNull(block, nameof(block));
        if (!Canvas.InBounds(x, y)) return OutOfBounds(x, y);

        foreach (var cell in Canvas.Cells) if (ReferenceEquals(cell.Block, block) && (cell.PosX != x || cell.PosY != y)) return "This block is already placed in another cell.";

        return CheckMessageSlots(x, y, block.MessagesOrEmpty());
    }

    public OperationResult CanAddMessage(int x, int y, Message message, int? index = null) => ToResult(CheckAddMessage(x, y, message, index, out _));
    public OperationResult AddMessage(int x, int y, Message message, int? index = null)
    {
        var error = CheckAddMessage(x, y, message, index, out var activity);
        if (error is not null) return OperationResult.Fail(error);

        if (index is int i) activity!.InsertMessage(i, message);
        else activity!.AddMessage(message);

        DepthRecalculator.RecalculateColumn(Canvas, x);
        OnChanged();
        return OperationResult.Ok();
    }
    public OperationResult CanReplaceMessage(int x, int y, int index, Message message) => ToResult(CheckReplaceMessage(x, y, index, message, out _));
    public OperationResult<Message> ReplaceMessage(int x, int y, int index, Message message)
    {
        var error = CheckReplaceMessage(x, y, index, message, out var activity);
        if (error is not null) return OperationResult<Message>.Fail(error);

        var old = activity!.Messages[index];
        activity.ReplaceMessage(index, message);

        DepthRecalculator.RecalculateColumn(Canvas, x);
        OnChanged();
        return OperationResult<Message>.Ok(old);
    }
    public OperationResult<Message> RemoveMessage(int x, int y, int index)
    {
        var error = TryGetActivity(x, y, out var activity);
        if (error is null && (index < 0 || index >= activity!.Messages.Count)) error = $"Activity ({x}, {y}) does not contain a message with the number {index}.";
        if (error is not null) return OperationResult<Message>.Fail(error);

        var removed = activity!.Messages[index];
        activity.RemoveMessageAt(index);

        DepthRecalculator.RecalculateColumn(Canvas, x);
        OnChanged();
        return OperationResult<Message>.Ok(removed);
    }
    private string? CheckAddMessage(int x, int y, Message message, int? index, out Activity? activity)
    {
        Guard.NotNull(message, nameof(message));
        var error = TryGetActivity(x, y, out activity);
        if (error is not null) return error;

        if (index is int i && (i < 0 || i > activity!.Messages.Count)) return $"Invalid position {i} for a new message.";

        var all = activity!.Messages.Append(message).ToList();
        return CheckMessageSlots(x, y, all);
    }
    private string? CheckReplaceMessage(int x, int y, int index, Message message, out Activity? activity)
    {
        Guard.NotNull(message, nameof(message));
        var error = TryGetActivity(x, y, out activity);
        if (error is not null) return error;

        if (index < 0 || index >= activity!.Messages.Count) return $"Activity ({x}, {y}) does not contain a message with the number {index}.";

        var all = activity.Messages.ToList();
        all[index] = message;
        return CheckMessageSlots(x, y, all);
    }
    private string? CheckMessageSlots(int x, int y, IReadOnlyList<Message> messages)
    {
        var used = new HashSet<MessageSlot>();
        foreach (var m in messages)
        {
            foreach (var slot in m.Type.GetSlots())
            {
                if (!used.Add(slot)) return $"In cell ({x}, {y}), the anchor point \"{SlotName(slot)}\" is already occupied by another message.";
            }
        }

        if (Canvas.TryGetCell(x, y - 1)?.Block is Activity above)
        {
            foreach (var m in above.Messages) if (m.Type.GetSlotInCellBelow() is { } incoming && used.Contains(incoming)) return $"The \"{SlotName(incoming)}\" port of cell ({x}, {y}) is occupied: a message of type {m.Type} is arriving at it from cell ({x}, {y - 1}).";
        }

        foreach (var m in messages)
        {
            if (m.Type.GetSlotInCellBelow() is not { } target) continue;
            if (y + 1 >= Canvas.SizeHeight) return $"The message {m.Type} is sent to the cell below, and the cell ({x}, {y}) is the last one in the column.";
            if (Canvas.GetCell(x, y + 1).Block.MessagesOrEmpty().Any(bm => bm.Type.GetSlots().Contains(target))) return $"The message {m.Type} is supposed to arrive at point \"{SlotName(target)}\" of cell ({x}, {y + 1}), but it is occupied.";
        }
        return null;
    }
    private string? TryGetActivity(int x, int y, out Activity? activity)
    {
        activity = null;
        if (!Canvas.InBounds(x, y)) return OutOfBounds(x, y);
        if (Canvas.GetCell(x, y).Block is not Activity found) return $"There is no activity in cell ({x}, {y}): messages are only added to an activity.";
        activity = found;
        return null;
    }

    public OperationResult CanAddFrame(Frame frame) => ToResult(CheckAddFrame(frame));
    public OperationResult AddFrame(Frame frame)
    {
        var error = CheckAddFrame(frame);
        if (error is not null) return OperationResult.Fail(error);

        Canvas.AddFrame(frame);
        OnChanged();
        return OperationResult.Ok();
    }
    public OperationResult CanSetFrameBounds(Frame frame, Cell fromCell, Cell toCell) => ToResult(CheckSetFrameBounds(frame, fromCell, toCell));
    public OperationResult SetFrameBounds(Frame frame, Cell fromCell, Cell toCell)
    {
        var error = CheckSetFrameBounds(frame, fromCell, toCell);
        if (error is not null) return OperationResult.Fail(error);

        frame.SetBounds(fromCell, toCell);
        OnChanged();
        return OperationResult.Ok();
    }
    public OperationResult RemoveFrame(Frame frame)
    {
        Guard.NotNull(frame, nameof(frame));
        if (frame is MainFrame) return OperationResult.Fail("MainFrame cannot be deleted: it is always present on the diagram.");
        if (!Canvas.RemoveFrame(frame)) return OperationResult.Fail("This frame is not on the diagram");

        OnChanged();
        return OperationResult.Ok();
    }
    public OperationResult ReplaceFrame(Frame old, Frame replacement)
    {
        Guard.NotNull(old, nameof(old));
        Guard.NotNull(replacement, nameof(replacement));
        if (old is MainFrame || replacement is MainFrame) return OperationResult.Fail("MainFrame cannot be replaced.");
        if (!Canvas.Frames.Contains(old)) return OperationResult.Fail("This frame is not on the diagram.");
        if (!Canvas.Owns(replacement.FromCell) || !Canvas.Owns(replacement.ToCell)) return OperationResult.Fail("The frame must use cells of this canvas.");

        var error = FrameRules.CheckPlacement(Canvas, old, replacement.FromCell, replacement.ToCell);
        if (error is not null) return OperationResult.Fail(error);

        Canvas.ReplaceFrame(old, replacement);
        OnChanged();
        return OperationResult.Ok();
    }
    public OperationResult SetMainFrame(string name, string calledBy, IReadOnlyList<Argument> arguments, string resultType)
    {
        if (Canvas.MainFrame is not { } main) return OperationResult.Fail("There is no main frame.");
        if (string.IsNullOrWhiteSpace(name)) return OperationResult.Fail("The method name cannot be empty.");

        if (main.Name == name.Trim() && main.CalledBy == calledBy.Trim() && main.ResultType == resultType.Trim() && main.Arguments.SequenceEqual(arguments)) return OperationResult.Ok();

        main.Name = name.Trim();
        main.CalledBy = calledBy.Trim();
        main.ResultType = resultType.Trim();
        main.SetArguments(arguments);
        OnChanged();
        return OperationResult.Ok();
    }
    private string? CheckAddFrame(Frame frame)
    {
        Guard.NotNull(frame, nameof(frame));
        if (frame is MainFrame) return "A single MainFrame is created along with the diagram; it is not possible to add another one.";
        if (!Canvas.Owns(frame.FromCell) || !Canvas.Owns(frame.ToCell)) return "The boundaries of the frame must consist of cells from this canvas.";
        if (Canvas.Frames.Contains(frame)) return "This frame has already been added.";

        return FrameRules.CheckPlacement(Canvas, frame, frame.FromCell, frame.ToCell);
    }
    private string? CheckSetFrameBounds(Frame frame, Cell fromCell, Cell toCell)
    {
        Guard.NotNull(frame, nameof(frame));
        Guard.NotNull(fromCell, nameof(fromCell));
        Guard.NotNull(toCell, nameof(toCell));

        if (frame is MainFrame) return "The size of the MainFrame is always equal to the size of the canvas; it cannot be changed.";
        if (!Canvas.Frames.Contains(frame)) return "This frame is not on the diagram.";
        if (!Canvas.Owns(fromCell) || !Canvas.Owns(toCell)) return "The boundaries of the frame must consist of cells from this canvas.";
        if (fromCell.PosX > toCell.PosX || fromCell.PosY > toCell.PosY) return "The top-left corner of the frame must be to the left and above the bottom-right corner.";

        return frame.CheckBounds(fromCell, toCell) ?? FrameRules.CheckPlacement(Canvas, frame, fromCell, toCell);
    }

    public OperationResult CanResize(int newWidth, int newHeight) => ToResult(CheckResize(newWidth, newHeight));
    public OperationResult Resize(int newWidth, int newHeight)
    {
        var error = CheckResize(newWidth, newHeight);
        if (error is not null) return OperationResult.Fail(error);

        Canvas.Resize(newWidth, newHeight);
        Canvas.MainFrame?.SetBounds(Canvas.GetCell(0, 0), Canvas.GetCell(newWidth - 1, newHeight - 1));

        OnChanged();
        return OperationResult.Ok();
    }
    private string? CheckResize(int newWidth, int newHeight)
    {
        if (newWidth < Canvas.MinSize || newWidth > Canvas.MaxSize || newHeight < Canvas.MinSize || newHeight > Canvas.MaxSize) return $"The size of the canvas along each side ranges from {Canvas.MinSize} to {Canvas.MaxSize}.";
        if (newWidth == Canvas.SizeWidth && newHeight == Canvas.SizeHeight) return "The size of the canvas has not changed.";
        foreach (var cell in Canvas.Cells) if ((cell.PosX >= newWidth || cell.PosY >= newHeight) && cell.Block is not null) return $"There is a block (cell ({cell.PosX}, {cell.PosY})) in the area being cleared. Remove it first.";
        foreach (var frame in Canvas.Frames)
        {
            if (frame is MainFrame) continue;
            if (frame.ToCell.PosX > newWidth - 1 || frame.ToCell.PosY > newHeight - 2) return $"Frame {frame.FrameType} ({frame.FromCell.PosX}, {frame.FromCell.PosY})-({frame.ToCell.PosX}, {frame.ToCell.PosY}) does not fit into the new canvas (an empty row must remain at the bottom).";
        }
        if (newHeight < Canvas.SizeHeight)
        {
            int lastY = newHeight - 1;
            for (int x = 0; x < Math.Min(newWidth, Canvas.SizeWidth); x++) if (Canvas.GetCell(x, lastY).Block is Activity a && a.Messages.Any(m => m.Type.GetSlotInCellBelow() is not null)) return $"The cell ({x}, {lastY}) would be the last one in the column, and its message is directed to the cell below.";
        }
        return null;
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
    private static OperationResult ToResult(string? error) => error is null ? OperationResult.Ok() : OperationResult.Fail(error);
    private string OutOfBounds(int x, int y) => $"Cell ({x}, {y}) is outside the {Canvas.SizeWidth}x{Canvas.SizeHeight} canvas.";
    private static string SlotName(MessageSlot slot) => slot switch
    {
        MessageSlot.TopLeft => "top left",
        MessageSlot.BottomLeft => "bottom left",
        MessageSlot.TopRight => "top right",
        MessageSlot.BottomRight => "bottom right",
        MessageSlot.CenterRight => "center right",
        MessageSlot.CenterLeft => "center left",
        _ => slot.ToString()
    };

    internal void LoadBlockUnchecked(int x, int y, Block block) => Canvas.GetCell(x, y).Block = block;
    internal void LoadFrameUnchecked(Frame frame) => Canvas.AddFrame(frame);
    internal void FinishLoad() => DepthRecalculator.RecalculateAll(Canvas);

    internal string? CheckWholeDiagram()
    {
        foreach (var cell in Canvas.Cells)
        {
            var messages = cell.Block.MessagesOrEmpty();
            if (messages.Count == 0) continue;

            var error = CheckMessageSlots(cell.PosX, cell.PosY, messages);
            if (error is not null) return error;
        }

        foreach (var frame in Canvas.Frames)
        {
            if (frame is MainFrame) continue;
            var error = FrameRules.CheckPlacement(Canvas, frame, frame.FromCell, frame.ToCell);
            if (error is not null) return error;
        }

        return null;
    }

    public OperationResult SetInfo(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) return OperationResult.Fail("The diagram name cannot be empty.");

        name = name.Trim();
        description = (description ?? string.Empty).ReplaceLineEndings("\n");
        if (name == Diagram.Name && description == Diagram.Description.ReplaceLineEndings("\n")) return OperationResult.Ok();

        if (Canvas.MainFrame is { } main && main.Name == Diagram.Name) main.Name = name;

        Diagram.Name = name;
        Diagram.Description = description;
        OnChanged();
        return OperationResult.Ok();
    }
}