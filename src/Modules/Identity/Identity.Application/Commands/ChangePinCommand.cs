using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record ChangePinCommand(string CurrentPin, string NewPin) : ICommand<bool>;

public class ChangePinCommandValidator : AbstractValidator<ChangePinCommand>
{
    public ChangePinCommandValidator()
    {
        RuleFor(x => x.CurrentPin).NotEmpty().Matches(@"^\d{6}$").WithMessage("Current PIN must be 6 digits.");
        RuleFor(x => x.NewPin)
            .NotEmpty()
            .Matches(@"^\d{6}$")
            .WithMessage("New PIN must be 6 digits.")
            .NotEqual(x => x.CurrentPin)
            .WithMessage("New PIN must be different from current PIN.");
    }
}

/// <summary>
/// Allows an authenticated parent/user to update their 6-digit login PIN and clear forced-rotation state.
/// </summary>
public class ChangePinCommandHandler : ICommandHandler<ChangePinCommand, bool>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<ChangePinCommandHandler> _logger;

    public ChangePinCommandHandler(
        IIdentityDbContext dbContext,
        ICurrentUser currentUser,
        IPasswordHasher passwordHasher,
        ILogger<ChangePinCommandHandler> logger)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(ChangePinCommand command, CancellationToken cancellationToken = default)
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

        if (string.IsNullOrEmpty(user.PasswordHash) || !_passwordHasher.VerifyPassword(command.CurrentPin, user.PasswordHash))
        {
            return Result<bool>.Failure(Error.Unauthorized("INVALID_CURRENT_PIN", "Current PIN is incorrect."));
        }

        user.PasswordHash = _passwordHasher.HashPassword(command.NewPin);
        user.MustChangePassword = false;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("User {UserId} updated their login PIN", user.Id);

        return Result<bool>.Success(true);
    }
}
