using SequenceBlocker.Core.Common;

namespace SequenceBlocker.Core.Model;

public sealed class Diagram
{
    private string _name;
    private string _description = string.Empty;

    public string Name
    {
        get => _name;
        set => _name = Guard.NotBlank(value, nameof(value));
    }
    public string Description
    {
        get => _description;
        set => _description = value ?? string.Empty;
    }
    public Canvas Canvas { get; }

    public Diagram(string name, Canvas canvas, string description = "")
    {
        _name = Guard.NotBlank(name, nameof(name));
        Canvas = Guard.NotNull(canvas, nameof(canvas));
        Description = description;
    }
    public static Diagram CreateEmpty(string name, int sizeWidth, int sizeHeight, string description = "") => new(name, new Canvas(sizeWidth, sizeHeight), description);
}