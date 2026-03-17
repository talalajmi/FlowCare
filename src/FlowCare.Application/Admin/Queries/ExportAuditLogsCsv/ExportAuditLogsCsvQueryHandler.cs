using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using FlowCare.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Admin.Queries.ExportAuditLogsCsv;

public class ExportAuditLogsCsvQueryHandler(IAppDbContext context)
    : IRequestHandler<ExportAuditLogsCsvQuery, byte[]>
{
    private readonly IAppDbContext _context = context;

    public async Task<byte[]> Handle(ExportAuditLogsCsvQuery request, CancellationToken ct)
    {
        var logs = await _context
            .AuditLogs.OrderByDescending(a => a.Timestamp)
            .Select(a => new AuditLogCsvRow
            {
                Id = a.Id,
                ActionType = a.ActionType.ToString(),
                ActorId = a.ActorId,
                ActorRole = a.ActorRole,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                BranchId = a.BranchId ?? string.Empty,
                Metadata = a.Metadata ?? string.Empty,
                Timestamp = a.Timestamp,
            })
            .ToListAsync(ct);

        using var ms = new MemoryStream();
        using var writer = new StreamWriter(ms);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true };
        using var csv = new CsvWriter(writer, config);

        await csv.WriteRecordsAsync(logs, ct);
        await writer.FlushAsync(ct);

        return ms.ToArray();
    }
}

public class AuditLogCsvRow
{
    public string Id { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string ActorId { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string Metadata { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; }
}
