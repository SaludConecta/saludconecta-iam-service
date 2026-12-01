using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Common;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Profile;

/// <summary>
/// Partial update: <see cref="Email"/> null keeps the current e-mail; the phone changes only when
/// <see cref="PhoneSpecified"/> is true (an explicit null clears it).
/// </summary>
public sealed record UpdateContactCommand(AccountId AccountId, string? Email, bool PhoneSpecified, string? Phone);

/// <summary>US006: updates e-mail and/or phone. An e-mail owned by another account is rejected and nothing changes.</summary>
public sealed class UpdateContactCommandHandler(
    IUserAccountRepository accounts,
    IEstablishmentRepository establishments,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateContactCommand, ProfileView>
{
    public async Task<ProfileView> HandleAsync(UpdateContactCommand command, CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        if (command.Email is null && !command.PhoneSpecified)
        {
            errors.Add("email", "Indique el correo o el celular a actualizar");
        }

        var email = command.Email is null ? null : errors.Capture(() => Email.Create(command.Email));
        errors.ThrowIfAny();

        var account = await ProfileAssembler.GetOwnAccountAsync(accounts, command.AccountId, cancellationToken);
        var now = timeProvider.GetUtcNow();

        if (email is not null && email != account.Email)
        {
            if (await accounts.ExistsByEmailAsync(email, cancellationToken))
            {
                throw new ConflictException("El correo ya pertenece a otra cuenta.");
            }

            account.ChangeEmail(email, now);
        }

        if (command.PhoneSpecified)
        {
            account.ChangePhone(command.Phone, now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ProfileAssembler.ToViewAsync(account, establishments, cancellationToken);
    }
}
