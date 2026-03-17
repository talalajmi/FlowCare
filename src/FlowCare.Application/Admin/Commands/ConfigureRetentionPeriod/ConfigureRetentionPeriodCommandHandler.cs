using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Admin.Commands.ConfigureRetentionPeriod;

public class ConfigureRetentionPeriodCommandHandler(
    IAppDbContext context,
    ICurrentUserService currentUser,
    IAuditService auditService
) : IRequestHandler<ConfigureRetentionPeriodCommand, ConfigureRetentionPeriodResult>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;
    private readonly IAuditService _auditService = auditService;

    public async Task<ConfigureRetentionPeriodResult> Handle(
        ConfigureRetentionPeriodCommand command,
        CancellationToken ct
    )
    {
        var config = await _context.SystemConfigs.FirstOrDefaultAsync(
            c => c.Key == SystemConfig.SoftDeleteRetentionDaysKey,
            ct
        );

        if (config == null)
        {
            config = new SystemConfig
            {
                Id = IdGenerator.NewSystemConfigId(),
                Key = SystemConfig.SoftDeleteRetentionDaysKey,
                Value = command.Days.ToString(),
                UpdatedAt = DateTimeOffset.UtcNow,
            };
            _context.SystemConfigs.Add(config);
        }
        else
        {
            config.Value = command.Days.ToString();
            config.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync(ct);

        await _auditService.LogAsync(
            AuditActionType.RETENTION_CONFIGURED,
            _currentUser.UserId!,
            _currentUser.Role!.ToString()!,
            "SYSTEM_CONFIG",
            config.Id,
            null,
            new { days = command.Days },
            ct
        );

        return new ConfigureRetentionPeriodResult
        {
            Key = config.Key,
            Value = config.Value,
            UpdatedAt = config.UpdatedAt,
        };
    }
}
