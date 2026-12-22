using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Serialization;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Tests.Samples;
using System.Text;
using System.Text.Json;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Serialization;

public class DiagramSerializerTests
{
    private static string ToJson(Diagram d)
    {
        using var ms = new MemoryStream();
        DiagramSerializer.Save(d, ms);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static OperationResult<Diagram> FromJson(string json)
    {
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return DiagramSerializer.Load(ms);
    }

    private static Diagram LoadOk(string json)
    {
        var r = FromJson(json);
        Assert.True(r.IsSuccess, r.Error);
        return r.Value;
    }

    private static string Doc(string canvasBody = "") => $$"""
        { "formatVersion": 1, "name": "T", "canvas": { "sizeWidth": 6, "sizeHeight": 8{{canvasBody}} } }
        """;

    private static string Cell(int x, int y, string block)
        => $$"""{ "x": {{x}}, "y": {{y}}, "block": {{block}} }""";

    private static string Act(string type, string messages = "")
        => messages.Length == 0
            ? $$"""{ "kind": "activity", "type": "{{type}}" }"""
            : $$"""{ "kind": "activity", "type": "{{type}}", "messages": [ {{messages}} ] }""";

    private static string M(string type, string name = "m")
        => $$"""{ "type": "{{type}}", "name": "{{name}}" }""";

    private static string Cells(params string[] cells)
    {
        string joined = string.Join(", ", cells);
        return $$""", "cells": [ {{joined}} ]""";
    }

    private static string Fr(string kind, int x1, int y1, int x2, int y2, string extra = "\"condition\": \"c\"")
        => $$"""{ "kind": "{{kind}}", "from": { "x": {{x1}}, "y": {{y1}} }, "to": { "x": {{x2}}, "y": {{y2}} }, {{extra}} }""";

    private static string Frames(params string[] frames)
    {
        string joined = string.Join(", ", frames);
        return $$""", "frames": [ {{joined}} ]""";
    }

    [Fact]
    public void RoundTrip_PreservesEverything()
    {
        var original = SampleDiagram.Build();
        string json1 = ToJson(original);

        var loaded = LoadOk(json1);
        string json2 = ToJson(loaded);

        Assert.Equal(json1, json2);

        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.Description, loaded.Description);
        Assert.Equal(8, loaded.Canvas.SizeWidth);
        Assert.Equal(12, loaded.Canvas.SizeHeight);
        Assert.Equal(SampleDiagram.NonEmptyCells, loaded.Canvas.Cells.Count(c => !c.IsEmpty));
        Assert.Equal(SampleDiagram.FrameCountWithMain, loaded.Canvas.Frames.Count);
        Assert.Equal(original.Canvas.Frames.Select(f => f.FrameType),
                     loaded.Canvas.Frames.Select(f => f.FrameType));
    }

    [Fact]
    public void RoundTrip_RestoresDepthCache()
    {
        var loaded = LoadOk(ToJson(SampleDiagram.Build()));
        var activity = (Activity)loaded.Canvas.GetCell(3, 4).Block!;
        Assert.Equal(1, activity.Depth);
    }

    [Fact]
    public void RoundTrip_PreservesMainFrameFields()
    {
        var main = LoadOk(ToJson(SampleDiagram.Build())).Canvas.MainFrame!;
        Assert.Equal("login", main.Name);
        Assert.Equal("Client", main.CalledBy);
        Assert.Equal("bool", main.ResultType);
        Assert.Equal(2, main.Arguments.Count);
        Assert.Equal(new Argument("p", "string"), main.Arguments[1]);
    }

    [Fact]
    public void RoundTrip_PreservesMessageDetails()
    {
        var loaded = LoadOk(ToJson(SampleDiagram.Build()));
        var a = (Activity)loaded.Canvas.GetCell(0, 2).Block!;
        var m = Assert.Single(a.Messages);
        Assert.Equal(MessageType.ToRight, m.Type);
        Assert.Equal("login", m.Name);
        Assert.Equal(["u", "p"], m.Arguments);

        var create = (Activity)loaded.Canvas.GetCell(0, 7).Block!;
        Assert.Equal("new", create.Messages[0].Name);
    }

    [Fact]
    public void RoundTrip_PreservesAnonymousObject()
    {
        var loaded = LoadOk(ToJson(SampleDiagram.Build()));
        var lifeline = (Lifeline)loaded.Canvas.GetCell(3, 1).Block!;
        Assert.Equal(new ObjectInfo("Server", ""), lifeline.ObjectInfo);
    }

