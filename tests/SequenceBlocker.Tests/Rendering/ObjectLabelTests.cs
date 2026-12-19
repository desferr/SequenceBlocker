using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.Tests.Rendering;

public class ObjectLabelTests
{
    [Fact]
    public void NamedObject_IsNameColonClass()
        => Assert.Equal("obj1:Object1", ObjectLabel.Format(new ObjectInfo("Object1", "obj1")));

    [Fact]
    public void AnonymousObject_IsColonClass()
        => Assert.Equal(":Object1", ObjectLabel.Format(new ObjectInfo("Object1", "")));
}