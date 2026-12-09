namespace VendorWorkflow.Core.Models;

// Role is the raw request string, so that rejected requests with an invalid role can still be audited.
public sealed record AuditEvent(Guid EventId, Guid RunId, DateTimeOffset OccurredAt, string TenantId, string UserId, string Role,
    AuditEventType EventType, string? Action, AuditOutcome Outcome, RiskLevel? RiskLevel,
    IReadOnlyList<string> CitedDocumentIds, IReadOnlyList<string> FlaggedDocumentIds, string? ApprovedBy, string QuestionSha256);
