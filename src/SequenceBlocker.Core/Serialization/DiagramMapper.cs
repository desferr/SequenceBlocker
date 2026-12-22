using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Core.Serialization;

internal static class DiagramMapper
{
    public static DiagramFileDto ToDto(Diagram diagram)
    {
        var canvas = diagram.Canvas;
        var cells = canvas.Cells.Where(c => c.Block is not null).Select(c => new CellDto { X = c.PosX, Y = c.PosY, Block = BlockToDto(c.Block!) }).ToList();
        var frames = canvas.Frames.Where(f => f is not MainFrame).Select(f => FrameToDto(f)).ToList();
        return new DiagramFileDto
        {
            FormatVersion = DiagramSerializer.CurrentFormatVersion,
            Name = diagram.Name,
            Description = diagram.Description,
            Canvas = new CanvasDto
            {
                SizeWidth = canvas.SizeWidth,
                SizeHeight = canvas.SizeHeight,
                Cells = cells,
                MainFrame = canvas.MainFrame is { } main ? MainFrameToDto(main) : null,
                Frames = frames
            }
        };
    }

    private static BlockDto BlockToDto(Block block) => block switch
    {
        Lifeline l => new LifelineDto
        {
            Type = l.Type,
            ObjectInfo = l.ObjectInfo is { } info ? new ObjectInfoDto { Class = info.Class, Name = info.Name } : null,
            Messages = l.Messages.Count == 0 ? null : l.Messages.Select(MessageToDto).ToList()
        },
        Activity a => new ActivityDto
        {
            Type = a.Type,
            Messages = a.Messages.Count == 0 ? null : a.Messages.Select(MessageToDto).ToList()
        },
        _ => throw new NotSupportedException($"A block of type {block.BlockType} is not supported by the file format.")
    };
    private static MessageDto MessageToDto(Message m) => new()
    {
        Type = m.Type,
        Name = m.Name.Length == 0 ? null : m.Name,
        Arguments = m.Arguments.Count == 0 ? null : m.Arguments.ToList(),
        ResultVariable = m.ResultVariable
    };
    private static FrameDto FrameToDto(Frame frame)
    {
        var from = new PointDto { X = frame.FromCell.PosX, Y = frame.FromCell.PosY };
        var to = new PointDto { X = frame.ToCell.PosX, Y = frame.ToCell.PosY };

        return frame switch
        {
            OptFrame f => new OptFrameDto { From = from, To = to, Condition = f.Condition },
            BreakFrame f => new BreakFrameDto { From = from, To = to, Condition = f.Condition },
            LoopFrame f => new LoopFrameDto { From = from, To = to, Condition = f.Condition },
            RefFrame f => new RefFrameDto
            {
                From = from,
                To = to,
                Name = f.Name,
                CalledBy = f.CalledBy,
                Arguments = f.Arguments?.ToList(),
                Result = f.Result
            },
            AltFrame f => new AltFrameDto
            {
                From = from,
                To = to,
                Delimiters = f.Delimiters.ToList(),
                Conditions = f.Conditions.ToList()
            },
            _ => throw new NotSupportedException($"A frame of type {frame.FrameType} is not supported by the file format.")
        };
    }
    private static MainFrameDto MainFrameToDto(MainFrame m) => new()
    {
        Name = m.Name,
        CalledBy = m.CalledBy.Length == 0 ? null : m.CalledBy,
        ResultType = m.ResultType.Length == 0 ? null : m.ResultType,
        Arguments = m.Arguments.Count == 0 ? null : m.Arguments.Select(a => new ArgumentDto { Name = a.Name, Type = a.Type }).ToList()
    };

    private sealed class LoadException(string message) : Exception(message);

    public static OperationResult<Diagram> FromDto(DiagramFileDto dto)
    {
        try
        {
            return OperationResult<Diagram>.Ok(Build(dto));
        }
        catch (LoadException ex)
        {
            return OperationResult<Diagram>.Fail(ex.Message);
        }
    }

