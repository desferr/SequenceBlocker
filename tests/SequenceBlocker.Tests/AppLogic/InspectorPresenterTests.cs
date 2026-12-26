using System.Drawing;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.AppLogic;

public class InspectorPresenterTests
{
    private readonly DiagramEditor _editor = NewEditor(6, 8);
    private InspectorPresenter Create()
        => new(new FakeEditorView(), new FakeEditorDialogs(), () => _editor, new UserSettings());

    private static SlotInfo Slot(InspectorPresenter p, Point c, MessageSlot s) => p.Slots(c).Single(i => i.Slot == s);

    [Fact]
    public void SelfCall_DisablesOtherRightSlots()
    {
        _editor.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineSelf));
        var p = Create();

        Assert.False(Slot(p, new(1, 1), MessageSlot.BottomRight).Enabled);
        Assert.False(Slot(p, new(1, 1), MessageSlot.CenterRight).Enabled);
        Assert.True(Slot(p, new(1, 1), MessageSlot.TopLeft).Enabled);
    }

    [Fact]
    public void AddPair_ConnectsArrow_AndLocksReceiver()
    {
        _editor.Put(0, 1, ActivityType.Single);
        _editor.Put(3, 1, ActivityType.Single);
        var p = Create();
        p.SetSlot(new(0, 1), MessageSlot.TopRight, true);

        var target = Assert.Single(p.Pair(new(0, 1), Slot(p, new(0, 1), MessageSlot.TopRight)).Targets);
        p.AddPair(new(0, 1), MessageSlot.TopRight, target.Column);
        p.Update(new(0, 1), MessageSlot.TopRight, MessageType.ToRight, "run", ["a", ""], null);

        var receiver = p.Pair(new(3, 1), Slot(p, new(3, 1), MessageSlot.TopLeft));
        Assert.True(receiver.Paired);
        Assert.Equal("run", receiver.Source!.Name);
        Assert.Equal(["a"], receiver.Source.Arguments);
    }
}