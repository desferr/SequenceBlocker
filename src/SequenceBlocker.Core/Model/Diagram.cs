using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Core.Model;

public sealed class Diagram
{
    private string _name;
    private string _description = string.Empty;

    public string Name
    {
        get => _name;
        internal set => _name = Guard.NotBlank(value, nameof(value));
    }
    public string Description
    {
        get => _description;
        internal set => _description = value ?? string.Empty;
    }
    public Canvas Canvas { get; }

    public Diagram(string name, Canvas canvas, string description = "")
    {
        _name = Guard.NotBlank(name, nameof(name));
        Canvas = Guard.NotNull(canvas, nameof(canvas));
        Description = description;
    }
    public static Diagram CreateEmpty(string name, int sizeWidth, int sizeHeight, string description = "")
    {
        var canvas = new Canvas(sizeWidth, sizeHeight);
        var main = new MainFrame(canvas.GetCell(0, 0), canvas.GetCell(sizeWidth - 1, sizeHeight - 1), name);
        canvas.AddFrame(main);
        return new Diagram(name, canvas, description);
    }
}