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
        var results = await ProvisionOrResetStaffBatchAsync([request], cancellationToken).ConfigureAwait(false);
        return results[0];
    }

    public async Task<IReadOnlyList<Result<ProvisionStaffAccountResult>>> ProvisionOrResetStaffBatchAsync(
        IReadOnlyList<ProvisionStaffAccountRequest> requests,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        if (requests.Count == 0)
        {
            return [];
        }

        var emails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mobiles = new HashSet<string>(StringComparer.Ordinal);
        var tenantIds = new HashSet<Guid>();

        foreach (var req in requests)
        {
            if (req.TenantId != Guid.Empty) tenantIds.Add(req.TenantId);
            if (!string.IsNullOrWhiteSpace(req.Email)) emails.Add(req.Email.Trim().ToLowerInvariant());
            if (!string.IsNullOrWhiteSpace(req.Mobile)) mobiles.Add(req.Mobile.Trim());
        }

        var existingUsers = (emails.Count > 0 || mobiles.Count > 0)
            ? await _dbContext.Users
                .Where(u => (u.Email != null && emails.Contains(u.Email)) || mobiles.Contains(u.Mobile))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];

        var usersByEmail = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
        var usersByMobile = new Dictionary<string, User>(StringComparer.Ordinal);
        foreach (var u in existingUsers)
        {
            if (!string.IsNullOrWhiteSpace(u.Email)) usersByEmail.TryAdd(u.Email, u);
            if (!string.IsNullOrWhiteSpace(u.Mobile)) usersByMobile.TryAdd(u.Mobile, u);
        }

        var userIds = existingUsers.Select(u => u.Id).ToHashSet();
        var existingMemberships = (tenantIds.Count > 0 && userIds.Count > 0)
            ? await _dbContext.Memberships
                .Where(m => tenantIds.Contains(m.TenantId) && userIds.Contains(m.UserId))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];

        var membershipsByKey = new Dictionary<(Guid TenantId, Guid UserId), Membership>();
        foreach (var m in existingMemberships)
        {
            membershipsByKey.TryAdd((m.TenantId, m.UserId), m);
        }

        var needsOtherMembershipCheck = requests.Any(r => r.OverwriteExistingPassword);
        var otherActiveMemberships = (needsOtherMembershipCheck && userIds.Count > 0)
            ? (await _dbContext.Memberships
                .Where(m => userIds.Contains(m.UserId) && m.Status == MembershipStatus.Active)
                .Select(m => new { m.UserId, m.TenantId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .GroupBy(m => m.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TenantId).ToHashSet())
            : new Dictionary<Guid, HashSet<Guid>>();

        var results = new List<Result<ProvisionStaffAccountResult>>(requests.Count);
        var pendingHashes = new List<(User User, string Secret)>();
        var queuedUsers = new HashSet<User>();
        var now = DateTimeOffset.UtcNow;
        var hasChanges = false;

        foreach (var request in requests)
        {
            if (request.TenantId == Guid.Empty)
            {
                results.Add(Result<ProvisionStaffAccountResult>.Failure(Error.Validation("INVALID_TENANT", "Tenant ID is required.")));
                continue;
            }

            if (request.StaffId == Guid.Empty)
            {
                results.Add(Result<ProvisionStaffAccountResult>.Failure(Error.Validation("INVALID_STAFF", "Staff ID is required.")));
                continue;
            }

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var normalizedMobile = request.Mobile.Trim();
            if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(normalizedMobile))
            {
                results.Add(Result<ProvisionStaffAccountResult>.Failure(Error.Validation("INVALID_STAFF", "Staff email and mobile are required.")));
                continue;
            }

            var hasCustomPassword = !string.IsNullOrWhiteSpace(request.TemporaryPassword);
            var rawPassword = hasCustomPassword ? request.TemporaryPassword!.Trim() : GenerateTemporaryPassword();
            if (rawPassword.Length < 8)
            {
                results.Add(Result<ProvisionStaffAccountResult>.Failure(Error.Validation("WEAK_PASSWORD", "Temporary password must be at least 8 characters.")));
                continue;
            }

            if (!usersByEmail.TryGetValue(normalizedEmail, out var existingUser))
            {
                usersByMobile.TryGetValue(normalizedMobile, out existingUser);
            }

            if (existingUser is not null && existingUser.IsSuperAdmin)
            {
                results.Add(Result<ProvisionStaffAccountResult>.Failure(
                    Error.Conflict("SUPERADMIN_CONFLICT", "Cannot assign SuperAdmin account as school staff.")));
                continue;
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
                    PasswordHash = string.Empty,
                    IsSuperAdmin = false,
                    MustChangePassword = request.MustChangePassword,
                    PermissionVersion = 1,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _dbContext.Users.Add(user);
                usersByEmail[normalizedEmail] = user;
                usersByMobile[normalizedMobile] = user;
                pendingHashes.Add((user, rawPassword));
                queuedUsers.Add(user);
                returnedPassword = rawPassword;
                existingLinked = false;
            }
            else
            {
                user = existingUser;
                if (string.IsNullOrWhiteSpace(user.Email))
                {
                    user.Email = normalizedEmail;
                    usersByEmail.TryAdd(normalizedEmail, user);
                }

                var hasPassword = !string.IsNullOrWhiteSpace(user.PasswordHash) || queuedUsers.Contains(user);
                if (!hasPassword || request.OverwriteExistingPassword)
                {
                    if (request.OverwriteExistingPassword && hasPassword &&
                        otherActiveMemberships.TryGetValue(user.Id, out var activeTenants) &&
                        activeTenants.Any(t => t != request.TenantId))
                    {
                        results.Add(Result<ProvisionStaffAccountResult>.Failure(
                            Error.Conflict("CROSS_TENANT_PASSWORD_RESET_FORBIDDEN", "This user belongs to another school. Ask the user to reset their password themselves.")));
                        continue;
                    }

                    pendingHashes.Add((user, rawPassword));
                    queuedUsers.Add(user);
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

            if (!membershipsByKey.TryGetValue((request.TenantId, user.Id), out var membership))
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
                membershipsByKey[(request.TenantId, user.Id)] = membership;
            }
            else
            {
                if (membership.StaffId.HasValue &&
                    membership.StaffId.Value != request.StaffId &&
                    membership.Status == MembershipStatus.Active)
                {
                    results.Add(Result<ProvisionStaffAccountResult>.Failure(
                        Error.Conflict("DUPLICATE_TENANT_STAFF_USER", "This email or mobile is already assigned to another active staff member in this school.")));
                    continue;
                }

                membership.StaffId = request.StaffId;
                membership.Role = role;
                membership.Status = MembershipStatus.Active;
                membership.UpdatedAt = now;
            }

            hasChanges = true;
            results.Add(Result<ProvisionStaffAccountResult>.Success(new ProvisionStaffAccountResult(
                user.Id,
                membership.Id,
                user.Email ?? normalizedEmail,
                returnedPassword,
                user.MustChangePassword,
                existingLinked)));
        }

        if (hasChanges)
        {
            ApplyPendingHashes(pendingHashes, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return results;
    }

    public async Task<Result<ProvisionParentAccountResult>> ProvisionOrResetParentAsync(
        ProvisionParentAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var results = await ProvisionOrResetParentsBatchAsync([request], cancellationToken).ConfigureAwait(false);
        return results[0];
    }

    public async Task<IReadOnlyList<Result<ProvisionParentAccountResult>>> ProvisionOrResetParentsBatchAsync(
        IReadOnlyList<ProvisionParentAccountRequest> requests,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        if (requests.Count == 0)
        {
            return [];
        }

        var allMobileCandidates = new HashSet<string>(StringComparer.Ordinal);
        var tenantIds = new HashSet<Guid>();

        foreach (var req in requests)
        {
            if (req.TenantId != Guid.Empty) tenantIds.Add(req.TenantId);
            if (!string.IsNullOrWhiteSpace(req.Mobile))
            {
                foreach (var candidate in MobileNumberNormalizer.GetMatchCandidates(req.Mobile))
                {
                    allMobileCandidates.Add(candidate);
                }
            }
        }

        var existingUsers = allMobileCandidates.Count > 0
            ? await _dbContext.Users
                .Where(u => allMobileCandidates.Contains(u.Mobile))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];

        var usersByMobile = new Dictionary<string, User>(StringComparer.Ordinal);
        foreach (var u in existingUsers)
        {
            if (!string.IsNullOrWhiteSpace(u.Mobile))
            {
                usersByMobile.TryAdd(u.Mobile, u);
            }
        }

        var userIds = existingUsers.Select(u => u.Id).ToHashSet();
        var existingMemberships = (tenantIds.Count > 0 && userIds.Count > 0)
            ? await _dbContext.Memberships
                .Where(m => tenantIds.Contains(m.TenantId) && userIds.Contains(m.UserId))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];

        var membershipsByKey = new Dictionary<(Guid TenantId, Guid UserId), Membership>();
        foreach (var m in existingMemberships)
        {
            membershipsByKey.TryAdd((m.TenantId, m.UserId), m);
        }

        var needsOtherMembershipCheck = requests.Any(r => r.OverwriteExistingPin);
        var otherActiveMemberships = (needsOtherMembershipCheck && userIds.Count > 0)
            ? (await _dbContext.Memberships
                .Where(m => userIds.Contains(m.UserId) && m.Status == MembershipStatus.Active)
                .Select(m => new { m.UserId, m.TenantId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .GroupBy(m => m.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TenantId).ToHashSet())
            : new Dictionary<Guid, HashSet<Guid>>();

        var activeSessionsByKey = (needsOtherMembershipCheck && userIds.Count > 0 && tenantIds.Count > 0)
            ? (await _dbContext.DeviceSessions
                .Where(s => userIds.Contains(s.UserId) && tenantIds.Contains(s.TenantId) && !s.IsRevoked)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .GroupBy(s => (s.TenantId, s.UserId))
                .ToDictionary(g => g.Key, g => g.ToList())
            : new Dictionary<(Guid TenantId, Guid UserId), List<DeviceSession>>();

        var results = new List<Result<ProvisionParentAccountResult>>(requests.Count);
        var pendingHashes = new List<(User User, string Secret)>();
        var queuedUsers = new HashSet<User>();
        var now = DateTimeOffset.UtcNow;
        var hasChanges = false;

        foreach (var request in requests)
        {
            if (request.TenantId == Guid.Empty)
            {
                results.Add(Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_TENANT", "Tenant ID is required.")));
                continue;
            }

            if (request.GuardianId == Guid.Empty)
            {
                results.Add(Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_GUARDIAN", "Guardian ID is required.")));
                continue;
            }

            if (string.IsNullOrWhiteSpace(request.Mobile))
            {
                results.Add(Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_MOBILE", "Parent mobile number is required.")));
                continue;
            }

            var standardizedMobile = MobileNumberNormalizer.Standardize(request.Mobile);
            var mobileCandidates = MobileNumberNormalizer.GetMatchCandidates(request.Mobile);
            var normalizedEmail = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();

            var hasCustomPin = !string.IsNullOrWhiteSpace(request.TemporaryPin);
            var rawPin = hasCustomPin ? request.TemporaryPin!.Trim() : GenerateSixDigitPin();
            if (rawPin.Length != 6 || !rawPin.All(char.IsDigit))
            {
                results.Add(Result<ProvisionParentAccountResult>.Failure(Error.Validation("INVALID_PIN", "Parent PIN must be exactly 6 digits.")));
                continue;
            }

            User? existingUser = null;
            foreach (var candidate in mobileCandidates)
            {
                if (usersByMobile.TryGetValue(candidate, out existingUser))
                {
                    break;
                }
            }

            if (existingUser is not null && existingUser.IsSuperAdmin)
            {
                results.Add(Result<ProvisionParentAccountResult>.Failure(
                    Error.Conflict("SUPERADMIN_CONFLICT", "Cannot assign SuperAdmin account as a school parent.")));
                continue;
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
                    PasswordHash = string.Empty,
                    IsSuperAdmin = false,
                    MustChangePassword = request.MustChangePassword,
                    PermissionVersion = 1,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _dbContext.Users.Add(user);
                usersByMobile[standardizedMobile] = user;
                pendingHashes.Add((user, rawPin));
                queuedUsers.Add(user);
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

                var hasPassword = !string.IsNullOrWhiteSpace(user.PasswordHash) || queuedUsers.Contains(user);
                if (!hasPassword || request.OverwriteExistingPin)
                {
                    if (request.OverwriteExistingPin && hasPassword &&
                        otherActiveMemberships.TryGetValue(user.Id, out var activeTenants) &&
                        activeTenants.Any(t => t != request.TenantId))
                    {
                        results.Add(Result<ProvisionParentAccountResult>.Failure(
                            Error.Conflict("CROSS_TENANT_PIN_RESET_FORBIDDEN", "This parent belongs to another school. Contact the school administrator to reset the PIN.")));
                        continue;
                    }

                    pendingHashes.Add((user, rawPin));
                    queuedUsers.Add(user);
                    user.MustChangePassword = request.MustChangePassword;
                    user.ResetFailedLogins();
                    if (request.OverwriteExistingPin &&
                        activeSessionsByKey.TryGetValue((request.TenantId, user.Id), out var activeSessions))
                    {
                        foreach (var session in activeSessions)
                        {
                            session.Revoke();
                        }
                    }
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

            if (!membershipsByKey.TryGetValue((request.TenantId, user.Id), out var membership))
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
                membershipsByKey[(request.TenantId, user.Id)] = membership;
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

            hasChanges = true;
            results.Add(Result<ProvisionParentAccountResult>.Success(new ProvisionParentAccountResult(
                user.Id,
                membership.Id,
                user.Mobile,
                returnedPin,
                user.MustChangePassword,
                existingLinked)));
        }

        if (hasChanges)
        {
            ApplyPendingHashes(pendingHashes, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return results;
    }

    private void ApplyPendingHashes(List<(User User, string Secret)> pendingHashes, CancellationToken cancellationToken)
    {
        if (pendingHashes.Count == 0)
        {
            return;
        }

        if (pendingHashes.Count == 1)
        {
            pendingHashes[0].User.PasswordHash = _passwordHasher.HashPassword(pendingHashes[0].Secret);
            return;
        }

        var hashes = new string[pendingHashes.Count];
        Parallel.For(0, pendingHashes.Count, new ParallelOptions { CancellationToken = cancellationToken }, i =>
        {
            hashes[i] = _passwordHasher.HashPassword(pendingHashes[i].Secret);
        });

        for (var i = 0; i < pendingHashes.Count; i++)
        {
            pendingHashes[i].User.PasswordHash = hashes[i];
        }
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

    public async Task<Result<bool>> SyncStaffIdentityAsync(
        Guid tenantId,
        Guid staffId,
        string newEmail,
        string newMobile,
        string newRole,
        CancellationToken cancellationToken = default)
    {
        var memberships = await _dbContext.Memberships
            .Where(m => m.TenantId == tenantId && m.StaffId == staffId && m.Status != MembershipStatus.Suspended)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (memberships.Count == 0)
        {
            return Result<bool>.Success(true);
        }

        var normalizedEmail = newEmail.Trim().ToLowerInvariant();
        var normalizedMobile = newMobile.Trim();
        var trimmedRole = string.IsNullOrWhiteSpace(newRole) ? MembershipRoles.Teacher : newRole.Trim();
        var now = DateTimeOffset.UtcNow;

        var primaryUserId = memberships[0].UserId;
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == primaryUserId, cancellationToken)
            .ConfigureAwait(false);

        if (user is not null)
        {
            if (!string.Equals(user.Mobile, normalizedMobile, StringComparison.Ordinal))
            {
                var mobileTaken = await _dbContext.Users
                    .AnyAsync(u => u.Id != user.Id && u.Mobile == normalizedMobile, cancellationToken)
                    .ConfigureAwait(false);
                if (mobileTaken)
                {
                    return Result<bool>.Failure(Error.Conflict(
                        "IDENTITY_MOBILE_IN_USE",
                        $"Mobile '{normalizedMobile}' is already linked to another login account."));
                }
                user.Mobile = normalizedMobile;
            }

            if (!string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
            {
                var emailTaken = await _dbContext.Users
                    .AnyAsync(u => u.Id != user.Id && u.Email == normalizedEmail, cancellationToken)
                    .ConfigureAwait(false);
                if (emailTaken)
                {
                    return Result<bool>.Failure(Error.Conflict(
                        "IDENTITY_EMAIL_IN_USE",
                        $"Email '{normalizedEmail}' is already linked to another login account."));
                }
                user.Email = normalizedEmail;
            }

            if (memberships.Any(m => !string.Equals(m.Role, trimmedRole, StringComparison.OrdinalIgnoreCase)))
            {
                user.BumpPermissionVersion();
            }

            user.UpdatedAt = now;
        }

        foreach (var membership in memberships)
        {
            membership.Role = trimmedRole;
            membership.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result<bool>.Success(true);
    }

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
