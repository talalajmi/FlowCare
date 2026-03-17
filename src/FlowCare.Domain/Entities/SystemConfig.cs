namespace FlowCare.Domain.Entities;

public class SystemConfig
{
    public const string SoftDeleteRetentionDaysKey = "soft_delete_retention_days";
    public const string DefaultRetentionDays = "30";

    public string Id { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
}
