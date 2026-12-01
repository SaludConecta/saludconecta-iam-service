using System.Text.RegularExpressions;
using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Domain.Model;

/// <summary>Digital identity of a patient, professional or administrator (aggregate root).</summary>
public sealed partial class UserAccount
{
    public const int MaxFailedSignInAttempts = 3;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private DocumentType _documentType;
    private string _documentNumber = string.Empty;

    private UserAccount()
    {
        // Required by EF Core.
    }

    public AccountId Id { get; private set; }

    public DocumentNumber Document => DocumentNumber.Rehydrate(_documentType, _documentNumber);

    public string FirstNames { get; private set; } = string.Empty;

    public string LastNames { get; private set; } = string.Empty;

    public string FullName => $"{FirstNames} {LastNames}";

    public Email Email { get; private set; } = null!;

    public string? Phone { get; private set; }

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public AccountStatus Status { get; private set; }

    public Profession? Profession { get; private set; }

    public EstablishmentId? EstablishmentId { get; private set; }

    public Guid? PatientId { get; private set; }

    public int FailedSignInAttempts { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset? DeactivatedAt { get; private set; }

    public string? DeactivationReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static UserAccount RegisterPatient(
        DocumentNumber document,
        string? firstNames,
        string? lastNames,
        Email email,
        string? phone,
        string passwordHash,
        Guid patientId,
        DateTimeOffset now)
    {
        var account = Create(UserRole.PATIENT, document, firstNames, lastNames, email, phone, passwordHash, now);
        account.PatientId = patientId;
        return account;
    }

    public static UserAccount RegisterProfessional(
        DocumentNumber document,
        string? firstNames,
        string? lastNames,
        Email email,
        Profession profession,
        EstablishmentId establishmentId,
        string passwordHash,
        DateTimeOffset now)
    {
        var account = Create(UserRole.PROFESSIONAL, document, firstNames, lastNames, email, null, passwordHash, now);
        account.Profession = profession;
        account.EstablishmentId = establishmentId;
        return account;
    }

    public static UserAccount CreateAdministrator(
        DocumentNumber document,
        string? firstNames,
        string? lastNames,
        Email email,
        EstablishmentId establishmentId,
        string passwordHash,
        DateTimeOffset now)
    {
        var account = Create(UserRole.ADMIN, document, firstNames, lastNames, email, null, passwordHash, now);
        account.EstablishmentId = establishmentId;
        return account;
    }

    /// <summary>True while a temporary lock (after too many failed sign-ins) is in force.</summary>
    public bool IsLockedAt(DateTimeOffset now) =>
        Status == AccountStatus.LOCKED && LockedUntil is { } until && until > now;

    public bool IsInactive => Status == AccountStatus.INACTIVE;

    /// <summary>Status as seen at a given instant: an expired lock is reported as ACTIVE.</summary>
    public AccountStatus StatusAt(DateTimeOffset now) =>
        Status == AccountStatus.LOCKED && !IsLockedAt(now) ? AccountStatus.ACTIVE : Status;

    public void RecordFailedSignIn(DateTimeOffset now)
    {
        ReleaseExpiredLock(now);
        if (Status != AccountStatus.ACTIVE)
        {
            return;
        }

        FailedSignInAttempts++;
        if (FailedSignInAttempts >= MaxFailedSignInAttempts)
        {
            Status = AccountStatus.LOCKED;
            LockedUntil = now.Add(LockoutDuration);
        }

        UpdatedAt = now;
    }

    public void RecordSuccessfulSignIn(DateTimeOffset now)
    {
        ReleaseExpiredLock(now);
        if (FailedSignInAttempts != 0)
        {
            FailedSignInAttempts = 0;
            UpdatedAt = now;
        }
    }

    public void Deactivate(string? reason, DateTimeOffset now)
    {
        if (Role != UserRole.PROFESSIONAL)
        {
            throw new BusinessRuleViolationException("Solo se pueden desactivar cuentas de profesionales.");
        }

        if (Status == AccountStatus.INACTIVE)
        {
            throw new BusinessRuleViolationException("La cuenta ya está desactivada.");
        }

        DeactivationReason = Guard.RequiredText(reason, "reason", "Indique el motivo de la desactivación", 500);
        Status = AccountStatus.INACTIVE;
        LockedUntil = null;
        FailedSignInAttempts = 0;
        DeactivatedAt = now;
        UpdatedAt = now;
    }

    public void ChangeEmail(Email email, DateTimeOffset now)
    {
        Email = email;
        UpdatedAt = now;
    }

    public void ChangePhone(string? phone, DateTimeOffset now)
    {
        Phone = NormalizePhone(phone);
        UpdatedAt = now;
    }

    private static UserAccount Create(
        UserRole role,
        DocumentNumber document,
        string? firstNames,
        string? lastNames,
        Email email,
        string? phone,
        string passwordHash,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new UserAccount
        {
            Id = AccountId.New(),
            _documentType = document.Type,
            _documentNumber = document.Number,
            FirstNames = Guard.RequiredText(firstNames, "firstNames", "Ingrese los nombres"),
            LastNames = Guard.RequiredText(lastNames, "lastNames", "Ingrese los apellidos"),
            Email = email,
            Phone = NormalizePhone(phone),
            PasswordHash = passwordHash,
            Role = role,
            Status = AccountStatus.ACTIVE,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    private void ReleaseExpiredLock(DateTimeOffset now)
    {
        if (Status == AccountStatus.LOCKED && !IsLockedAt(now))
        {
            Status = AccountStatus.ACTIVE;
            LockedUntil = null;
            FailedSignInAttempts = 0;
            UpdatedAt = now;
        }
    }

    private static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var normalized = phone.Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
        if (!PhonePattern().IsMatch(normalized))
        {
            throw new DomainValidationException("phone", "Ingrese un número de celular válido");
        }

        return normalized;
    }

    [GeneratedRegex(@"^\+?[0-9]{7,15}$")]
    private static partial Regex PhonePattern();
}
