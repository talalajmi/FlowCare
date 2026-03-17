using MediatR;

namespace FlowCare.Application.Admin.Queries.ExportAuditLogsCsv;

public class ExportAuditLogsCsvQuery : IRequest<byte[]> { }
