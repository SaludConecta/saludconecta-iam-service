using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.UnitTests.Domain;

public sealed class EmailTests
{
    [Fact]
    public void Should_NormalizeToLowerCase_When_EmailIsValid()
    {
        Assert.Equal("rosa@demo.pe", Email.Create("  Rosa@Demo.PE ").Value);
    }

    [Theory]
    [InlineData("rosa")]
    [InlineData("rosa@demo")]
    [InlineData("rosa @demo.pe")]
    [InlineData("")]
    [InlineData(null)]
    public void Should_Reject_When_EmailIsInvalid(string? value)
    {
        var exception = Assert.Throws<DomainValidationException>(() => Email.Create(value));

        Assert.Equal("email", exception.Field);
    }

    [Fact]
    public void Should_BeEqual_When_ValuesDifferOnlyInCase()
    {
        Assert.Equal(Email.Create("A@B.PE"), Email.Create("a@b.pe"));
    }
}
