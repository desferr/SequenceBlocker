using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Core.Model;

public sealed class Cell
{ 
    public int PosX { get; }
    public int PosY { get; }

    public Block? Block { get; internal set; }
    public bool IsEmpty => Block is null;

    internal Cell(int posX, int posY)
    {
        PosX = posX;
        PosY = posY;
    }
}