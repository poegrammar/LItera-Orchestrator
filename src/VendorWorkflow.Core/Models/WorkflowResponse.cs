namespace VendorWorkflow.Core.Models;

public sealed record WorkflowResponse(Guid RunId, RiskLevel RiskLevel, string Recommendation, IReadOnlyList<string> Reasons,
    IReadOnlyList<Citation> Citations, IReadOnlyList<EvidenceKind> MissingEvidence,
    IReadOnlyList<string> FlaggedUntrustedContent, bool RequiresApproval, ActionStatus ActionStatus);

public sealed record Citation(string DocumentId, string Snippet);
