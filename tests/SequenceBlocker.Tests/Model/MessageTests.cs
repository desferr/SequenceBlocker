using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;

namespace SequenceBlocker.Tests.Model;

public class MessageTests
{
    [Fact]
    public void AllElevenTypesExist()
        => Assert.Equal(11, Enum.GetValues<MessageType>().Length);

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
}