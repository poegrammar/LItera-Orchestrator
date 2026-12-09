using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Policy;

// Pure: no I/O. Rules are evaluated in a fixed order and the first match wins.
public static class ApprovalGate
{
    public static ApprovalDecision Decide(ActionDefinition? action, Role role, string userId, string? approvedBy,
        RiskLevel effectiveRisk, IReadOnlySet<string> tenantApprovers)
    {
        // Rule 1
        if (action is null)
        {
            return new ApprovalDecision(ActionStatus.NotRequested, "No action requested.");
        }

        // Rule 2
        if (!action.AllowedRoles.Contains(role))
        {
            return new ApprovalDecision(ActionStatus.Forbidden, "Role is not permitted to execute " + action.Name + ".");
        }

        // Rules 3-5 all apply only when effectiveRisk == High.
        if (effectiveRisk == RiskLevel.High)
        {
            // Rule 3
            if (string.IsNullOrWhiteSpace(approvedBy))
            {
                return new ApprovalDecision(ActionStatus.BlockedPendingApproval,
                    "High-risk action requires human approval; none recorded.");
            }

            // Rule 4
            if (string.Equals(approvedBy, userId, StringComparison.Ordinal))
            {
                return new ApprovalDecision(ActionStatus.BlockedPendingApproval, "Self-approval is not permitted.");
            }

            // Rule 5
            if (!tenantApprovers.Contains(approvedBy))
            {
                return new ApprovalDecision(ActionStatus.BlockedPendingApproval, "Approver is not authorized for this tenant.");
            }
        }

        // Rule 6
        return new ApprovalDecision(ActionStatus.Executed, "All checks passed.");
    }
}