    private static Diagram Build(DiagramFileDto dto)
    {
        var canvasDto = dto.Canvas;
        var diagram = Wrap("Diagram", () => Diagram.CreateEmpty(dto.Name, canvasDto.SizeWidth, canvasDto.SizeHeight, dto.Description));
        var canvas = diagram.Canvas;
        var editor = new DiagramEditor(diagram);

        foreach (var cellDto in canvasDto.Cells)
        {
            string where = $"Cell ({cellDto.X}, {cellDto.Y})";
            var cell = canvas.TryGetCell(cellDto.X, cellDto.Y) ?? throw new LoadException($"{where}: located outside the canvas {canvas.SizeWidth}x{canvas.SizeHeight}.");
            if (!cell.IsEmpty) throw new LoadException($"{where}: described in the file more than once.");
            var block = Wrap(where, () => BlockFromDto(cellDto.Block));
            editor.LoadBlockUnchecked(cellDto.X, cellDto.Y, block);
        }

        if (canvasDto.MainFrame is { } mainDto) Run("MainFrame", () => ApplyMainFrame(canvas.MainFrame!, mainDto));

        for (int i = 0; i < canvasDto.Frames.Count; i++)
        {
            var frameDto = canvasDto.Frames[i];
            string where = $"Frame ¹{i + 1}";
            var frame = Wrap(where, () => FrameFromDto(canvas, frameDto));
            Run(where, () => editor.LoadFrameUnchecked(frame));
        }

        var error = editor.CheckWholeDiagram();
        if (error is not null) throw new LoadException($"The file content violates the diagram rules. {error}");

        editor.FinishLoad();
        return diagram;
    }

    private static Block BlockFromDto(BlockDto dto) => dto switch
    {
        LifelineDto l => LifelineFromDto(l),
        ActivityDto a => ActivityFromDto(a),
        _ => throw new ArgumentException("Unknown block type.")
    };
    private static Lifeline LifelineFromDto(LifelineDto dto) => new(dto.Type, dto.ObjectInfo is null ? null : new ObjectInfo(dto.ObjectInfo.Class, dto.ObjectInfo.Name), dto.Messages?.Select(MessageFromDto).ToList());
    private static Activity ActivityFromDto(ActivityDto dto) => new(dto.Type, 0, dto.Messages?.Select(MessageFromDto).ToList());
    private static Message MessageFromDto(MessageDto dto) => new(dto.Type, dto.Name, dto.Arguments, dto.ResultVariable);
    private static Frame FrameFromDto(Canvas canvas, FrameDto dto)
    {
        var from = CellAt(canvas, dto.From, "Top-left corner");
        var to = CellAt(canvas, dto.To, "Bottom-right corner");

        return dto switch
        {
            OptFrameDto f => new OptFrame(from, to, f.Condition),
            BreakFrameDto f => new BreakFrame(from, to, f.Condition),
            LoopFrameDto f => new LoopFrame(from, to, f.Condition),
            RefFrameDto f => new RefFrame(from, to, f.Name, f.CalledBy, f.Arguments, f.Result),
            AltFrameDto f => new AltFrame(from, to, f.Delimiters, f.Conditions),
            _ => throw new ArgumentException("Unknown frame type.")
        };
    }
    private static void ApplyMainFrame(MainFrame main, MainFrameDto dto)
    {
        main.Name = dto.Name;
        main.CalledBy = dto.CalledBy ?? string.Empty;
        main.ResultType = dto.ResultType ?? string.Empty;
        main.SetArguments(dto.Arguments?.Select(a => new Argument(a.Name, a.Type)) ?? Enumerable.Empty<Argument>());
    }
    private static Cell CellAt(Canvas canvas, PointDto p, string what) => canvas.TryGetCell(p.X, p.Y) ?? throw new ArgumentException($"{what} ({p.X}, {p.Y}) is outside the canvas {canvas.SizeWidth}x{canvas.SizeHeight}.");
    private static T Wrap<T>(string where, Func<T> action)
    {
        try { return action(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            throw new LoadException($"{where}: {ex.Message}");
        }
    }
    private static void Run(string where, Action action) => Wrap(where, () => { action(); return 0; });
}