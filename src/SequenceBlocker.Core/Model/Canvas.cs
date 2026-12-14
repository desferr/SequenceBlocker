using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Core.Model;

public sealed class Canvas
{
    public const int MinSize = 1;
    public const int MaxSize = int.MaxValue;

    private Cell[] _cells;
    private readonly List<Frame> _frames = new();

    public int SizeWidth { get; private set; }
    public int SizeHeight { get; private set; }

    public IReadOnlyList<Cell> Cells => _cells;
    public IReadOnlyList<Frame> Frames => _frames;

    public Canvas(int sizeWidth, int sizeHeight)
    {
        SizeWidth = Guard.InRange(sizeWidth, MinSize, MaxSize, nameof(sizeWidth));
        SizeHeight = Guard.InRange(sizeHeight, MinSize, MaxSize, nameof(sizeHeight));

        _cells = new Cell[SizeWidth * SizeHeight];
        for (int y = 0; y < SizeHeight; y++) for (int x = 0; x < SizeWidth; x++) _cells[y * SizeWidth + x] = new Cell(x, y);
    }

    public bool InBounds(int x, int y) => x >= 0 && x < SizeWidth && y >= 0 && y < SizeHeight;
    public Cell GetCell(int x, int y)
    {
        if (!InBounds(x, y)) throw new ArgumentOutOfRangeException(null, $"Cell ({x}, {y}) outside the canvas {SizeWidth}x{SizeHeight}.");
        return _cells[y * SizeWidth + x];
    }
    public Cell? TryGetCell(int x, int y) => InBounds(x, y) ? _cells[y * SizeWidth + x] : null;
    public bool Owns(Cell cell) => cell is not null && ReferenceEquals(TryGetCell(cell.PosX, cell.PosY), cell);
    public void AddFrame(Frame frame)
    {
        Guard.NotNull(frame, nameof(frame));
        if (!Owns(frame.FromCell) || !Owns(frame.ToCell)) throw new ArgumentException("The boundaries of the frame must be cells of this canvas.", nameof(frame));
        if (_frames.Contains(frame)) throw new InvalidOperationException("This frame has already been added.");
        _frames.Add(frame);
    }
    public bool RemoveFrame(Frame frame) => _frames.Remove(frame);
}