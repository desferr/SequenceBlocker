using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Tests.Model;

public class CanvasTests
{
    [Fact]
    public void NewCanvas_HasAllCellsWithCorrectCoordinates()
    {
        var c = new Canvas(sizeWidth: 4, sizeHeight: 3);
        Assert.Equal(12, c.Cells.Count);
        var cell = c.GetCell(2, 1);
        Assert.Equal(2, cell.PosX);
        Assert.Equal(1, cell.PosY);
        Assert.True(cell.IsEmpty);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(4, 0)]
    [InlineData(0, 3)]
    public void GetCell_OutOfBounds_Throws(int x, int y)
    {
        var c = new Canvas(4, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => c.GetCell(x, y));
        Assert.Null(c.TryGetCell(x, y));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 0)]
    public void InvalidSize_Throws(int w, int h)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new Canvas(w, h));

    [Fact]
    public void AddFrame_WithForeignCells_Throws()
    {
        var mine = new Canvas(5, 5);
        var other = new Canvas(5, 5);
        var frame = new OptFrame(other.GetCell(0, 0), other.GetCell(1, 1), "x > 0");
        Assert.Throws<ArgumentException>(() => mine.AddFrame(frame));
    }

    [Fact]
    public void AddFrame_Valid_IsStored()
    {
        var c = new Canvas(5, 5);
        var f = new LoopFrame(c.GetCell(0, 0), c.GetCell(2, 2), "i < n");
        c.AddFrame(f);
        Assert.Contains(f, c.Frames);
    }

    [Fact]
    public void Diagram_CreateEmpty_Works()
    {
        var d = Diagram.CreateEmpty("D", 10, 8);
        Assert.Equal(10, d.Canvas.SizeWidth);
        Assert.Throws<ArgumentException>(() => Diagram.CreateEmpty(" ", 10, 8));
    }
}