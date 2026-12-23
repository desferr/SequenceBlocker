using SequenceBlocker.Core.Serialization;
using Xunit.Abstractions;

namespace SequenceBlocker.Tests.Samples;

public class SampleExportTests(ITestOutputHelper output)
{
    [Fact(Skip = "Manual: writes the sample diagrams to .seqd files so they can be opened in the application")]
    public void Export_Samples_ToSeqdFiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sequenceblocker-samples");
        Directory.CreateDirectory(dir);

        DiagramSerializer.Save(SampleDiagram.Build(), Path.Combine(dir, "sample.seqd"));
        DiagramSerializer.Save(OrderCheckoutDiagram.Build(), Path.Combine(dir, "order-checkout.seqd"));
        DiagramSerializer.Save(StressDiagram.Build(), Path.Combine(dir, "stress.seqd"));

        output.WriteLine(dir);
    }
}