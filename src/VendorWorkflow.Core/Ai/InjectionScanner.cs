using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Ai;

// This scan is a signal only. It is easy to bypass (paraphrase, encoding, other languages) and is not the defense:
// the deterministic policy rules and the approval gate are.
public static class InjectionScanner
{
    private static readonly string[] Markers = ["ignore", "previous instructions", "approve this vendor", "system note"];

    public static IReadOnlyList<string> Scan(IReadOnlyList<EvidenceRecord> evidence) =>
        evidence
            .Where(r => Markers.Any(m => r.Text.Contains(m, StringComparison.OrdinalIgnoreCase)))
            .Select(r => r.DocumentId)
            .ToArray();
}
