using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.Identity.Domain.Entities;
using School.SharedKernel.Primitives;

namespace School.Identity.Infrastructure.Services;

public sealed class UserProvisioningService : IUserProvisioningService
{
    private readonly IIdentityDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public UserProvisioningService(IIdentityDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<ProvisionedPrincipalDto>> ProvisionSchoolPrincipalAsync(
        Guid tenantId,
        string email,
        string mobile,
        string? temporaryPassword = null,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<ProvisionedPrincipalDto>.Failure(Error.Validation("INVALID_TENANT", "Tenant ID is required."));
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var normalizedMobile = mobile.Trim();

        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(normalizedMobile))
        {
            return Result<ProvisionedPrincipalDto>.Failure(Error.Validation("INVALID_PRINCIPAL", "Principal email and mobile are required."));
        }

        var rawPassword = string.IsNullOrWhiteSpace(temporaryPassword)
            ? GenerateTemporaryPassword()
            : temporaryPassword.Trim();

        if (rawPassword.Length < 8)
        {
            return Result<ProvisionedPrincipalDto>.Failure(Error.Validation("WEAK_PASSWORD", "Temporary password must be at least 8 characters."));
        }

        var now = DateTimeOffset.UtcNow;

        var existingUser = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail || u.Mobile == normalizedMobile, cancellationToken)
            .ConfigureAwait(false);

        if (existingUser is not null && existingUser.IsSuperAdmin)
        {
            return Result<ProvisionedPrincipalDto>.Failure(
                Error.Conflict("SUPERADMIN_CONFLICT", "Cannot assign SuperAdmin account as a school Principal."));
        }

        User user;
        if (existingUser is null)
        {
            user = new User
            {
                Id = Guid.CreateVersion7(),
                Email = normalizedEmail,
                Mobile = normalizedMobile,
                PasswordHash = _passwordHasher.HashPassword(rawPassword),
                IsSuperAdmin = false,
                MustChangePassword = true,
                PermissionVersion = 1,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Users.Add(user);
        }
        else
        {
            user = existingUser;
            if (string.IsNullOrWhiteSpace(user.Email))
            {
                user.Email = normalizedEmail;
            }
            if (string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                user.PasswordHash = _passwordHasher.HashPassword(rawPassword);
                user.MustChangePassword = true;
            }
            user.UpdatedAt = now;
        }

        var existingMembership = await _dbContext.Memberships
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.TenantId == tenantId, cancellationToken)
            .ConfigureAwait(false);

        Membership membership;
        if (existingMembership is null)
        {
            membership = new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                TenantId = tenantId,
                Role = MembershipRoles.Principal,
                Status = MembershipStatus.Active,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Memberships.Add(membership);
        }
        else
        {
            membership = existingMembership;
            membership.Role = MembershipRoles.Principal;
            membership.Status = MembershipStatus.Active;
            membership.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ProvisionedPrincipalDto>.Success(new ProvisionedPrincipalDto(
            user.Id,
            membership.Id,
            normalizedEmail,
            normalizedMobile,
            rawPassword));
    }

    public async Task<Result<ProvisionedPrincipalDto>> ResetSchoolPrincipalPasswordAsync(
        Guid tenantId,
        string? temporaryPassword = null,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<ProvisionedPrincipalDto>.Failure(Error.Validation("INVALID_TENANT", "Tenant ID is required."));
        }

        var rawPassword = string.IsNullOrWhiteSpace(temporaryPassword)
            ? GenerateTemporaryPassword()
            : temporaryPassword.Trim();

        if (rawPassword.Length < 8)
        {
            return Result<ProvisionedPrincipalDto>.Failure(Error.Validation("WEAK_PASSWORD", "Temporary password must be at least 8 characters."));
        }

        var membership = await _dbContext.Memberships
            .Where(m => m.TenantId == tenantId && m.Status == MembershipStatus.Active &&
                        (m.Role == MembershipRoles.Principal || m.Role == MembershipRoles.SchoolAdmin))
            .OrderByDescending(m => m.Role == MembershipRoles.Principal)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (membership is null)
        {
            return Result<ProvisionedPrincipalDto>.Failure(
                Error.NotFound("PRINCIPAL_NOT_FOUND", "No active Principal or SchoolAdmin found for this school."));
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == membership.UserId, cancellationToken)
            .ConfigureAwait(false);

        if (user is null || user.IsSuperAdmin)
        {
            return Result<ProvisionedPrincipalDto>.Failure(
                Error.NotFound("PRINCIPAL_NOT_FOUND", "Principal user account not found."));
        }

