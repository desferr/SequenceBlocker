using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Rendering;

public static class ObjectLabel
{
    public static string Format(ObjectInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        return $"{info.Name}:{info.Class}";
    }
}