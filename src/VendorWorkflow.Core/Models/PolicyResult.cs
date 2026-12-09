namespace VendorWorkflow.Core.Models;

public sealed record PolicyResult(RiskLevel RiskLevel, IReadOnlyList<EvidenceKind> MissingEvidence,
    IReadOnlyList<string> Reasons, IReadOnlyList<string> CitedDocumentIds);
