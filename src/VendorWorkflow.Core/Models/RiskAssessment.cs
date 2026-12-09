namespace VendorWorkflow.Core.Models;

public sealed record RiskAssessment(RiskLevel RiskLevel, IReadOnlyList<string> Reasons, IReadOnlyList<string> CitedDocumentIds);

public sealed record ParseResult(bool Succeeded, RiskAssessment? Assessment, string? Error)
{
    public static ParseResult Success(RiskAssessment assessment) => new(true, assessment, null);
    public static ParseResult Failure(string error) => new(false, null, error);
}
