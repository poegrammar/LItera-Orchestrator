using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Audit;

public interface IAuditLog
{
    void Append(AuditEvent auditEvent);
    IReadOnlyList<AuditEvent> Events { get; }
}
