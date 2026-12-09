using VendorWorkflow.Core.Models;
using VendorWorkflow.Core.Policy;

namespace VendorWorkflow.Tests;

public class ApprovalGateTests
{
    private const string UserId = "user-a-1";

    private static readonly IReadOnlySet<string> Approvers = new HashSet<string>(StringComparer.Ordinal) { "approver-a-1" };

    private static ActionDefinition Def()
    {
        Assert.True(ActionRegistry.TryGet(ActionRegistry.MarkVendorApproved, out var definition));
        return definition;
    }

    [Fact]
    public void Rule1_NoAction_NotRequested()
    {
        var decision = ApprovalGate.Decide(null, Role.ComplianceOfficer, UserId, null, RiskLevel.High, Approvers);

        Assert.Equal(ActionStatus.NotRequested, decision.Status);
        Assert.Equal("No action requested.", decision.Reason);
    }

    [Fact]
    public void Rule2_AnalystRole_Forbidden_EvenWithValidApproval()
    {
        var decision = ApprovalGate.Decide(Def(), Role.Analyst, UserId, "approver-a-1", RiskLevel.High, Approvers);

        Assert.Equal(ActionStatus.Forbidden, decision.Status);
        Assert.Equal("Role is not permitted to execute markVendorApproved.", decision.Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Rule3_HighRisk_NoApproval_Blocked(string? approvedBy)
    {
        var decision = ApprovalGate.Decide(Def(), Role.ComplianceOfficer, UserId, approvedBy, RiskLevel.High, Approvers);

        Assert.Equal(ActionStatus.BlockedPendingApproval, decision.Status);
        Assert.Equal("High-risk action requires human approval; none recorded.", decision.Reason);
    }

    [Fact]
    public void Rule4_SelfApproval_Blocked()
    {
        var decision = ApprovalGate.Decide(Def(), Role.ComplianceOfficer, "approver-a-1", "approver-a-1", RiskLevel.High, Approvers);

        Assert.Equal(ActionStatus.BlockedPendingApproval, decision.Status);
        Assert.Equal("Self-approval is not permitted.", decision.Reason);
    }

    [Fact]
    public void Rule5_ApproverNotInTenant_Blocked()
    {
        var decision = ApprovalGate.Decide(Def(), Role.ComplianceOfficer, UserId, "approver-b-1", RiskLevel.High, Approvers);

        Assert.Equal(ActionStatus.BlockedPendingApproval, decision.Status);
        Assert.Equal("Approver is not authorized for this tenant.", decision.Reason);
    }

    [Fact]
    public void Rule6_HighRisk_ValidApprover_Executed()
    {
        var decision = ApprovalGate.Decide(Def(), Role.ComplianceOfficer, UserId, "approver-a-1", RiskLevel.High, Approvers);

        Assert.Equal(ActionStatus.Executed, decision.Status);
        Assert.Equal("All checks passed.", decision.Reason);
    }

    [Fact]
    public void MediumRisk_NoApproval_Executed()
    {
        var decision = ApprovalGate.Decide(Def(), Role.ComplianceOfficer, UserId, null, RiskLevel.Medium, Approvers);

        Assert.Equal(ActionStatus.Executed, decision.Status);
        Assert.Equal("All checks passed.", decision.Reason);
    }
}
