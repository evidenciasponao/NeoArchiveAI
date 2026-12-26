using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Application.Users.Commands.DeleteUser;

public sealed class DeleteUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteUserHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeleteUserResponse> Handle(
        DeleteUserCommand command,
        CancellationToken cancellationToken)
    {
        return await _unitOfWork.ExecuteInSerializableTransactionAsync(
            async transactionCancellationToken =>
            {
                var user = await _userRepository.GetByIdAsync(command.Id);

                if (user is null)
                {
                    throw new NotFoundException(
                        $"The user with id '{command.Id}' was not found.");
                }

                if (user.Id == command.ActorId)
                {
                    throw new ConflictException(
                        "You cannot delete your own account.");
                }

                if (user.Role == UserRole.Admin)
                {
                    var administratorCount = await _userRepository
                        .CountActiveAdministratorsAsync(transactionCancellationToken);

                    if (administratorCount <= 1)
                    {
                        throw new ConflictException(
                            "The last active administrator cannot be deleted.");
                    }
                }

                user.Delete();

                await _userRepository.UpdateAsync(user);
                await _unitOfWork.SaveChangesAsync(transactionCancellationToken);

                return new DeleteUserResponse();
            },
            cancellationToken);
    }
}
