using System.Text;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Serialization;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.Tests.Samples;

public class StressDiagramTests
{
    private static readonly RenderSettings Settings = new();

    [Fact]
    public void Builds_WithExpectedSizeAndFrameCount()
    {
        var d = StressDiagram.Build();
        Assert.Equal(StressDiagram.Width, d.Canvas.SizeWidth);
        Assert.Equal(StressDiagram.Height, d.Canvas.SizeHeight);
        Assert.Equal(StressDiagram.ExpectedFrameCount, d.Canvas.Frames.Count);
    }

    [Fact]
    public void FramesNestEightLevelsDeep()
    {
        var canvas = StressDiagram.Build().Canvas;
        var frames = new FrameGeometry(new CellGeometry(Settings), Settings);
        Assert.Equal(StressDiagram.ExpectedDeepestFrameLevel, frames.Layout(canvas).Max(l => l.Level));
    }

    [Fact]
    public void ActivityDepth_ExceedsVisualLimit()
    {
        var canvas = StressDiagram.Build().Canvas;
        int max = canvas.Cells.Select(c => c.Block).OfType<Activity>().Max(a => a.Depth);

        Assert.Equal(StressDiagram.ExpectedMaxActivityDepth, max);
        Assert.True(max > Settings.MaxVisualDepth);
    }

    [Fact]
    public void HasExactlyTheIntendedOpenEndedArrows()
    {
        var r = MessageChecker.Resolve(StressDiagram.Build().Canvas);

        Assert.Equal(StressDiagram.ExpectedOpenEndedArrows, r.Arrows.Count(a => a.IsOpenEnded));
        Assert.True(r.Issues.Count == StressDiagram.ExpectedOpenEndedArrows,
            string.Join("\n", r.Issues.Select(i => i.Description)));
    }

    [Fact]
    public void HasExactlyTheIntendedDepthIssue()
    {
        var issues = DepthRecalculator.RecalculateAll(StressDiagram.Build().Canvas);
        Assert.True(issues.Count == StressDiagram.ExpectedDepthIssues,
            string.Join("\n", issues.Select(i => i.Description)));
    }

    [Fact]
    public void ContainsEmptyAndVeryLongLabels()
    {
        var arrows = MessageChecker.Resolve(StressDiagram.Build().Canvas).Arrows;
        Assert.Contains(arrows, a => a.Text.Length == 0);
        Assert.Contains(arrows, a => a.Text.Length >= 90);
    }

    [Fact]
    public void ArrowsOnRefFrames_LieOnTheirFrameBorder()
    {
        var diagram = StressDiagram.Build();
        var cells = new CellGeometry(Settings);
        var frames = new FrameGeometry(cells, Settings);
        var arrowGeo = new ArrowGeometry(cells, Settings, frames);
        var layouts = frames.Layout(diagram.Canvas);

        var onRef = MessageChecker.Resolve(diagram.Canvas).Arrows
            .Where(a => a.Source?.OnRef is not null || a.Target?.OnRef is not null)
            .ToList();
        Assert.Equal(4, onRef.Count);

        foreach (var arrow in onRef)
        {
            var rf = arrow.Source?.OnRef ?? arrow.Target?.OnRef;
            var rect = layouts.Single(l => ReferenceEquals(l.Frame, rf)).Rect;
            var shape = arrowGeo.Build(arrow, diagram.Canvas, layouts);
            var end = arrow.Source?.OnRef is not null ? shape.Points[0] : shape.Points[^1];

            Assert.Equal(rect.Left, end.X, 2);
            Assert.InRange(end.Y, rect.Top, rect.Bottom);
        }
    }

    [Fact]
    public void SurvivesSerializationRoundTrip()
    {
        using var first = new MemoryStream();
        DiagramSerializer.Save(StressDiagram.Build(), first);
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
        using var renderer = new DiagramRenderer(Settings);
        using var bmp = renderer.RenderToBitmap(StressDiagram.Build(), 1f, showGrid: true, showFrames: true);

        Assert.Equal(1120, bmp.Width);
        Assert.Equal(4620, bmp.Height);
    }

    [Fact]
    public void CoversAllInlineMessageTypes()
    {
        var types = StressDiagram.Build().Canvas.Cells
            .SelectMany(c => c.Block.MessagesOrEmpty())
            .Select(m => m.Type)
            .ToHashSet();

        foreach (var t in new[]
        {
            MessageType.InlineToRight, MessageType.InlineToLeft, MessageType.InlineSelf,
            MessageType.InlineFromLeft, MessageType.InlineFromRight
        })
            Assert.Contains(t, types);
    }

    [Fact]
    public void HasInlineSelfOnNestedActivity()
        => Assert.Contains(StressDiagram.Build().Canvas.Cells,
            c => c.Block is Activity { Depth: > 0 } a && a.HasMessage(MessageType.InlineSelf));
}