    [Fact]
    public void Save_UsesCamelCaseStringsDiscriminatorsAndReadableCyrillic()
    {
        string json = ToJson(SampleDiagram.Build());

        Assert.Contains("\"formatVersion\": 1", json);
        Assert.Contains("\"kind\": \"lifeline\"", json);
        Assert.Contains("\"kind\": \"activity\"", json);
        Assert.Contains("\"type\": \"start\"", json);
        Assert.Contains("\"addDepth\"", json);
        Assert.Contains("\"kind\": \"alt\"", json);
        Assert.Contains("Пример для тестов", json);
        Assert.DoesNotContain("\"depth\"", json);
    }

    [Fact]
    public void Save_WritesOnlyNonEmptyCells_AndMainFrameWithoutCoordinates()
    {
        using var doc = JsonDocument.Parse(ToJson(SampleDiagram.Build()));
        var canvas = doc.RootElement.GetProperty("canvas");

        Assert.Equal(SampleDiagram.NonEmptyCells, canvas.GetProperty("cells").GetArrayLength());
        Assert.Equal(5, canvas.GetProperty("frames").GetArrayLength());

        var main = canvas.GetProperty("mainFrame");
        Assert.False(main.TryGetProperty("from", out _));
        Assert.False(main.TryGetProperty("to", out _));
    }

