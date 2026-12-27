using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Core.Model;

public sealed class Canvas
{
    public const int MinSize = 1;
    public const int MaxSize = 500;

    private Cell[] _cells;
    private readonly List<Frame> _frames = new();

    public int SizeWidth { get; private set; }
    public int SizeHeight { get; private set; }

    public IReadOnlyList<Cell> Cells => _cells;
    public IReadOnlyList<Frame> Frames => _frames;

    public MainFrame? MainFrame => _frames.OfType<MainFrame>().FirstOrDefault();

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
    internal void AddFrame(Frame frame)
    {
        Guard.NotNull(frame, nameof(frame));
        if (!Owns(frame.FromCell) || !Owns(frame.ToCell)) throw new ArgumentException("The boundaries of the frame must be cells of this canvas.", nameof(frame));
        if (_frames.Contains(frame)) throw new InvalidOperationException("This frame has already been added.");
        _frames.Add(frame);
    }
    internal bool RemoveFrame(Frame frame) => _frames.Remove(frame);

    internal void Resize(int newWidth, int newHeight)
    {
        Guard.InRange(newWidth, MinSize, MaxSize, nameof(newWidth));
        Guard.InRange(newHeight, MinSize, MaxSize, nameof(newHeight));

        var newCells = new Cell[newWidth * newHeight];
        for (int y = 0; y < newHeight; y++) for (int x = 0; x < newWidth; x++) newCells[y * newWidth + x] = (x < SizeWidth && y < SizeHeight) ? _cells[y * SizeWidth + x] : new Cell(x, y);
        _cells = newCells;
        SizeWidth = newWidth;
        SizeHeight = newHeight;
    }

    internal void ReplaceFrame(Frame old, Frame replacement) => _frames[_frames.IndexOf(old)] = replacement;
}