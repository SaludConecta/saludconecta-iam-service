using System.Security.Cryptography;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Common;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.IntegrationEvents;
using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Accounts;

public sealed record RegisterProfessionalCommand(
    string? DocumentType,
    string? DocumentNumber,
    string? FirstNames,
    string? LastNames,
    string? Email,
    string? Profession,
    Guid? EstablishmentId,
    string? TemporaryPassword);

/// <summary>US004: an administrator registers a professional linked to an establishment of the network.</summary>
public sealed class RegisterProfessionalCommandHandler(
    IUserAccountRepository accounts,
    IEstablishmentRepository establishments,
    ISecretHasher secretHasher,
    IIntegrationEventOutbox outbox,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RegisterProfessionalCommand, AccountCreatedResult>
{
    public async Task<AccountCreatedResult> HandleAsync(RegisterProfessionalCommand command, CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        var document = DocumentInput.Parse(command.DocumentType, command.DocumentNumber, errors);
        var email = errors.Capture(() => Email.Create(command.Email));
        if (!EnumName.TryParse<Profession>(command.Profession, out var profession))
        {
            errors.Add("profession", "Seleccione una profesión válida");
        }

        if (command.TemporaryPassword is not null)
        {
            PasswordPolicy.Validate(command.TemporaryPassword, "temporaryPassword", errors);
        }

        Establishment? establishment = null;
        if (command.EstablishmentId is not { } establishmentId || establishmentId == Guid.Empty)
        {
            errors.Add("establishmentId", "Seleccione el establecimiento");
        }
        else
        {
            establishment = await establishments.GetByIdAsync(new EstablishmentId(establishmentId), cancellationToken);
            if (establishment is null)
            {
                errors.Add("establishmentId", "El establecimiento no pertenece a la red");
            }
        }

        errors.ThrowIfAny();

        if (await accounts.ExistsByDocumentAsync(document!, cancellationToken))
        {
            throw new ConflictException(AccountMessages.DocumentAlreadyRegistered);
        }

        if (await accounts.ExistsByEmailAsync(email!, cancellationToken))
        {
            throw new ConflictException(AccountMessages.EmailAlreadyRegistered);
        }

        // Without a temporary password the account gets an unguessable one that nobody knows.
        var password = command.TemporaryPassword ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        var account = UserAccount.RegisterProfessional(
            document!,
            command.FirstNames,
            command.LastNames,
            email!,
            profession,
            establishment!.Id,
            secretHasher.Hash(password),
            timeProvider.GetUtcNow());

        accounts.Add(account);
        outbox.Enqueue(new ProfessionalRegisteredEvent(account.Id.Value, establishment.Id.Value));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AccountCreatedResult(account.Id.Value, null);
    }
}
