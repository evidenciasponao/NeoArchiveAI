using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Application.Users.Commands.PromoteUserToAdmin;

public sealed class PromoteUserToAdminHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly PromoteUserToAdminValidator _validator;

    public PromoteUserToAdminHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        PromoteUserToAdminValidator validator)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PromoteUserToAdminResult> Handle(
        PromoteUserToAdminCommand command,
        CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);

        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            throw new ValidationException(errors);
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();

        return await _unitOfWork.ExecuteInSerializableTransactionAsync(
            async transactionCancellationToken =>
            {
                var user = await _userRepository.GetByEmailAsync(normalizedEmail);

                if (user is null)
                {
                    throw new NotFoundException("No account was found for that email.");
                }

                if (user.Role == UserRole.Admin)
                {
                    return PromoteUserToAdminResult.AlreadyAdmin;
                }

                var administratorCount = await _userRepository
                    .CountActiveAdministratorsAsync(transactionCancellationToken);

                if (administratorCount > 0)
                {
                    throw new ConflictException(
                        "Another administrator already exists; promotion was rejected.");
                }

                user.PromoteToAdmin();

                await _userRepository.UpdateAsync(user);
                await _unitOfWork.SaveChangesAsync(transactionCancellationToken);

                return PromoteUserToAdminResult.Promoted;
            },
            cancellationToken);
    }
}
