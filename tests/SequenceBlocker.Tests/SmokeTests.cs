using SequenceBlocker.Core.Model;

namespace SequenceBlocker.Tests;

public class SmokeTests
{
    [Fact]
    public void Diagram_CanBeCreated()
    {
        var d = Diagram.CreateEmpty("Test", 10, 10);
        Assert.Equal("Test", d.Name);
    }
}
