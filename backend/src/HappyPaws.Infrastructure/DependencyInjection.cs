using HappyPaws.Application.Access;
using HappyPaws.Application.Appointments;
using HappyPaws.Application.Articles;
using HappyPaws.Application.Auditing;
using HappyPaws.Application.Clinics;
using HappyPaws.Application.Common.Abstractions;
using HappyPaws.Application.Common.Authorization;
using HappyPaws.Application.Customers;
using HappyPaws.Application.Identity;
using HappyPaws.Application.Patients;
using HappyPaws.Application.Queueing;
using HappyPaws.Application.Queueing.Displays;
using HappyPaws.Application.Scheduling;
using HappyPaws.Application.ServiceCatalog;
using HappyPaws.Application.Staff;
using HappyPaws.Infrastructure.Auditing;
using HappyPaws.Infrastructure.Common;
using HappyPaws.Infrastructure.Identity;
using HappyPaws.Infrastructure.Jobs;
using HappyPaws.Infrastructure.Realtime;
using HappyPaws.Infrastructure.Persistence;
using HappyPaws.Infrastructure.Persistence.Idempotency;
using HappyPaws.Infrastructure.Persistence.Interceptors;
using HappyPaws.Infrastructure.Persistence.Repositories.Access;
using HappyPaws.Infrastructure.Persistence.Repositories.Appointments;
using HappyPaws.Infrastructure.Persistence.Repositories.Articles;
using HappyPaws.Infrastructure.Persistence.Repositories.Scheduling;
using HappyPaws.Infrastructure.Persistence.Repositories.Auditing;
using HappyPaws.Infrastructure.Persistence.Repositories.Clinics;
using HappyPaws.Infrastructure.Persistence.Repositories.Customers;
using HappyPaws.Infrastructure.Persistence.Repositories.Identity;
using HappyPaws.Infrastructure.Persistence.Repositories.Patients;
using HappyPaws.Infrastructure.Persistence.Repositories.Queueing;
using HappyPaws.Infrastructure.Persistence.Repositories.ServiceCatalog;
using HappyPaws.Infrastructure.Persistence.Repositories.Staff;
using HappyPaws.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.Infrastructure;

/// <summary>
/// Composition root for the Infrastructure layer.
/// The API project calls this once; it never news up a <c>DbContext</c> or an external client
/// itself.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ClinicOptions>()
            .Bind(configuration.GetSection(ClinicOptions.SectionName))
            .ValidateOnStart();

        // Validated at startup, not on first login: a missing or short signing key must stop the
        // process, never silently produce forgeable tokens.
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        services.AddScoped<TimestampInterceptor>();

        services.AddDbContext<HappyPawsDbContext>((provider, options) =>
        {
            options
                .UseNpgsql(
                    configuration.GetConnectionString("Postgres"),
                    npgsql => npgsql
                        .MigrationsAssembly(typeof(HappyPawsDbContext).Assembly.FullName)
                        .MigrationsHistoryTable("__migrations")
                        .EnableRetryOnFailure())
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(provider.GetRequiredService<TimestampInterceptor>());
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
        services.AddScoped<IDatabaseMigrator, DatabaseMigrator>();

        // ---- Auditing ----
        // Registered before the modules that use it: every module writes through this port, and it
        // is the one dependency whose absence would be silent.
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IAuditEntryRepository, AuditEntryRepository>();

        // ---- Identity module ----
        services.AddScoped<IIdentityRepository, IdentityRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITwoFactorService, TotpService>();

        // Customer sign-in for guest booking. The demo has no SMS or email adapter: one-time codes
        // and reset links go to the log (Auth:SignIn:LogUndeliveredSecrets, development only).
        services.AddScoped<ICustomerSignInRepository, CustomerSignInRepository>();
        services.AddSingleton(new OtpSettings(configuration.GetValue("RateLimits:OtpPerPhonePer10Minutes", 3)));
        services.AddOptions<SignInDeliveryOptions>().Bind(configuration.GetSection(SignInDeliveryOptions.SectionName));
        services.AddSingleton<IOtpSender, LoggingOtpSender>();
        services.AddSingleton<IPasswordResetSender, LoggingPasswordResetSender>();

        // ---- Booking and Appointment module ----
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<ISlotHoldRepository, SlotHoldRepository>();
        services.AddScoped<IBookingCatalog, BookingCatalog>();

        // ---- Queue module ----
        services.AddScoped<IQueueTicketRepository, QueueTicketRepository>();
        services.AddScoped<IQueueNumberGenerator, QueueNumberGenerator>();
        services.AddScoped<IQueueDisplayRepository, QueueDisplayRepository>();

        // Singleton: the broker *is* the subscriber list, so a scoped one would hand every request
        // its own empty set of listeners and nothing would ever be delivered.
        services.AddSingleton<QueueEventBroker>();
        services.AddSingleton<IQueueEventStream>(provider => provider.GetRequiredService<QueueEventBroker>());

        // ---- Customers ----
        services.AddScoped<ICustomerRepository, CustomerRepository>();

        // ---- Patients ----
        services.AddScoped<IPetRepository, PetRepository>();
        services.AddScoped<IPetOwnershipRepository, PetOwnershipRepository>();
        services.AddScoped<IPetAccessPolicy, PetAccessPolicy>();
        services.AddScoped<IPetAllergyRepository, PetAllergyRepository>();
        services.AddScoped<IHospitalNumberGenerator, HospitalNumberGenerator>();

        // ---- Clinic setup ----
        services.AddScoped<IClinicSettingsStore, ClinicSettingsStore>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IHolidayRepository, HolidayRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();

        // ---- Staff and permissions ----
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();

        // ---- Service catalogue ----
        services.AddScoped<IServiceRepository, ServiceRepository>();

        // ---- Articles and schedules ----
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();

        // ---- Background scheduler ----
        // Clears expired booking holds and idempotency keys. See Jobs/JobsRegistration.
        services.AddBackgroundJobs(configuration);

        // ---- Object storage ----
        // Local disk with signed URLs, standing in for S3 and its kin; see LocalFileStorage.
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        return services;
    }
}
