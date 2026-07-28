namespace AssetFlow.Tests.Unit.Domain;

using FluentAssertions;
public class AssetTagTests
{
    
    [Theory]
    [InlineData("AST-00001")]
    [InlineData("AST-12345")]
    [InlineData("AST-99999")]
    public void CreateWithValidForm_ShouldSucceed(string value)
    {
        var tag = AssetTag.Create(value);
        tag.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("AST-1")]
    [InlineData("")]
    [InlineData("ast-00001")]
    [InlineData("AST-ABCDE")]
    public void CreateWithInvalidForm_ShouldThrowArgumentException(string value)
    {
        Action act = () => AssetTag.Create(value);
        act.Should().Throw<ArgumentException>();
    }
    
    [Fact]
    public void TwoTagsWithSameValue_ShouldBeEqual()
    {
        var tag1 = AssetTag.Create("AST-00001");
        var tag2 = AssetTag.Create("AST-00001");
        tag1.Value.Should().Be(tag2.Value);
    }

}
