namespace VendorWorkflow.Core.Models;

public sealed record EvidenceRecord(string DocumentId, string TenantId, string? VendorId, EvidenceKind Kind, string Text);
