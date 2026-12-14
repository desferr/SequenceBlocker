using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Tests.Model;

public class FrameTests
{
    private readonly Canvas _canvas = new(10, 10);

    [Fact]
    public void Frame_FromAfterTo_Throws()
        => Assert.Throws<ArgumentException>(() =>
            new OptFrame(_canvas.GetCell(3, 3), _canvas.GetCell(1, 1), "c"));

    [Fact]
    public void Frame_SingleCell_IsAllowed()
    {
        var f = new OptFrame(_canvas.GetCell(2, 2), _canvas.GetCell(2, 2), "c");
        Assert.Equal(1, f.ColumnCount);
        Assert.Equal(1, f.RowCount);
    }

    [Fact]
    public void OptFrame_BlankCondition_Throws()
        => Assert.Throws<ArgumentException>(() =>
            new OptFrame(_canvas.GetCell(0, 0), _canvas.GetCell(1, 1), " "));

    [Fact]
    public void MainFrame_Arguments_AreStored()
    {
        var f = new MainFrame(_canvas.GetCell(0, 0), _canvas.GetCell(9, 9), "calc",
            calledBy: "Client", arguments: [new Argument("a", "int")], resultType: "int");
        Assert.Single(f.Arguments);
        Assert.Equal("int", f.ResultType);
    }

    private AltFrame MakeAlt(int[] delimiters, string[] conditions)
        => new(_canvas.GetCell(0, 0), _canvas.GetCell(4, 2), delimiters, conditions);

    [Fact]
    public void AltFrame_ExampleFromAlmanac_IsValid()
    {
        var f = MakeAlt([1, 2], ["a > 0", "a < 0", ""]);
        Assert.Equal(3, f.CondAmount);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    [InlineData(1, 1)]
    public void AltFrame_InvalidDelimiters_Throw(int d1, int d2)
        => Assert.Throws<ArgumentException>(() => MakeAlt([d1, d2], ["a", "b", "c"]));

    [Fact]
    public void AltFrame_WrongDelimiterCount_Throws()
        => Assert.Throws<ArgumentException>(() => MakeAlt([1], ["a", "b", "c"]));

    [Fact]
    public void AltFrame_SingleCondition_Throws()
        => Assert.Throws<ArgumentException>(() => MakeAlt([], ["a"]));

    [Fact]
    public void AltFrame_ShrinkingBelowSegments_Throws()
    {
        var f = MakeAlt([1, 2], ["a", "b", "c"]);
        Assert.Throws<ArgumentException>(() =>
            f.SetBounds(_canvas.GetCell(0, 0), _canvas.GetCell(4, 1)));
        Assert.Equal(2, f.ToCell.PosY);
    }
}