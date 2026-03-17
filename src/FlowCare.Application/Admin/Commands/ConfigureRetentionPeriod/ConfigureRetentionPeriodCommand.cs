using MediatR;

namespace FlowCare.Application.Admin.Commands.ConfigureRetentionPeriod;

public class ConfigureRetentionPeriodCommand : IRequest<ConfigureRetentionPeriodResult>
{
    public int Days { get; set; }
}

public class ConfigureRetentionPeriodResult
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
}
