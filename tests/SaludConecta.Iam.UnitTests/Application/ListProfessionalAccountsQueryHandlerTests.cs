using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class ListProfessionalAccountsQueryHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IEstablishmentRepository> _establishments = new();
    private readonly ListProfessionalAccountsQueryHandler _handler;

    public ListProfessionalAccountsQueryHandlerTests()
    {
        _establishments.Setup(e => e.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Establishment.Create(AccountFactory.SantaRosa, "C.S. Santa Rosa", "I-3", "Comas")]);
        _accounts.Setup(a => a.SearchProfessionalsAsync(It.IsAny<ProfessionalSearchCriteria>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([AccountFactory.Professional()], 1));
        _handler = new ListProfessionalAccountsQueryHandler(_accounts.Object, _establishments.Object, new FakeTimeProvider(AccountFactory.Now));
    }

    [Fact]
    public async Task Should_MapProfessionalsWithEstablishmentName_When_Listing()
    {
        var page = await _handler.HandleAsync(new ListProfessionalAccountsQuery(null, null, null, null, null, null), CancellationToken.None);

        var item = Assert.Single(page.Items);
        Assert.Equal("Luis Mendoza", item.FullName);
        Assert.Equal("PHYSICIAN", item.Profession);
        Assert.Equal("C.S. Santa Rosa", item.Establishment.Name);
        Assert.Equal("ACTIVE", item.Status);
        Assert.Equal((1, 20, 1), (page.Page, page.Size, page.Total));
    }

    [Fact]
    public async Task Should_PassFiltersToRepository_When_FiltersAreValid()
    {
        await _handler.HandleAsync(
            new ListProfessionalAccountsQuery("40000002", AccountFactory.SantaRosa.Value, "PHYSICIAN", "ACTIVE", 2, 5),
            CancellationToken.None);

        _accounts.Verify(a => a.SearchProfessionalsAsync(
            It.Is<ProfessionalSearchCriteria>(c =>
                c.DocumentNumber == "40000002" && c.EstablishmentId == AccountFactory.SantaRosa
                && c.Profession == Profession.PHYSICIAN && c.Status == AccountStatus.ACTIVE && c.Page == 2 && c.Size == 5),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("SURGEON", null, 1, 20, "profession")]
    [InlineData(null, "DELETED", 1, 20, "status")]
    [InlineData(null, null, 0, 20, "page")]
    [InlineData(null, null, 1, 500, "size")]
    public async Task Should_RejectAsValidation_When_FilterIsInvalid(string? profession, string? status, int page, int size, string field)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _handler.HandleAsync(new ListProfessionalAccountsQuery(null, null, profession, status, page, size), CancellationToken.None));

        Assert.Contains(field, exception.Errors.Keys);
    }
}
