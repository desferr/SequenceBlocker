namespace SequenceBlocker.Tests;
internal sealed class TempDir : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), $"seqb-{Guid.NewGuid():N}");

    public TempDir() => Directory.CreateDirectory(Root);

    public string FilePath(string relative) => Path.Combine(Root, relative);

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); }
        catch (IOException) { /* не мешаем результату теста */ }
    }
}