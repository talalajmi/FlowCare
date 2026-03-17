using FlowCare.Application.Common.Interfaces;
using FlowCare.Infrastructure.Jobs;
using FlowCare.Infrastructure.Persistence;
using FlowCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace FlowCare.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
        );

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        services.AddHttpContextAccessor();

        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddSingleton<IFileStorageService, MinioFileStorageService>();

        services.AddScoped<IAuditService, AuditService>();

        services.AddScoped<ISlotCleanupService, SlotCleanupService>();

        // Quartz.NET background jobs
        services.AddQuartz(q =>
        {
            var jobKey = new JobKey("SoftDeleteCleanupJob");

            q.AddJob<SoftDeleteCleanupJob>(opts => opts.WithIdentity(jobKey));

            q.AddTrigger(opts =>
                opts.ForJob(jobKey)
                    .WithIdentity("SoftDeleteCleanupJob-trigger")
                    .WithCronSchedule("0 0 2 * * ?") // Every day at 2:00 AM
            );
        });

        services.AddQuartzHostedService(q =>
        {
            q.WaitForJobsToComplete = true;
        });

        return services;
    }
}
