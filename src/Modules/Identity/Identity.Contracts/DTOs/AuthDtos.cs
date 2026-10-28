namespace School.Identity.Contracts.DTOs;

public record TokenResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    string TokenType = "Bearer");

public record UserProfileDto(
    Guid Id,
    string Mobile,
    string? Email,
    string Role,
    Guid TenantId,
    Guid MembershipId,
    bool IsSuperAdmin);

public record MembershipDto(
    Guid MembershipId,
    Guid TenantId,
    string Role,
    string Status,
    Guid? StaffId,
    Guid? StudentId,
    Guid? GuardianId);

public record DeviceSessionDto(
    Guid SessionId,
    string DeviceName,
    string Platform,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool IsCurrent);
