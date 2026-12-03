using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record ChangePasswordCommand(string CurrentPassword, string NewPassword) : ICommand<bool>;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from current password.");
    }
}

public class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, bool>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<ChangePasswordCommandHandler> _logger;

    public ChangePasswordCommandHandler(
        IIdentityDbContext dbContext,
        ICurrentUser currentUser,
        IPasswordHasher passwordHasher,
        ILogger<ChangePasswordCommandHandler> logger)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(ChangePasswordCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<bool>.Failure(Error.Unauthorized("UNAUTHENTICATED", "User is not authenticated."));
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUser.UserId.Value, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<bool>.Failure(Error.NotFound("USER_NOT_FOUND", "User not found."));
        }

        if (string.IsNullOrEmpty(user.PasswordHash) || !_passwordHasher.VerifyPassword(command.CurrentPassword, user.PasswordHash))
        {
            return Result<bool>.Failure(Error.Unauthorized("INVALID_CURRENT_PASSWORD", "Current password is incorrect."));
        }

        user.PasswordHash = _passwordHasher.HashPassword(command.NewPassword);
        user.MustChangePassword = false;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("User {UserId} updated their password", user.Id);

        return Result<bool>.Success(true);
    }
}