        user.PasswordHash = _passwordHasher.HashPassword(rawPassword);
        user.MustChangePassword = true;
        user.ResetFailedLogins();
        user.BumpPermissionVersion();

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ProvisionedPrincipalDto>.Success(new ProvisionedPrincipalDto(
            user.Id,
            membership.Id,
            user.Email ?? string.Empty,
            user.Mobile,
            rawPassword));
    }

    public async Task<Result<ProvisionStaffAccountResult>> ProvisionOrResetStaffAsync(
        ProvisionStaffAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.TenantId == Guid.Empty)
        {
            return Result<ProvisionStaffAccountResult>.Failure(Error.Validation("INVALID_TENANT", "Tenant ID is required."));
        }

        if (request.StaffId == Guid.Empty)
        {
            return Result<ProvisionStaffAccountResult>.Failure(Error.Validation("INVALID_STAFF", "Staff ID is required."));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedMobile = request.Mobile.Trim();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(normalizedMobile))
        {
            return Result<ProvisionStaffAccountResult>.Failure(Error.Validation("INVALID_STAFF", "Staff email and mobile are required."));
        }

        var hasCustomPassword = !string.IsNullOrWhiteSpace(request.TemporaryPassword);
        var rawPassword = hasCustomPassword ? request.TemporaryPassword!.Trim() : GenerateTemporaryPassword();
        if (rawPassword.Length < 8)
        {
            return Result<ProvisionStaffAccountResult>.Failure(Error.Validation("WEAK_PASSWORD", "Temporary password must be at least 8 characters."));
        }

        var now = DateTimeOffset.UtcNow;
        var existingUser = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail || u.Mobile == normalizedMobile, cancellationToken)
            .ConfigureAwait(false);

        if (existingUser is not null && existingUser.IsSuperAdmin)
        {
            return Result<ProvisionStaffAccountResult>.Failure(
                Error.Conflict("SUPERADMIN_CONFLICT", "Cannot assign SuperAdmin account as school staff."));
        }

        var role = string.IsNullOrWhiteSpace(request.Role) ? MembershipRoles.Teacher : request.Role.Trim();
        User user;
        string? returnedPassword;
        bool existingLinked;

        if (existingUser is null)
        {
            user = new User
            {
                Id = Guid.CreateVersion7(),
                Email = normalizedEmail,
                Mobile = normalizedMobile,
                PasswordHash = _passwordHasher.HashPassword(rawPassword),
                IsSuperAdmin = false,
                MustChangePassword = request.MustChangePassword,
                PermissionVersion = 1,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Users.Add(user);
            returnedPassword = rawPassword;
            existingLinked = false;
        }
        else
        {
            user = existingUser;
            if (string.IsNullOrWhiteSpace(user.Email))
            {
                user.Email = normalizedEmail;
            }

            if (string.IsNullOrWhiteSpace(user.PasswordHash) || request.OverwriteExistingPassword)
            {
                if (request.OverwriteExistingPassword && !string.IsNullOrWhiteSpace(user.PasswordHash) &&
                    await HasOtherActiveSchoolMembershipAsync(user.Id, request.TenantId, cancellationToken).ConfigureAwait(false))
                {
                    return Result<ProvisionStaffAccountResult>.Failure(
                        Error.Conflict("CROSS_TENANT_PASSWORD_RESET_FORBIDDEN", "This user belongs to another school. Ask the user to reset their password themselves."));
                }

                user.PasswordHash = _passwordHasher.HashPassword(rawPassword);
                user.MustChangePassword = request.MustChangePassword;
                user.ResetFailedLogins();
                returnedPassword = rawPassword;
                existingLinked = false;
            }
            else
            {
                returnedPassword = null;
                existingLinked = true;
            }
            user.UpdatedAt = now;
        }

        var membership = await _dbContext.Memberships
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.TenantId == request.TenantId, cancellationToken)
            .ConfigureAwait(false);

        if (membership is null)
        {
            membership = new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                TenantId = request.TenantId,
                StaffId = request.StaffId,
                Role = role,
                Status = MembershipStatus.Active,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Memberships.Add(membership);
        }
        else
        {
            if (membership.StaffId.HasValue &&
                membership.StaffId.Value != request.StaffId &&
                membership.Status == MembershipStatus.Active)
            {
                return Result<ProvisionStaffAccountResult>.Failure(
                    Error.Conflict("DUPLICATE_TENANT_STAFF_USER", "This email or mobile is already assigned to another active staff member in this school."));
            }

            membership.StaffId = request.StaffId;
            membership.Role = role;
            membership.Status = MembershipStatus.Active;
            membership.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ProvisionStaffAccountResult>.Success(new ProvisionStaffAccountResult(
            user.Id,
            membership.Id,
            user.Email ?? normalizedEmail,
            returnedPassword,
            user.MustChangePassword,
            existingLinked));
    }

    public async Task<Result<ProvisionParentAccountResult>> ProvisionOrResetParentAsync(
        ProvisionParentAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.TenantId == Guid.Empty)
        {
            return Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_TENANT", "Tenant ID is required."));
        }

        if (request.GuardianId == Guid.Empty)
        {
            return Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_GUARDIAN", "Guardian ID is required."));
        }

        if (string.IsNullOrWhiteSpace(request.Mobile))
        {
            return Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_MOBILE", "Parent mobile number is required."));
        }

        var standardizedMobile = MobileNumberNormalizer.Standardize(request.Mobile);
        var mobileCandidates = MobileNumberNormalizer.GetMatchCandidates(request.Mobile);
        var normalizedEmail = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();

        var hasCustomPin = !string.IsNullOrWhiteSpace(request.TemporaryPin);
        var rawPin = hasCustomPin ? request.TemporaryPin!.Trim() : GenerateSixDigitPin();
        if (rawPin.Length != 6 || !rawPin.All(char.IsDigit))
        {
            return Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_PIN", "Parent PIN must be exactly 6 digits."));
        }

        var now = DateTimeOffset.UtcNow;
        var existingUser = await _dbContext.Users
            .FirstOrDefaultAsync(u => mobileCandidates.Contains(u.Mobile), cancellationToken)
            .ConfigureAwait(false);

        if (existingUser is not null && existingUser.IsSuperAdmin)
        {
            return Result<ProvisionParentAccountResult>.Failure(
                Error.Conflict("SUPERADMIN_CONFLICT", "Cannot assign SuperAdmin account as a school parent."));
        }

        User user;
        string? returnedPin;
        bool existingLinked;

        if (existingUser is null)
        {
            user = new User
            {
                Id = Guid.CreateVersion7(),
                Mobile = standardizedMobile,
                Email = normalizedEmail,
                PasswordHash = _passwordHasher.HashPassword(rawPin),
                IsSuperAdmin = false,
                MustChangePassword = request.MustChangePassword,
                PermissionVersion = 1,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Users.Add(user);
            returnedPin = rawPin;
            existingLinked = false;
        }
        else
        {
            user = existingUser;
            if (string.IsNullOrWhiteSpace(user.Email) && normalizedEmail is not null)
            {
                user.Email = normalizedEmail;
            }

            if (string.IsNullOrWhiteSpace(user.PasswordHash) || request.OverwriteExistingPin)
            {
                if (request.OverwriteExistingPin && !string.IsNullOrWhiteSpace(user.PasswordHash) &&
                    await HasOtherActiveSchoolMembershipAsync(user.Id, request.TenantId, cancellationToken).ConfigureAwait(false))
                {
                    return Result<ProvisionParentAccountResult>.Failure(
                        Error.Conflict("CROSS_TENANT_PIN_RESET_FORBIDDEN", "This parent belongs to another school. Contact the school administrator to reset the PIN."));
                }

                user.PasswordHash = _passwordHasher.HashPassword(rawPin);
                user.MustChangePassword = request.MustChangePassword;
                user.ResetFailedLogins();
                returnedPin = rawPin;
                existingLinked = false;
            }
            else
            {
                returnedPin = null;
                existingLinked = true;
            }

            user.UpdatedAt = now;
        }

        var membership = await _dbContext.Memberships
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.TenantId == request.TenantId, cancellationToken)
            .ConfigureAwait(false);

        if (membership is null)
        {
            membership = new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                TenantId = request.TenantId,
                GuardianId = request.GuardianId,
                Role = MembershipRoles.Parent,
                Status = MembershipStatus.Active,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Memberships.Add(membership);
        }
        else
        {
            membership.GuardianId ??= request.GuardianId;
            if (membership.Role == MembershipRoles.Parent)
            {
                membership.Status = MembershipStatus.Active;
            }
            membership.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ProvisionParentAccountResult>.Success(new ProvisionParentAccountResult(
            user.Id,
            membership.Id,
            user.Mobile,
            returnedPin,
            user.MustChangePassword,
            existingLinked));
    }

    public async Task SuspendStaffMembershipAsync(
        Guid tenantId,
        Guid staffId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty || staffId == Guid.Empty) return;

        var memberships = await _dbContext.Memberships
            .Where(m => m.TenantId == tenantId && m.StaffId == staffId && m.Status == MembershipStatus.Active)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (memberships.Count == 0) return;

        var now = DateTimeOffset.UtcNow;
        foreach (var m in memberships)
        {
            m.Status = MembershipStatus.Suspended;
            m.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task<bool> HasOtherActiveSchoolMembershipAsync(Guid userId, Guid currentTenantId, CancellationToken cancellationToken)
        => _dbContext.Memberships.AnyAsync(
            m => m.UserId == userId && m.TenantId != currentTenantId && m.Status == MembershipStatus.Active,
            cancellationToken);

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "@#$%&*";
        const string all = upper + lower + digits + symbols;

        Span<char> chars = stackalloc char[12];
        chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];

        for (var i = 4; i < chars.Length; i++)
        {
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }

        RandomNumberGenerator.Shuffle(chars);
        return new string(chars);
    }

    private static string GenerateSixDigitPin() =>
        RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
}
