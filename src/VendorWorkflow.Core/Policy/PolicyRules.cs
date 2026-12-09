using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Policy;

// Deterministic rules. They can only raise risk and never read AI output.
public static class PolicyRules
{
    private static readonly EvidenceKind[] RequiredKinds =
        [EvidenceKind.Soc2Report, EvidenceKind.DataRetentionSchedule, EvidenceKind.Contract];

    public static PolicyResult Evaluate(Vendor vendor, IReadOnlyList<EvidenceRecord> evidence)
    {
        if (!vendor.ProcessesPaymentData)
        {
            return new PolicyResult(RiskLevel.Low, [], [], []);
        }

        var missing = new List<EvidenceKind>();
        var reasons = new List<string>();

        foreach (var kind in RequiredKinds)
        {
            if (!evidence.Any(r => r.Kind == kind))
            {
                missing.Add(kind);
                reasons.Add("Required evidence missing: " + EvidenceKinds.ToWireName(kind) + ".");
            }
        }

        var contracts = evidence.Where(r => r.Kind == EvidenceKind.Contract).ToArray();
        var breachFailed = false;
        if (contracts.Length > 0 && !contracts.Any(r => r.Text.Contains("breach", StringComparison.OrdinalIgnoreCase)))
        {
            reasons.Add("Contract lacks breach notification language.");
            breachFailed = true;
        }

        var risk = missing.Count > 0 || breachFailed ? RiskLevel.High : RiskLevel.Low;
        var cited = evidence.Where(r => r.Kind != EvidenceKind.VendorNote).Select(r => r.DocumentId).ToArray();

        return new PolicyResult(risk, missing.ToArray(), reasons.ToArray(), cited);
    }
}
