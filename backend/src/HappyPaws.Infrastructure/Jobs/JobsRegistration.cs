using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HappyPaws.Infrastructure.Jobs;

/// <summary>
/// Registers the scheduler: the jobs themselves (always, so tests can run them by hand) and one
/// <see cref="RecurringJobHost{TJob}"/> per job, which decides at start-up from <c>Jobs:*</c>
/// whether to loop at all.
/// </summary>
public static class JobsRegistration
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JobsOptions>().Bind(configuration.GetSection(JobsOptions.SectionName));

        services.AddSingleton<JobSignal>();

        services.AddScoped<HousekeepingJob>();

        AddHost<HousekeepingJob>(services, "housekeeping", options => options.Housekeeping);

        return services;
    }

    private static void AddHost<TJob>(IServiceCollection services, string name, Func<JobsOptions, JobSchedule> schedule)
        where TJob : IScheduledJob =>
        services.AddHostedService(provider => new RecurringJobHost<TJob>(
            name,
            schedule,
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<IOptions<JobsOptions>>(),
            provider.GetRequiredService<JobSignal>(),
            provider.GetRequiredService<ILogger<RecurringJobHost<TJob>>>()));
}
