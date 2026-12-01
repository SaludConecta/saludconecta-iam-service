using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Common;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.IntegrationEvents;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Accounts;

public sealed record RegisterPatientCommand(
    string? DocumentType,
    string? DocumentNumber,
    string? FirstNames,
    string? LastNames,
    string? Email,
    string? Phone,
    string? Password);

/// <summary>
/// US001: self-registration of a patient. If the document already belongs to a known patient without
/// an account (PatientIdentity), the account is linked to that same patientId.
/// </summary>
public sealed class RegisterPatientCommandHandler(
    IUserAccountRepository accounts,
    IPatientIdentityRepository patientIdentities,
    ISecretHasher secretHasher,
    IIntegrationEventOutbox outbox,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RegisterPatientCommand, AccountCreatedResult>
{
    public async Task<AccountCreatedResult> HandleAsync(RegisterPatientCommand command, CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        var document = DocumentInput.Parse(command.DocumentType, command.DocumentNumber, errors);
        var email = errors.Capture(() => Email.Create(command.Email));
        PasswordPolicy.Validate(command.Password, "password", errors);
        errors.ThrowIfAny();

        if (await accounts.ExistsByDocumentAsync(document!, cancellationToken))
        {
            throw new ConflictException(AccountMessages.DocumentAlreadyRegistered);
        }

        if (await accounts.ExistsByEmailAsync(email!, cancellationToken))
        {
            throw new ConflictException(AccountMessages.EmailAlreadyRegistered);
        }

        var now = timeProvider.GetUtcNow();
        var identity = await patientIdentities.GetByDocumentAsync(document!, cancellationToken);
        if (identity is null)
        {
            identity = PatientIdentity.Create(Guid.CreateVersion7(), document!, command.FirstNames, command.LastNames, null, now);
            patientIdentities.Add(identity);
        }
        else if (await accounts.GetByPatientIdAsync(identity.PatientId, cancellationToken) is not null)
        {
            throw new ConflictException(AccountMessages.DocumentAlreadyRegistered);
        }

        var account = UserAccount.RegisterPatient(
            document!,
            command.FirstNames,
            command.LastNames,
            email!,
            command.Phone,
            secretHasher.Hash(command.Password!),
            identity.PatientId,
            now);

        accounts.Add(account);
        outbox.Enqueue(new PatientRegisteredEvent(account.Id.Value, identity.PatientId));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AccountCreatedResult(account.Id.Value, identity.PatientId);
    }
}
