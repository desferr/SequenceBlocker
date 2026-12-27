using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Services;
using Message = SequenceBlocker.Core.Model.Message;
using Point = System.Drawing.Point;

namespace SequenceBlocker.App.Presenters;

public sealed record SlotInfo(MessageSlot Slot, Message? Message, int Index, bool Enabled, string? Reason);
public sealed record PairTarget(int Column, string Title) { public override string ToString() => Title; };
public sealed record PairInfo(bool Paired, Message? Source, IReadOnlyList<PairTarget> Targets);

public sealed class InspectorPresenter(IEditorView view, IEditorDialogs dialogs, Func<DiagramEditor?> getEditor, UserSettings settings)
{
    private static readonly MessageSlot[] ActivitySlots = [MessageSlot.TopLeft, MessageSlot.TopRight, MessageSlot.CenterRight, MessageSlot.BottomLeft, MessageSlot.BottomRight];

    public DiagramEditor? Editor => getEditor();

    public Block? BlockAt(Point c) => Editor?.Canvas.TryGetCell(c.X, c.Y)?.Block;

    public static MessageType? PairType(MessageType t) => t switch
    {
        MessageType.ToRight => MessageType.FromLeft,
        MessageType.FromLeft => MessageType.ToRight,
        MessageType.ToLeft => MessageType.FromRight,
        MessageType.FromRight => MessageType.ToLeft,
        MessageType.AddDepthToLeft => MessageType.AddDepthFromRight,
        MessageType.AddDepthFromRight => MessageType.AddDepthToLeft,
        MessageType.RemoveDepthFromRight => MessageType.RemoveDepthToLeft,
        MessageType.RemoveDepthToLeft => MessageType.RemoveDepthFromRight,
        MessageType.InlineToRight => MessageType.InlineFromLeft,
        MessageType.InlineFromLeft => MessageType.InlineToRight,
        MessageType.InlineToLeft => MessageType.InlineFromRight,
        MessageType.InlineFromRight => MessageType.InlineToLeft,
        _ => null
    };

    public static bool IsSource(MessageType t) => t is MessageType.ToRight or MessageType.ToLeft or MessageType.AddDepthToLeft or MessageType.RemoveDepthFromRight or MessageType.InlineToRight or MessageType.InlineToLeft or MessageType.Create;

    public static bool HasName(MessageType t) => t != MessageType.Create && !t.IsInlineReceiver();
    public static bool HasArguments(MessageType t) => t == MessageType.Create || (t.IsCall() && !t.IsInlineReceiver());

