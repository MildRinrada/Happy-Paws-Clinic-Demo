using HappyPaws.Application.Scheduling.CreateShifts;
using HappyPaws.Application.Scheduling.GetAssignmentRules;
using HappyPaws.Application.Scheduling.GetScheduleCalendar;
using HappyPaws.Application.Scheduling.GetStaffAvailability;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.Application.Scheduling;

/// <summary>Registers the roster: shifts, the calendar, free time and assignment rules.</summary>
public static class SchedulingModule
{
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
    {
        services.AddScoped<ClinicDays>();
        services.AddScoped<ScheduleAccess>();

        services.AddScoped<CreateShiftsHandler>();
        services.AddScoped<GetScheduleCalendarHandler>();
        services.AddScoped<GetStaffAvailabilityHandler>();

        // docs/contract-extensions.md § 48: read the assignment rules.
        services.AddScoped<GetAssignmentRulesHandler>();

        return services;
    }
}