    [Fact]
    public void Save_OrdersCellsByRowsThenColumns()
    {
        using var doc = JsonDocument.Parse(ToJson(SampleDiagram.Build()));
        var coords = doc.RootElement.GetProperty("canvas").GetProperty("cells").EnumerateArray()
            .Select(c => (Y: c.GetProperty("y").GetInt32(), X: c.GetProperty("x").GetInt32()))
            .ToList();

        Assert.Equal(coords.OrderBy(c => c.Y).ThenBy(c => c.X), coords);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ это не json")]
    [InlineData("[]")]
    [InlineData("42")]
    public void Load_NotADiagramFile_Fails(string content)
    {
        var r = FromJson(content);
        Assert.False(r.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(r.Error));
    }

    [Fact]
    public void Load_MissingVersion_Fails()
        => Assert.False(FromJson("""{ "name": "T", "canvas": { "sizeWidth": 6, "sizeHeight": 8 } }""").IsSuccess);

    [Fact]
    public void Load_NewerVersion_FailsWithClearMessage()
    {
        var r = FromJson("""{ "formatVersion": 2 }""");
        Assert.False(r.IsSuccess);
        Assert.Contains("newer", r.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Load_ZeroVersion_Fails()
        => Assert.False(FromJson("""{ "formatVersion": 0 }""").IsSuccess);

    [Fact]
    public void Load_MissingRequiredField_Fails()
        => Assert.False(FromJson("""{ "formatVersion": 1, "name": "T", "canvas": { "sizeHeight": 8 } }""").IsSuccess);

    [Fact]
    public void Load_NullInNonNullableField_Fails()
        => Assert.False(FromJson("""{ "formatVersion": 1, "name": null, "canvas": { "sizeWidth": 6, "sizeHeight": 8 } }""").IsSuccess);

    [Fact]
    public void Load_UnknownField_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, """{ "kind": "activity", "type": "start", "depth": 3 }""")))).IsSuccess);

    [Fact]
    public void Load_UnknownEnumValue_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, Act("bogus"))))).IsSuccess);

    [Fact]
    public void Load_NumberInsteadOfEnumName_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, """{ "kind": "activity", "type": 0 }""")))).IsSuccess);

    [Fact]
    public void Load_UnknownBlockKind_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, """{ "kind": "table", "type": "start" }""")))).IsSuccess);

    [Fact]
    public void Load_MainFrameInsideFramesList_Fails()
        => Assert.False(FromJson(Doc(Frames(Fr("main", 0, 0, 5, 7, "\"name\": \"x\"")))).IsSuccess);

    [Fact]
    public void Load_DiscriminatorNotFirst_Works()
    {
        var loaded = LoadOk(Doc(Cells(Cell(1, 1, """{ "type": "start", "kind": "activity" }"""))));
        Assert.IsType<Activity>(loaded.Canvas.GetCell(1, 1).Block);
    }

    [Fact]
    public void Load_CellOutsideCanvas_FailsWithCoordinates()
    {
        var r = FromJson(Doc(Cells(Cell(6, 1, Act("start")))));
        Assert.False(r.IsSuccess);
        Assert.Contains("(6, 1)", r.Error!);
    }

    [Fact]
    public void Load_DuplicateCell_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, Act("start")), Cell(1, 1, Act("end"))))).IsSuccess);

    [Fact]
    public void Load_StartLifelineWithoutObjectInfo_Fails()
    {
        var r = FromJson(Doc(Cells(Cell(1, 1, """{ "kind": "lifeline", "type": "start" }"""))));
        Assert.False(r.IsSuccess);
        Assert.Contains("(1, 1)", r.Error!);
    }

    [Fact]
    public void Load_BlankDiagramName_Fails()
        => Assert.False(FromJson("""{ "formatVersion": 1, "name": " ", "canvas": { "sizeWidth": 6, "sizeHeight": 8 } }""").IsSuccess);

    [Fact]
    public void Load_CanvasSizeOutOfRange_Fails()
        => Assert.False(FromJson("""{ "formatVersion": 1, "name": "T", "canvas": { "sizeWidth": 0, "sizeHeight": 8 } }""").IsSuccess);

    [Fact]
    public void Load_ConflictingMessageSlots_FailsWithCell()
    {
        var r = FromJson(Doc(Cells(Cell(1, 1, Act("start", M("fromLeft") + ", " + M("addDepthToLeft"))))));
        Assert.False(r.IsSuccess);
        Assert.Contains("(1, 1)", r.Error!);
    }

    [Fact]
    public void Load_AddDepthOnLastRow_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 7, Act("start", M("addDepth")))))).IsSuccess);

    [Fact]
    public void Load_SelfCallClashingWithCellBelow_Fails()
        => Assert.False(FromJson(Doc(Cells(
            Cell(1, 1, Act("start", M("addDepth"))),
            Cell(1, 2, Act("standard", M("toRight")))))).IsSuccess);

    [Fact]
    public void Load_PartiallyOverlappingFrames_Fails()
    {
        var r = FromJson(Doc(Frames(Fr("opt", 0, 1, 2, 4), Fr("loop", 1, 3, 4, 6))));
        Assert.False(r.IsSuccess);
        Assert.Contains("overlap", r.Error!);
    }

    [Fact]
    public void Load_FrameTouchingFirstRow_Fails()
        => Assert.False(FromJson(Doc(Frames(Fr("loop", 1, 0, 3, 2)))).IsSuccess);

    [Fact]
    public void Load_FrameOutsideCanvas_Fails()
        => Assert.False(FromJson(Doc(Frames(Fr("loop", 1, 1, 9, 2)))).IsSuccess);

    [Fact]
    public void Load_AltFrameWithBadDelimiters_Fails()
        => Assert.False(FromJson(Doc(Frames(
            Fr("alt", 0, 1, 3, 3, "\"delimiters\": [1, 5], \"conditions\": [\"a\", \"b\", \"c\"]")))).IsSuccess);

    [Fact]
    public void Load_BlankFrameCondition_Fails()
        => Assert.False(FromJson(Doc(Frames(Fr("loop", 1, 1, 3, 2, "\"condition\": \" \"")))).IsSuccess);

    [Fact]
    public void Load_DanglingArrow_IsAllowed_AndReportedByMessageChecker()
    {
        var loaded = LoadOk(Doc(Cells(Cell(0, 1, Act("start", M("toRight"))))));
        Assert.NotEmpty(MessageChecker.Resolve(loaded.Canvas).Issues);
    }

    [Fact]
    public void Load_UnclosedNesting_IsAllowed()
    {
        var loaded = LoadOk(Doc(Cells(Cell(1, 1, Act("start", M("addDepth"))))));
        Assert.Equal(6, loaded.Canvas.SizeWidth);
    }

    [Fact]
    public void Load_CellOrderInFile_DoesNotMatter()
    {
        var loaded = LoadOk(Doc(Cells(
            Cell(1, 3, Act("standard", M("removeDepth"))),
            Cell(1, 2, Act("standard", M("addDepth"))),
            Cell(1, 4, Act("end")))));

        Assert.Equal(1, ((Activity)loaded.Canvas.GetCell(1, 3).Block!).Depth);
    }

    [Fact]
    public void Load_WithoutMainFrameSection_UsesDefaults()
    {
        var main = LoadOk(Doc()).Canvas.MainFrame!;
        Assert.Equal("T", main.Name);
        Assert.Equal("", main.CalledBy);
        Assert.Empty(main.Arguments);
    }

    [Fact]
    public void Load_MainFrameSection_IsApplied()
    {
        var loaded = LoadOk(Doc(""", "mainFrame": { "name": "calc", "calledBy": "Client", "resultType": "int", "arguments": [ { "name": "a", "type": "int" } ] }"""));
        var main = loaded.Canvas.MainFrame!;
        Assert.Equal("calc", main.Name);
        Assert.Equal("int", main.ResultType);
        Assert.Single(main.Arguments);
    }

    [Fact]
    public void Load_Utf8Bom_IsAccepted()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Doc())).ToArray();
        using var ms = new MemoryStream(bytes);
        Assert.True(DiagramSerializer.Load(ms).IsSuccess);
    }

    [Fact]
    public void FileRoundTrip_OverwritesAndLeavesNoTempFile()
    {
        string path = Path.Combine(Path.GetTempPath(), $"seqd-{Guid.NewGuid():N}{DiagramSerializer.FileExtension}");
        try
        {
            var diagram = SampleDiagram.Build();
            DiagramSerializer.Save(diagram, path);
            DiagramSerializer.Save(diagram, path);

            Assert.False(File.Exists(path + ".tmp"));

            var r = DiagramSerializer.Load(path);
            Assert.True(r.IsSuccess, r.Error);
            Assert.Equal(ToJson(diagram), ToJson(r.Value));
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }

    [Fact]
    public void Load_MissingFile_ThrowsIoException()
    {
        string path = Path.Combine(Path.GetTempPath(), $"nope-{Guid.NewGuid():N}.seqd");
        Assert.Throws<FileNotFoundException>(() => DiagramSerializer.Load(path));
    }

    [Fact]
    public void RoundTrip_ActivitySingle()
    {
        var e = NewEditor();
        e.SetBlock(1, 1, new Activity(ActivityType.Single));

        string json = ToJson(e.Diagram);
        Assert.Contains("\"type\": \"single\"", json);
        Assert.Equal(ActivityType.Single, ((Activity)LoadOk(json).Canvas.GetCell(1, 1).Block!).Type);
    }

    [Fact]
    public void RoundTrip_InlineMessages_KeepResultVariableAndLifelineReceivers()
    {
        var e = new DiagramEditor(Diagram.CreateEmpty("T", 6, 6));
        Assert.True(e.SetBlock(0, 1, new Activity(ActivityType.Single, 0,
            [new Message(MessageType.InlineToRight, "calc", ["a"], "r")])).IsSuccess);
        Assert.True(e.SetBlock(3, 1, Lifeline.Standard(new Message(MessageType.InlineFromLeft))).IsSuccess);

        string json = ToJson(e.Diagram);
        Assert.Contains("\"resultVariable\": \"r\"", json);
        Assert.Contains("\"inlineFromLeft\"", json);

        var loaded = LoadOk(json);
        var activity = (Activity)loaded.Canvas.GetCell(0, 1).Block!;
        Assert.Equal("r", activity.Messages[0].ResultVariable);
        var lifeline = (Lifeline)loaded.Canvas.GetCell(3, 1).Block!;
        Assert.Equal(MessageType.InlineFromLeft, Assert.Single(lifeline.Messages).Type);
        Assert.Equal(json, ToJson(loaded));
    }

    [Fact]
    public void Load_InlineSourceWithoutName_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, Act("single", """{ "type": "inlineToRight" }"""))))).IsSuccess);

    [Fact]
    public void Load_ResultVariableOnOrdinaryMessage_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1,
            Act("single", """{ "type": "toRight", "name": "m", "resultVariable": "r" }"""))))).IsSuccess);

    [Fact]
    public void Load_MessagesOnStartLifeline_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, """
            { "kind": "lifeline", "type": "start", "objectInfo": { "class": "A", "name": "a" },
              "messages": [ { "type": "inlineFromLeft" } ] }
            """)))).IsSuccess);

    [Fact]
    public void Load_SourceMessageOnLifeline_Fails()
        => Assert.False(FromJson(Doc(Cells(Cell(1, 1, """
            { "kind": "lifeline", "type": "standard", "messages": [ { "type": "inlineToRight", "name": "m" } ] }
            """)))).IsSuccess);

    [Fact]
    public void Load_ReceiverOnStandardLifeline_Works()
    {
        var loaded = LoadOk(Doc(Cells(Cell(1, 1, """
            { "kind": "lifeline", "type": "standard", "messages": [ { "type": "inlineFromRight" } ] }
            """))));
        Assert.Single(((Lifeline)loaded.Canvas.GetCell(1, 1).Block!).Messages);
    }
}