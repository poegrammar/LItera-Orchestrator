using System.Text.Json;
using VendorWorkflow.Core.Json;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Ai;

// Model output is untrusted. Anything that does not match the expected shape fails, and the caller fails closed.
// Failure messages never include the raw output.
public static class RiskAssessmentParser
{
    private sealed record RiskModelOutput(string RiskLevel, IReadOnlyList<string> Reasons, IReadOnlyList<string> CitedDocumentIds);

    public static ParseResult Parse(string raw, IReadOnlySet<string> retrievedDocumentIds)
    {
        RiskModelOutput? output;
        try
        {
            output = JsonSerializer.Deserialize<RiskModelOutput>(raw, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            return ParseResult.Failure(
                "Model output is not valid JSON for the expected schema (line " + ex.LineNumber + ", byte " + ex.BytePositionInLine + ").");
        }

        if (output is null)
        {
            return ParseResult.Failure("Model output was null.");
        }

        RiskLevel? level = output.RiskLevel switch
        {
            "low" => RiskLevel.Low,
            "medium" => RiskLevel.Medium,
            "high" => RiskLevel.High,
            _ => null,
        };
        if (level is null)
        {
            return ParseResult.Failure("Model output has an unknown riskLevel.");
        }

        if (output.Reasons.Count == 0 || output.Reasons.Count > 5)
        {
            return ParseResult.Failure("Model output must have 1 to 5 reasons.");
        }

        if (output.Reasons.Any(r => string.IsNullOrWhiteSpace(r) || r.Length > 200))
        {
            return ParseResult.Failure("Model output has an empty or overlong reason.");
        }

        if (output.CitedDocumentIds.Count > 20)
        {
            return ParseResult.Failure("Model output cites more than 20 documents.");
        }

        if (output.CitedDocumentIds.Any(id => !retrievedDocumentIds.Contains(id)))
        {
            return ParseResult.Failure("Model output cites a document that was not retrieved.");
        }

        return ParseResult.Success(new RiskAssessment(level.Value, output.Reasons.ToArray(), output.CitedDocumentIds.ToArray()));
    }
}
