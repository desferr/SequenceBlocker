using System.Text;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Serialization;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.Tests.Samples;

public class OrderCheckoutDiagramTests
{
    [Fact]
    public void Builds_WithExpectedSize()
    {
        var d = OrderCheckoutDiagram.Build();
        Assert.Equal(OrderCheckoutDiagram.Width, d.Canvas.SizeWidth);
        Assert.Equal(OrderCheckoutDiagram.Height, d.Canvas.SizeHeight);
    }

    [Fact]
    public void HasNoDanglingArrows()
    {
        var issues = MessageChecker.Resolve(OrderCheckoutDiagram.Build().Canvas).Issues;
        Assert.True(issues.Count == 0, string.Join("\n", issues.Select(i => i.Description)));
    }

    [Fact]
    public void HasNoDepthProblems()
    {
        var issues = DepthRecalculator.RecalculateAll(OrderCheckoutDiagram.Build().Canvas);
        Assert.True(issues.Count == 0, string.Join("\n", issues.Select(i => i.Description)));
    }

    [Fact]
    public void AllArrowsAreClosed()
    {
        var arrows = MessageChecker.Resolve(OrderCheckoutDiagram.Build().Canvas).Arrows;
        Assert.NotEmpty(arrows);
        Assert.All(arrows, a => Assert.False(a.IsOpenEnded));
    }

    [Fact]
    public void CoversEveryKindOfMessageLifelineActivityAndFrame()
    {
        var canvas = OrderCheckoutDiagram.Build().Canvas;
        var blocks = canvas.Cells.Select(c => c.Block).OfType<Block>().ToList();
        var activities = blocks.OfType<Activity>().ToList();

        Assert.Equal(Enum.GetValues<MessageType>().ToHashSet(),
                     activities.SelectMany(a => a.Messages).Select(m => m.Type).ToHashSet());
        Assert.Equal(Enum.GetValues<ActivityType>().ToHashSet(),
                     activities.Select(a => a.Type).ToHashSet());
        Assert.Equal(Enum.GetValues<LifelineType>().ToHashSet(),
                     blocks.OfType<Lifeline>().Select(l => l.Type).ToHashSet());
        Assert.Equal(Enum.GetValues<FrameKind>().ToHashSet(),
                     canvas.Frames.Select(f => f.FrameType).ToHashSet());
    }

    [Fact]
    public void ContainsNestedActivities()
        => Assert.Contains(OrderCheckoutDiagram.Build().Canvas.Cells,
            c => c.Block is Activity { Depth: > 0 });

    [Fact]
    public void SurvivesSerializationRoundTrip()
    {
        var original = OrderCheckoutDiagram.Build();

        using var first = new MemoryStream();
        DiagramSerializer.Save(original, first);
        string json1 = Encoding.UTF8.GetString(first.ToArray());

        first.Position = 0;
        var loaded = DiagramSerializer.Load(first);
        Assert.True(loaded.IsSuccess, loaded.Error);

        using var second = new MemoryStream();
        DiagramSerializer.Save(loaded.Value, second);
        Assert.Equal(json1, Encoding.UTF8.GetString(second.ToArray()));
    }

    [Fact]
    public void RendersWithoutExceptions()
    {
        using var renderer = new DiagramRenderer(new RenderSettings());
        using var bmp = renderer.RenderToBitmap(OrderCheckoutDiagram.Build(), 1f, showGrid: true);
        Assert.Equal(840, bmp.Width);
        Assert.Equal(2310, bmp.Height);
    }
}