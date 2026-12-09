using System.Diagnostics.CodeAnalysis;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Policy;

public static class ActionRegistry
{
    public const string MarkVendorApproved = "markVendorApproved";

    // Adding an action is one entry here plus tests.
    private static readonly Dictionary<string, ActionDefinition> Actions = new(StringComparer.Ordinal)
    {
        [MarkVendorApproved] = new(MarkVendorApproved, RiskLevel.Medium, new HashSet<Role> { Role.ComplianceOfficer }),
    };

    public static bool TryGet(string name, [NotNullWhen(true)] out ActionDefinition? definition)
        => Actions.TryGetValue(name, out definition);
}
