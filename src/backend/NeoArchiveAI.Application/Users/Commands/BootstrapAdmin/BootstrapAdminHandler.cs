using NeoArchiveAI.Application.Abstractions.Hashing;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.Users.Commands.CreateUser;
using NeoArchiveAI.Domain.Entities;

namespace NeoArchiveAI.Application.Users.Commands.BootstrapAdmin;

public sealed class BootstrapAdminHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CreateUserValidator _validator;

    public BootstrapAdminHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        CreateUserValidator validator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task Handle(
        BootstrapAdminCommand command,
        CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(
            new CreateUserCommand(
                command.FirstName,
                command.LastName,
                command.Email,
                command.Password),
            cancellationToken);

        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            throw new ValidationException(errors);
        }

        var passwordHash = _passwordHasher.Hash(command.Password);

        await _unitOfWork.ExecuteInSerializableTransactionAsync(
            async transactionCancellationToken =>
            {
                if (await _userRepository.CountActiveAdministratorsAsync(
                        transactionCancellationToken) > 0)
                {
                    throw new ConflictException(
                        "An active administrator already exists; bootstrap is only available once.");
                }

                var administrator = User.CreateAdministrator(
                    command.FirstName,
                    command.LastName,
                    command.Email,
                    passwordHash);

                await _userRepository.AddAsync(administrator);
                await _unitOfWork.SaveChangesAsync(transactionCancellationToken);
                return true;
            },
            cancellationToken);
    }
}
