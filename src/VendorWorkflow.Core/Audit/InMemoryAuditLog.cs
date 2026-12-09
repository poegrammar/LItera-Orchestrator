using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Audit;

// Append-only: there is no remove or update.
public sealed class InMemoryAuditLog : IAuditLog
{
    private readonly List<AuditEvent> _events = [];

    public void Append(AuditEvent auditEvent) => _events.Add(auditEvent);

    public IReadOnlyList<AuditEvent> Events => _events.ToArray();
}
