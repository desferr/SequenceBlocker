using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Frames;

public abstract class Frame
{ 
    public abstract FrameKind FrameType { get; }
    public Cell FromCell { get; private set; }
    public Cell ToCell { get; private set; }
    public int ColumnCount => ToCell.PosX - FromCell.PosX + 1;
    public int RowCount => ToCell.PosY - FromCell.PosY + 1;

    protected Frame(Cell fromCell, Cell toCell)
    {
        ValidateBounds(fromCell, toCell);
        FromCell = fromCell;
        ToCell = toCell;
    }

    internal void SetBounds(Cell fromCell, Cell toCell)
    {
        ValidateBounds(fromCell, toCell);
        OnBoundsChanging(fromCell, toCell);
        FromCell = fromCell;
        ToCell = toCell;
    }
    protected virtual void OnBoundsChanging(Cell newFrom, Cell newTo) { }
    public bool Contains(int x, int y) => x >= FromCell.PosX && x <= ToCell.PosX && y >= FromCell.PosY && y <= ToCell.PosY;
    private static void ValidateBounds(Cell from, Cell to)
    {
        Guard.NotNull(from, nameof(from));
        Guard.NotNull(to, nameof(to));
        if (from.PosX > to.PosX || from.PosY > to.PosY) throw new ArgumentException("fromCell must be the left of and above toCell (or coincide with it)");
    }

    internal virtual string? CheckBounds(Cell newFrom, Cell newTo) => null;
}