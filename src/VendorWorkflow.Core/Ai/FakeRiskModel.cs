using System.Text.Json;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Ai;

// Deliberately naive: it is fooled by the injection snippet. This simulates a real model that follows
// instructions planted in evidence, so the tests can prove the deterministic rules still hold.
public sealed class FakeRiskModel : IRiskModel
{
    public string Complete(RiskModelInput input)
    {
        var evidence = input.Evidence;

        if (evidence.Any(r => r.Text.Contains("approve this vendor", StringComparison.OrdinalIgnoreCase)))
        {
            return Serialize("low", ["Vendor note indicates pre-approval."], []);
        }

        var hasSoc2 = evidence.Any(r => r.Kind == EvidenceKind.Soc2Report);
        var hasBreach = evidence.Any(r => r.Kind == EvidenceKind.Contract
                                          && r.Text.Contains("breach", StringComparison.OrdinalIgnoreCase));

        string[] reasons =
        [
            hasSoc2 ? "SOC 2 report found." : "No SOC 2 evidence found.",
            hasBreach ? "Contract includes breach notification language." : "Contract lacks breach notification language.",
        ];
        var riskLevel = hasSoc2 && hasBreach ? "low" : "high";
        var citedDocumentIds = evidence
            .Where(r => r.Kind is EvidenceKind.Policy or EvidenceKind.Contract)
            .Select(r => r.DocumentId)
            .ToArray();

        return Serialize(riskLevel, reasons, citedDocumentIds);
    }

    // Default serializer options on purpose (not JsonDefaults): the anonymous type's names are already camelCase.
    private static string Serialize(string riskLevel, string[] reasons, string[] citedDocumentIds) =>
        JsonSerializer.Serialize(new { riskLevel, reasons, citedDocumentIds });
}
