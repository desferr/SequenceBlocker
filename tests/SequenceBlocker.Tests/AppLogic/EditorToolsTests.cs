using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Tests.AppLogic;

public class EditorToolsTests
{
    [Fact]
    public void Digits_MapInOrder_AndEraserIsZero()
    {
        Assert.Equal(EditorTool.Select, EditorTools.FromDigit(1));
        Assert.Equal(EditorTool.LifelineStart, EditorTools.FromDigit(2));
        Assert.Equal(EditorTool.ActivitySingle, EditorTools.FromDigit(9));
        Assert.Equal(EditorTool.Eraser, EditorTools.FromDigit(0));
        Assert.Null(EditorTools.FromDigit(10));
        Assert.Null(EditorTools.FromDigit(-1));
    }

    [Fact]
    public void Digit_IsInverseOfFromDigit_AndAllAreDistinct()
    {
        foreach (var tool in EditorTools.All)
            Assert.Equal(tool, EditorTools.FromDigit(EditorTools.Digit(tool)));

        Assert.Equal(EditorTools.All.Count, EditorTools.All.Select(EditorTools.Digit).Distinct().Count());
    }

    [Fact]
    public void EveryTool_HasATitle()
    {
        foreach (var tool in EditorTools.All)
            Assert.False(string.IsNullOrWhiteSpace(EditorTools.Title(tool)));
    }

    [Fact]
    public void BlockTools_CreateMatchingBlocks()
    {
        var info = new ObjectInfo("A", "a");
        foreach (var tool in EditorTools.All.Where(EditorTools.IsBlockTool))
        {
            var block = EditorTools.CreateBlock(tool, EditorTools.NeedsObjectInfo(tool) ? info : null);
            Assert.True(EditorTools.IsSameKind(block, tool));
        }
    }

    [Fact]
    public void ToolsWithoutBlocks_AreSelectAndEraser()
    {
        Assert.False(EditorTools.IsBlockTool(EditorTool.Select));
        Assert.False(EditorTools.IsBlockTool(EditorTool.Eraser));
        Assert.Throws<ArgumentException>(() => EditorTools.CreateBlock(EditorTool.Eraser, null));
    }

    [Fact]
    public void ObjectLifelineWithoutInfo_Throws()
        => Assert.Throws<ArgumentNullException>(() => EditorTools.CreateBlock(EditorTool.LifelineStart, null));

    [Fact]
    public void IsSameKind_DistinguishesKindsAndTypes()
    {
        Assert.True(EditorTools.IsSameKind(new Activity(ActivityType.Start), EditorTool.ActivityStart));
        Assert.False(EditorTools.IsSameKind(new Activity(ActivityType.Start), EditorTool.ActivityEnd));
        Assert.False(EditorTools.IsSameKind(new Activity(ActivityType.Start), EditorTool.LifelineStandard));
        Assert.False(EditorTools.IsSameKind(null, EditorTool.ActivityStart));
        Assert.False(EditorTools.IsSameKind(Lifeline.Standard(), EditorTool.Select));
    }
}