namespace VendorWorkflow.Core.Models;

public sealed record RiskModelInput(string SystemPrompt, string UserPrompt, IReadOnlyList<EvidenceRecord> Evidence);
