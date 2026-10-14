using System.Reflection;
using FluentValidation;
using HappyPaws.Application.Access;
using HappyPaws.Application.Articles;
using HappyPaws.Application.Appointments;
using HappyPaws.Application.Auditing;
using HappyPaws.Application.Clinics;
using HappyPaws.Application.Common.Authorization;
using HappyPaws.Application.Common.Storage;
using HappyPaws.Application.Common.Validation;
using HappyPaws.Application.Customers;
using HappyPaws.Application.Demo;
using HappyPaws.Application.Identity;
using HappyPaws.Application.Patients;
using HappyPaws.Application.Queueing;
using HappyPaws.Application.Scheduling;
using HappyPaws.Application.ServiceCatalog;
using HappyPaws.Application.Staff;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.Application;

/// <summary>
/// Composition root for the Application layer.
/// <para>
/// Registers the cross-cutting services every module leans on. Module use cases register
/// themselves from their own folders — this file does not become a list of every handler in the
/// system.
/// </para>
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Validators are discovered by convention: a validator placed next to its use case is
        // picked up without an entry here.
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), includeInternalTypes: true);

        services.AddScoped<RequestValidator>();

        // Resource-level authorization guards. BranchGuard decides from the token alone;
        // PetAccessGuard needs IPetAccessPolicy, which Infrastructure supplies.
        services.AddScoped<BranchGuard>();
        services.AddScoped<PetAccessGuard>();

        // The local storage adapter's upload and download routes.
        services.AddScoped<StoredFilesHandler>();

        // The operator's seed-demo command.
        services.AddScoped<SeedDemoHandler>();

        services.AddIdentityModule();
        services.AddAppointmentsModule();
        services.AddQueueingModule();
        services.AddAuditingModule();
        services.AddPatientsModule();
        services.AddCustomersModule();
        services.AddClinicsModule();
        services.AddAccessModule();
        services.AddStaffModule();
        services.AddServiceCatalogModule();
        services.AddArticlesModule();
        services.AddSchedulingModule();

        return services;
    }
}
