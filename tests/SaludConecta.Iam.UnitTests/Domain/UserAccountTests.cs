using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.UnitTests.Domain;

public sealed class UserAccountTests
{
    private static readonly DateTimeOffset Now = AccountFactory.Now;

    [Fact]
    public void Should_CreateActivePatientWithPatientId_When_RegisteringPatient()
    {
        var patientId = Guid.NewGuid();

        var account = UserAccount.RegisterPatient(
            DocumentNumber.Create(DocumentType.DNI, "70000001"), " Rosa ", "Huamán", Email.Create("rosa@demo.pe"), "987654321", "hash", patientId, Now);

        Assert.Equal(UserRole.PATIENT, account.Role);
        Assert.Equal(AccountStatus.ACTIVE, account.Status);
        Assert.Equal(patientId, account.PatientId);
        Assert.Null(account.EstablishmentId);
        Assert.Equal("Rosa", account.FirstNames);
        Assert.Equal("987654321", account.Phone);
        Assert.NotEqual(Guid.Empty, account.Id.Value);
    }

    [Fact]
    public void Should_LinkEstablishmentAndProfession_When_RegisteringProfessional()
    {
        var account = AccountFactory.Professional();

        Assert.Equal(UserRole.PROFESSIONAL, account.Role);
        Assert.Equal(Profession.PHYSICIAN, account.Profession);
        Assert.Equal(AccountFactory.SantaRosa, account.EstablishmentId);
        Assert.Null(account.PatientId);
    }

    [Theory]
    [InlineData(null, "Pérez", "firstNames")]
    [InlineData("Ana", "  ", "lastNames")]
    public void Should_Reject_When_NamesAreMissing(string? firstNames, string? lastNames, string field)
    {
        var exception = Assert.Throws<DomainValidationException>(() => UserAccount.RegisterPatient(
            DocumentNumber.Create(DocumentType.DNI, "70000001"), firstNames, lastNames, Email.Create("a@b.pe"), null, "hash", Guid.NewGuid(), Now));

        Assert.Equal(field, exception.Field);
    }

    [Fact]
    public void Should_RejectPhone_When_FormatIsInvalid()
    {
        var exception = Assert.Throws<DomainValidationException>(() => UserAccount.RegisterPatient(
            DocumentNumber.Create(DocumentType.DNI, "70000001"), "Rosa", "Huamán", Email.Create("a@b.pe"), "abc", "hash", Guid.NewGuid(), Now));

        Assert.Equal("phone", exception.Field);
    }

    [Fact]
    public void Should_LockFor15Minutes_When_ThreeConsecutiveSignInsFail()
    {
        var account = AccountFactory.Patient();

        account.RecordFailedSignIn(Now);
        account.RecordFailedSignIn(Now.AddSeconds(10));
        Assert.False(account.IsLockedAt(Now.AddSeconds(10)));
        account.RecordFailedSignIn(Now.AddSeconds(20));

        Assert.Equal(AccountStatus.LOCKED, account.Status);
        Assert.Equal(Now.AddSeconds(20).AddMinutes(15), account.LockedUntil);
        Assert.True(account.IsLockedAt(Now.AddMinutes(15)));
        Assert.False(account.IsLockedAt(Now.AddSeconds(20).AddMinutes(15)));
    }

    [Fact]
    public void Should_ResetFailedAttempts_When_SignInSucceeds()
    {
        var account = AccountFactory.Patient();
        account.RecordFailedSignIn(Now);
        account.RecordFailedSignIn(Now);

        account.RecordSuccessfulSignIn(Now);
        account.RecordFailedSignIn(Now);

        Assert.Equal(1, account.FailedSignInAttempts);
        Assert.Equal(AccountStatus.ACTIVE, account.Status);
    }

    [Fact]
    public void Should_ReportActiveAndRestartCount_When_LockHasExpired()
    {
        var account = AccountFactory.Patient();
        for (var i = 0; i < UserAccount.MaxFailedSignInAttempts; i++)
        {
            account.RecordFailedSignIn(Now);
        }

        var later = Now.AddMinutes(16);
        Assert.Equal(AccountStatus.ACTIVE, account.StatusAt(later));

        account.RecordFailedSignIn(later);

        Assert.Equal(AccountStatus.ACTIVE, account.Status);
        Assert.Equal(1, account.FailedSignInAttempts);
    }

    [Fact]
    public void Should_BecomeInactive_When_ProfessionalIsDeactivated()
    {
        var account = AccountFactory.Professional();

        account.Deactivate("Cese de funciones", Now);

        Assert.Equal(AccountStatus.INACTIVE, account.Status);
        Assert.Equal(Now, account.DeactivatedAt);
        Assert.Equal("Cese de funciones", account.DeactivationReason);
    }

    [Fact]
    public void Should_Reject_When_DeactivatingAnInactiveProfessional()
    {
        var account = AccountFactory.Professional();
        account.Deactivate("Cese", Now);

        Assert.Throws<BusinessRuleViolationException>(() => account.Deactivate("Otra vez", Now));
    }

    [Fact]
    public void Should_Reject_When_DeactivatingAPatient()
    {
        Assert.Throws<BusinessRuleViolationException>(() => AccountFactory.Patient().Deactivate("Motivo", Now));
    }

    [Fact]
    public void Should_RequireReason_When_Deactivating()
    {
        var exception = Assert.Throws<DomainValidationException>(() => AccountFactory.Professional().Deactivate(" ", Now));

        Assert.Equal("reason", exception.Field);
    }

    [Fact]
    public void Should_NotCountAttempts_When_AccountIsInactive()
    {
        var account = AccountFactory.Professional();
        account.Deactivate("Cese", Now);

        account.RecordFailedSignIn(Now);

        Assert.Equal(0, account.FailedSignInAttempts);
        Assert.Equal(AccountStatus.INACTIVE, account.Status);
    }
}
