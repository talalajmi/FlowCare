using System.Security.Cryptography;

namespace FlowCare.Application.Common.Models;

public static class IdGenerator
{
    private static string Random8() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();

    public static string NewCustomerId() => $"usr_cust_{Random8()}";

    public static string NewStaffId() => $"usr_staff_{Random8()}";

    public static string NewManagerId() => $"usr_mgr_{Random8()}";

    public static string NewBranchId() => $"br_{Random8()}";

    public static string NewServiceTypeId() => $"svc_{Random8()}";

    public static string NewSlotId() => $"slot_{Random8()}";

    public static string NewAppointmentId() => $"appt_{Random8()}";

    public static string NewAuditLogId() => $"aud_{Random8()}";

    public static string NewSystemConfigId() => $"cfg_{Random8()}";
}
