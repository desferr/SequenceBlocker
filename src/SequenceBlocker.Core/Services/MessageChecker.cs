using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Core.Services;

public static class MessageChecker
{ 
    private sealed record Pairing(MessageType? Receiver, ArrowDirection Direction);
    private static readonly Dictionary<MessageType, Pairing> Pairings = new()
    {
        [MessageType.ToRight] = new(MessageType.FromLeft, ArrowDirection.Right),
        [MessageType.RemoveDepthFromRight] = new(MessageType.RemoveDepthToLeft, ArrowDirection.Right),
        [MessageType.Create] = new(null, ArrowDirection.Right),
        [MessageType.ToLeft] = new(MessageType.FromRight, ArrowDirection.Left),
        [MessageType.AddDepthToLeft] = new(MessageType.AddDepthFromRight, ArrowDirection.Left),
        [MessageType.InlineToRight] = new(MessageType.InlineFromLeft, ArrowDirection.Right),
        [MessageType.InlineToLeft] = new(MessageType.InlineFromRight, ArrowDirection.Left)
    };

    private static readonly Dictionary<MessageType, ArrowDirection> ReceiverDirections = Pairings.Where(p => p.Value.Receiver is not null).ToDictionary(p => p.Value.Receiver!.Value, p => p.Value.Direction);
    public static MessageResolution Resolve(Canvas canvas)
    {
        Guard.NotNull(canvas, nameof(canvas));
        var arrows = new List<ResolvedArrow>();
        var issues = new List<MessageIssue>();
        var refs = canvas.Frames.OfType<RefFrame>().ToList();

        for (int y = 0; y < canvas.SizeHeight; y++) ResolveRow(canvas, y, refs, arrows, issues);

        return new MessageResolution(arrows, issues);
    }
    private static void ResolveRow(Canvas canvas, int y, IReadOnlyList<RefFrame> refs, List<ResolvedArrow> arrows, List<MessageIssue> issues)
    {
        var claimed = new HashSet<(int X, int Index)>();
        var claimedNewborns = new HashSet<int>();
        var calledRefs = new HashSet<RefFrame>();

        for (int x = 0; x < canvas.SizeWidth; x++)
        {
            if (canvas.GetCell(x, y).Block is not Activity activity) continue;

            foreach (var m in activity.Messages)
            {
                if (m.Type is MessageType.AddDepth or MessageType.RemoveDepth) arrows.Add(ResolveSelfCall(canvas, x, y, m, issues));
                else if (m.Type == MessageType.InlineSelf) arrows.Add(ResolveInlineSelf(x, y, m));
                else if (Pairings.TryGetValue(m.Type, out var pairing)) arrows.Add(ResolveHorizontal(canvas, x, y, m, pairing, refs, calledRefs, claimed, claimedNewborns, issues));
            }
        }

        foreach (var rf in refs.Where(f => f.ToCell.PosY == y).OrderBy(f => f.FromCell.PosX))
        {
            for (int tx = rf.FromCell.PosX - 1; tx >= 0; tx--)
            {
                var candidateMessages = canvas.GetCell(tx, y).Block.MessagesOrEmpty();
                int index = FindFreeReceiver(candidateMessages, MessageType.FromRight, tx, claimed);
                if (index < 0) continue;

                claimed.Add((tx, index));
                arrows.Add(new ResolvedArrow(MessageType.FromRight, ArrowDirection.Left, new ArrowEnd(rf.FromCell.PosX, y, MessageSlot.BottomLeft, rf), new ArrowEnd(tx, y, MessageType.FromRight.GetSlot()), MessageType.FromRight.IsDashed(), BuildText(candidateMessages[index])));
                break;
            }
        }

        for (int x = 0; x < canvas.SizeWidth; x++)
        {
            var block = canvas.GetCell(x, y).Block;
            var messages = block.MessagesOrEmpty();

            for (int i = 0; i < messages.Count; i++)
            {
                var m = messages[i];
                if (!ReceiverDirections.TryGetValue(m.Type, out var direction) || claimed.Contains((x, i))) continue;
                arrows.Add(new ResolvedArrow(m.Type, direction, null, new ArrowEnd(x, y, m.Type.GetSlot()), m.Type.IsDashed(), BuildText(m)));
                issues.Add(new MessageIssue(x, y, $"Message {m.Type} in cell ({x}, {y}) was not received from any source message in this row."));
            }

            if (block is Lifeline { Type: LifelineType.Newborn } && !claimedNewborns.Contains(x))
            {
                issues.Add(new MessageIssue(x, y, $"Newborn lifeline in cell ({x}, {y}): there is no \"Create\" message to the left in this lifeline."));
            }
        }
    }
    private static ResolvedArrow ResolveHorizontal(Canvas canvas, int x, int y, Message m, Pairing pairing, IReadOnlyList<RefFrame> refs, HashSet<RefFrame> calledRefs, HashSet<(int X, int Index)> claimed, HashSet<int> claimedNewborns, List<MessageIssue> issues)
    {
        int step = pairing.Direction == ArrowDirection.Right ? 1 : -1;
        ArrowEnd? target = null;

        for (int tx = x + step; tx >= 0 && tx < canvas.SizeWidth; tx += step)
        {
            if (m.Type == MessageType.ToRight)
            {
                var rf = refs.FirstOrDefault(f => f.FromCell.PosX == tx && f.FromCell.PosY == y && !calledRefs.Contains(f));

                if (rf is not null)
                {
                    calledRefs.Add(rf);
                    target = new ArrowEnd(tx, y, MessageSlot.TopLeft, rf);
                    break;
                }
            }

            var block = canvas.GetCell(tx, y).Block;

            if (pairing.Receiver is { } receiver)
            {
                int index = FindFreeReceiver(block.MessagesOrEmpty(), receiver, tx, claimed);
                if (index < 0) continue;
                claimed.Add((tx, index));
                target = new ArrowEnd(tx, y, receiver.GetSlot());
                break;
            }

            if (block is Lifeline { Type: LifelineType.Newborn } && claimedNewborns.Add(tx))
            {
                target = new ArrowEnd(tx, y, MessageSlot.CenterLeft);
                break;
            }
        }

        if (target is null)
        {
            string what = pairing.Receiver is { } r ? r.ToString() : "Newborn lifeline";
            string side = pairing.Direction == ArrowDirection.Right ? "right" : "left";
            issues.Add(new MessageIssue(x, y, $"Message {m.Type} at cell ({x}, {y}) found no recipient ({what}) to the {side} in this row."));
        }

        return new ResolvedArrow(m.Type, pairing.Direction, new ArrowEnd(x, y, m.Type.GetSlot()), target, m.Type.IsDashed(), BuildText(m));
    }
    private static ResolvedArrow ResolveSelfCall(Canvas canvas, int x, int y, Message m, List<MessageIssue> issues)
    {
        ArrowEnd? target = null;
        if (y + 1 < canvas.SizeHeight) target = new ArrowEnd(x, y + 1, m.Type.GetSlotInCellBelow()!.Value);
        else issues.Add(new MessageIssue(x, y, $"The message {m.Type} in cell ({x}, {y}) is directed downward, and the cell is the last one in the column."));
        return new ResolvedArrow(m.Type, ArrowDirection.Down, new ArrowEnd(x, y, m.Type.GetSlot()), target, m.Type.IsDashed(), BuildText(m));
    }
    private static int FindFreeReceiver(IReadOnlyList<Message> messages, MessageType receiver, int x, HashSet<(int X, int Index)> claimed)
    {
        for (int j = 0; j < messages.Count; j++) if (messages[j].Type == receiver && !claimed.Contains((x, j))) return j;
        return -1;
    }

    internal static string BuildText(Message m)
    {
        string args = string.Join(", ", m.Arguments);

        if (m.Type == MessageType.Create) return args.Length > 0 ? $"{Message.CreateName}({args})" : Message.CreateName;

        if (m.Name.Length == 0) return string.Empty;

        if (m.Type.IsInlineSource()) return m.ResultVariable is { } variable ? $"{variable} = {m.Name}({args})" : $"{m.Name}({args})";

        return m.Type.IsCall() ? $"{m.Name}({args})" : m.Name;
    }

    private static ResolvedArrow ResolveInlineSelf(int x, int y, Message m) => new(m.Type, ArrowDirection.SelfLoop, new ArrowEnd(x, y, MessageSlot.TopRight), new ArrowEnd(x, y, MessageSlot.BottomRight), m.Type.IsDashed(), BuildText(m));
}