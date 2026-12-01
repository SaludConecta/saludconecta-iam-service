using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.UnitTests.Domain;

public sealed class DocumentNumberTests
{
    [Fact]
    public void Should_CreateDocument_When_DniHasEightDigits()
    {
        var document = DocumentNumber.Create(DocumentType.DNI, " 70000001 ");

        Assert.Equal(DocumentType.DNI, document.Type);
        Assert.Equal("70000001", document.Number);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("123456789")]
    [InlineData("7000000A")]
    [InlineData("")]
    [InlineData(null)]
    public void Should_RejectWithDniMessage_When_DniFormatIsInvalid(string? number)
    {
        var exception = Assert.Throws<DomainValidationException>(() => DocumentNumber.Create(DocumentType.DNI, number));

        Assert.Equal("documentNumber", exception.Field);
        Assert.Equal("Ingrese los 8 dígitos de su DNI", exception.Message);
    }

    [Theory]
    [InlineData(DocumentType.CE, "ab1234567890")]
    [InlineData(DocumentType.PASSPORT, "X1234567")]
    public void Should_NormalizeToUpperCase_When_AlphanumericDocumentIsValid(DocumentType type, string number)
    {
        var document = DocumentNumber.Create(type, number);

        Assert.Equal(number.ToUpperInvariant(), document.Number);
    }

    [Theory]
    [InlineData(DocumentType.CE, "1234567890123")]
    [InlineData(DocumentType.PASSPORT, "AB-123")]
    public void Should_Reject_When_AlphanumericDocumentIsInvalid(DocumentType type, string number)
    {
        Assert.Throws<DomainValidationException>(() => DocumentNumber.Create(type, number));
    }

    [Theory]
    [InlineData("DNI", true)]
    [InlineData("CE", true)]
    [InlineData("PASSPORT", true)]
    [InlineData("dni", false)]
    [InlineData("1", false)]
    [InlineData(null, false)]
    public void Should_ParseOnlyContractValues_When_ParsingDocumentType(string? value, bool expected)
    {
        Assert.Equal(expected, DocumentNumber.TryParseType(value, out _));
    }
}
