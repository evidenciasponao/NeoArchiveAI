using System.Data;
using Microsoft.EntityFrameworkCore;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Infrastructure.Persistence.Contexts;
using Npgsql;

namespace NeoArchiveAI.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var result = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return result;
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            throw new ConflictException(
                "A concurrent user change prevented the operation. Please retry.");
        }
        catch (Exception exception) when (IsActiveAdministratorConstraintViolation(exception))
        {
            throw new ConflictException(
                "An active administrator already exists; the operation was rejected.");
        }
    }

    private static bool IsSerializationFailure(Exception exception)
    {
        if (exception is PostgresException postgresException &&
            postgresException.SqlState == "40001")
        {
            return true;
        }

        return exception.InnerException is not null &&
               IsSerializationFailure(exception.InnerException);
    }

    private static bool IsActiveAdministratorConstraintViolation(Exception exception)
    {
        if (exception is PostgresException postgresException &&
            postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
            postgresException.ConstraintName == "UX_Users_OneActiveAdmin")
        {
            return true;
        }

        return exception.InnerException is not null &&
               IsActiveAdministratorConstraintViolation(exception.InnerException);
    }
}
