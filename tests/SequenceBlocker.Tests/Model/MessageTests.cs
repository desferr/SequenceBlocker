using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Tests.Model;

public class MessageTests
{
    [Fact]
    public void AllSixteenTypesExist()
        => Assert.Equal(16, Enum.GetValues<MessageType>().Length);

    [Fact]
    public void Create_AlwaysNamedNew()
        => Assert.Equal("new", new Message(MessageType.Create, "whatever").Name);

    [Fact]
    public void Arguments_AreCopied()
    {
        var src = new List<string> { "a", "b" };
        var m = new Message(MessageType.FromLeft, "f", src);
        src.Add("c");
        Assert.Equal(2, m.Arguments.Count);
    }

    [Theory]
    [InlineData(MessageType.ToLeft, true)]
    [InlineData(MessageType.Create, true)]
    [InlineData(MessageType.FromLeft, false)]
    [InlineData(MessageType.AddDepth, false)]
    public void IsDashed_MatchesSpecification(MessageType type, bool expected)
        => Assert.Equal(expected, type.IsDashed());

    [Theory]
    [InlineData(MessageType.InlineToRight)]
    [InlineData(MessageType.InlineToLeft)]
    [InlineData(MessageType.InlineSelf)]
    public void InlineSource_RequiresName(MessageType type)
    {
        Assert.Throws<ArgumentException>(() => new Message(type));
        Assert.Throws<ArgumentException>(() => new Message(type, "  "));
    }

    [Fact]
    public void InlineSource_KeepsTrimmedResultVariable_BlankBecomesNull()
    {
        Assert.Equal("r", new Message(MessageType.InlineSelf, "m", null, " r ").ResultVariable);
        Assert.Null(new Message(MessageType.InlineSelf, "m", null, "  ").ResultVariable);
        Assert.Null(new Message(MessageType.InlineSelf, "m").ResultVariable);
    }

    [Theory]
    [InlineData(MessageType.ToRight)]
    [InlineData(MessageType.FromLeft)]
    [InlineData(MessageType.Create)]
    [InlineData(MessageType.RemoveDepth)]
    [InlineData(MessageType.InlineFromLeft)]
    public void ResultVariable_OnOtherTypes_Throws(MessageType type)
        => Assert.Throws<ArgumentException>(() => new Message(type, "m", null, "r"));

    [Theory]
    [InlineData(MessageType.InlineFromLeft)]
    [InlineData(MessageType.InlineFromRight)]
    public void InlineReceiver_IgnoresNameAndArguments(MessageType type)
    {
        var m = new Message(type, "ignored", ["x"]);
        Assert.Equal("", m.Name);
        Assert.Empty(m.Arguments);
    }

    [Fact]
    public void InlineText_Variants()
    {
        Assert.Equal("r = m(a, b)", MessageChecker.BuildText(new Message(MessageType.InlineSelf, "m", ["a", "b"], "r")));
        Assert.Equal("r = m()", MessageChecker.BuildText(new Message(MessageType.InlineSelf, "m", null, "r")));
        Assert.Equal("m(a, b)", MessageChecker.BuildText(new Message(MessageType.InlineToLeft, "m", ["a", "b"])));
        Assert.Equal("", MessageChecker.BuildText(new Message(MessageType.InlineFromRight)));
    }
}