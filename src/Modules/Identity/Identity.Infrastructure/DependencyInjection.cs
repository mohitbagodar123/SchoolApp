using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using School.Identity.Application.Commands;
using School.Identity.Application.Common;
using School.Identity.Application.Queries;
using School.Identity.Contracts;
using School.Identity.Contracts.DTOs;
using School.Identity.Infrastructure.Persistence;
using School.Identity.Infrastructure.Services;
using School.SharedKernel.CQRS;

namespace School.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // DbContext
        var connectionString = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<IdentityDbContext>(options =>
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsHistoryTable("__ef_migrations", "identity");
                }));
        }

        services.AddScoped<IIdentityDbContext>(sp => sp.GetRequiredService<IdentityDbContext>());

        // Services
        services.AddHttpContextAccessor();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<IPermissionChecker>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IUserProvisioningService, UserProvisioningService>();
        services.AddScoped<IDeviceTokenRegistry, DeviceTokenRegistry>();
        services.AddSingleton<IOtpSmsSender, TwilioOtpSmsSender>();

        // Validators
        services.AddScoped<IValidator<RequestOtpCommand>, RequestOtpCommandValidator>();
        services.AddScoped<IValidator<VerifyOtpCommand>, VerifyOtpCommandValidator>();
        services.AddScoped<IValidator<StaffLoginCommand>, StaffLoginCommandValidator>();
        services.AddScoped<IValidator<VerifySuperAdminMfaCommand>, VerifySuperAdminMfaCommandValidator>();
        services.AddScoped<IValidator<ChangePasswordCommand>, ChangePasswordCommandValidator>();
        services.AddScoped<IValidator<RefreshTokenCommand>, RefreshTokenCommandValidator>();
        services.AddScoped<IValidator<SwitchSchoolCommand>, SwitchSchoolCommandValidator>();

        // Command Handlers
        services.AddScoped<ICommandHandler<RequestOtpCommand, RequestOtpResult>, RequestOtpCommandHandler>();
        services.AddScoped<ICommandHandler<VerifyOtpCommand, TokenResponse>, VerifyOtpCommandHandler>();
        services.AddScoped<ICommandHandler<StaffLoginCommand, TokenResponse>, StaffLoginCommandHandler>();
        services.AddScoped<ICommandHandler<VerifySuperAdminMfaCommand, TokenResponse>, VerifySuperAdminMfaCommandHandler>();
        services.AddScoped<ICommandHandler<ChangePasswordCommand, bool>, ChangePasswordCommandHandler>();
        services.AddScoped<ICommandHandler<RefreshTokenCommand, TokenResponse>, RefreshTokenCommandHandler>();
        services.AddScoped<ICommandHandler<SwitchSchoolCommand, TokenResponse>, SwitchSchoolCommandHandler>();
        services.AddScoped<ICommandHandler<RevokeDeviceCommand, bool>, RevokeDeviceCommandHandler>();

        // Query Handlers
        services.AddScoped<IQueryHandler<GetMeQuery, UserProfileDto>, GetMeQueryHandler>();
        services.AddScoped<IQueryHandler<GetMembershipsQuery, List<MembershipDto>>, GetMembershipsQueryHandler>();
        services.AddScoped<IQueryHandler<GetDevicesQuery, List<DeviceSessionDto>>, GetDevicesQueryHandler>();

        return services;
    }
}