    public static Message Make(MessageType type, string name, IEnumerable<string> args, string? variable, string fallbackName = "method")
    {
        if (type.IsInlineReceiver()) return new Message(type);
        if (type.IsInlineSource() && string.IsNullOrWhiteSpace(name)) name = fallbackName;
        return new Message(type, name, args.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()), type.IsInlineSource() ? variable : null);
    }

    private static MessageType DefaultType(Block block, MessageSlot slot) => slot switch
    {
        MessageSlot.TopLeft => block is Lifeline ? MessageType.InlineFromLeft : MessageType.FromLeft,
        MessageSlot.TopRight => block is Lifeline ? MessageType.InlineFromRight : MessageType.ToRight,
        MessageSlot.BottomLeft => MessageType.ToLeft,
        MessageSlot.BottomRight => MessageType.FromRight,
        _ => MessageType.Create
    };

    public IReadOnlyList<SlotInfo> Slots(Point cell)
    {
        var block = BlockAt(cell);
        MessageSlot[] slots = block switch
        {
            Activity => ActivitySlots,
            Lifeline { Type: LifelineType.Standard or LifelineType.End } => [MessageSlot.TopLeft, MessageSlot.TopRight],
            _ => []
        };

        var messages = block.MessagesOrEmpty().ToList();
        return slots.Select(slot =>
        {
            int index = messages.FindIndex(m => m.Type.GetSlot() == slot);
            if (index >= 0) return new SlotInfo(slot, messages[index], index, true, null);
            if (messages.Any(m => m.Type.GetSlots().Contains(slot))) return new SlotInfo(slot, null, -1, false, "used by the self-call");
            string? error = Check(cell, -1, new Message(DefaultType(block!, slot)));
            return new SlotInfo(slot, null, -1, error is null, error);
        }).ToList();
    }
    public IReadOnlyList<MessageType> AllowedTypes(Point cell, SlotInfo slot)
    {
        bool lifeline = BlockAt(cell) is Lifeline;
        return Enum.GetValues<MessageType>().Where(t => t.GetSlot() == slot.Slot && (!lifeline || t.IsInlineReceiver())).Where(t => Check(cell, slot.Index, Make(t, "method", [], null)) is null).ToList();
    }
    public void SetSlot(Point cell, MessageSlot slot, bool on)
    {
        if (Slots(cell).FirstOrDefault(s => s.Slot == slot) is not { } info) return;

        if (on && info.Message is null) Report(Write(cell, -1, new Message(DefaultType(BlockAt(cell)!, slot))));
        else if (!on && info.Message is not null)
        {
            if (settings.ConfirmDataLoss && !dialogs.Confirm("Delete this message?")) return;
            Report(Write(cell, info.Index, null));
        }
    }
    public void Update(Point cell, MessageSlot slot, MessageType type, string name, IReadOnlyList<string> args, string? variable)
    {
        if (Slots(cell).FirstOrDefault(s => s.Slot == slot) is not { Message: { } old } info) return;

        var updated = Make(type, name, args, variable, settings.Editor.MethodName);
        if (updated.Type == old.Type && updated.Name == old.Name && updated.ResultVariable == old.ResultVariable && updated.Arguments.SequenceEqual(old.Arguments)) return;

        Report(Write(cell, info.Index, updated));
    }

    public PairInfo Pair(Point cell, SlotInfo slot)
    {
        if (Editor is not { } editor || slot.Message is not { } message) return new(false, null, []);

        var end = new ArrowEnd(cell.X, cell.Y, slot.Slot);
        var arrows = MessageChecker.Resolve(editor.Canvas).Arrows;

        if (IsSource(message.Type))
        {
            if (arrows.Any(a => a.Source == end && a.Target is not null)) return new(true, null, []);
        }
        else if (arrows.FirstOrDefault(a => a.Target == end)?.Source is { } from)
        {
            if (from.OnRef is not null) return new(true, null, []);
            var source = BlockAt(new Point(from.X, from.Y)).MessagesOrEmpty().FirstOrDefault(m => m.Type.GetSlot() == from.Slot);
            return new(true, source, []);
        }

        return new(false, null, Targets(cell, message));
    }
    private List<PairTarget> Targets(Point cell, Message message)
    {
        var result = new List<PairTarget>();
        if (Editor is not { } editor || PairType(message.Type) is not { } pair) return result;

        int step = message.Type.GetSlot() is MessageSlot.TopRight or MessageSlot.BottomRight ? 1 : -1;
        var partner = Make(pair, message.Name, message.Arguments, null);

        for (int x = cell.X + step; x >= 0 && x < editor.Canvas.SizeWidth; x += step)
        {
            var other = new Point(x, cell.Y);
            bool fits = BlockAt(other) switch
            {
                Activity => true,
                Lifeline { Type: LifelineType.Standard or LifelineType.End } => pair.IsInlineReceiver(),
                _ => false
            };
            if (fits && Check(other, -1, partner) is null) result.Add(new PairTarget(x, ColumnTitle(x)));
        }
        return result;
    }
    public void AddPair(Point cell, MessageSlot slot, int column)
    {
        if (Slots(cell).FirstOrDefault(s => s.Slot == slot) is not { Message: { } message } info) return;
        if (PairType(message.Type) is not { } pair) return;

        var error = Write(new Point(column, cell.Y), -1, Make(pair, message.Name, message.Arguments, null));
        Report(error);
        if (error is null && !Pair(cell, info).Paired) view.ShowMessage("The new message was paired with another one in this row.", MessageKind.Info);
    }
    private string ColumnTitle(int x)
    {
        for (int y = 0; y < Editor!.Canvas.SizeHeight; y++) if (BlockAt(new Point(x, y)) is Lifeline { ObjectInfo: { } o }) return $"column {x} ({o.Name}:{o.Class})";
        return $"column {x}";
    }

    public void SetObjectInfo(Point cell, string className, string name)
    {
        if (BlockAt(cell) is not Lifeline { ObjectInfo: { } old } lifeline) return;
        if (string.IsNullOrWhiteSpace(className))
        {
            Report("The class cannot be empty.");
            return;
        }

        var info = new ObjectInfo(className, name);
        if (info == old) return;
        var result = Editor!.SetBlock(cell.X, cell.Y, new Lifeline(lifeline.Type, info));
        Report(result.IsSuccess ? null : result.Error);
    }

    private static List<Message> Changed(Block? block, int index, Message? message)
    {
        var list = block.MessagesOrEmpty().ToList();
        if (index < 0) list.Add(message!);
        else if (message is null) list.RemoveAt(index);
        else list[index] = message;
        return list;
    }
    private string? Check(Point c, int index, Message message)
    {
        if (Editor is not { } editor) return "No diagram.";
        switch (BlockAt(c))
        {
            case Activity:
                var r = index < 0 ? editor.CanAddMessage(c.X, c.Y, message) : editor.CanReplaceMessage(c.X, c.Y, index, message);
                return r.Error;
            case Lifeline l:
                return editor.CanSetBlock(c.X, c.Y, new Lifeline(l.Type, l.ObjectInfo, Changed(l, index, message))).Error;
            default:
                return "The cell cannot hold messages.";
        }
    }
    private string? Write(Point c, int index, Message? message)
    {
        if (Editor is not { } editor) return "No diagram.";
        switch (BlockAt(c))
        {
            case Activity when message is null:
                return editor.RemoveMessage(c.X, c.Y, index).Error;
            case Activity when index < 0:
                return editor.AddMessage(c.X, c.Y, message).Error;
            case Activity:
                return editor.ReplaceMessage(c.X, c.Y, index, message).Error;
            case Lifeline l:
                return editor.SetBlock(c.X, c.Y, new Lifeline(l.Type, l.ObjectInfo, Changed(l, index, message))).Error;
            default:
                return "The cell cannot hold messages.";
        }
    }
    private void Report(string? error) => view.ShowMessage(error ?? "", error is null ? MessageKind.Info : MessageKind.Error);
}