using FlowCare.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace FlowCare.Infrastructure.Jobs;

[DisallowConcurrentExecution]
public class SoftDeleteCleanupJob(
    IServiceScopeFactory scopeFactory,
    ILogger<SoftDeleteCleanupJob> logger
) : IJob
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<SoftDeleteCleanupJob> _logger = logger;

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("SoftDeleteCleanupJob started at {Time}", DateTimeOffset.UtcNow);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var cleanupService = scope.ServiceProvider.GetRequiredService<ISlotCleanupService>();

            var result = await cleanupService.CleanupExpiredSlotsAsync("SYSTEM", "SYSTEM");

            _logger.LogInformation(
                "SoftDeleteCleanupJob completed. Deleted {Count} slot(s)",
                result.DeletedCount
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SoftDeleteCleanupJob failed");
            throw;
        }
    }
}
