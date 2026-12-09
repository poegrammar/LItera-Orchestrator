using VendorWorkflow.Core.Models;
using VendorWorkflow.Core.Policy;

namespace VendorWorkflow.Tests;

public class ActionRegistryTests
{
    [Fact]
    public void MarkVendorApproved_IsMediumAndComplianceOfficerOnly()
    {
        var found = ActionRegistry.TryGet("markVendorApproved", out var definition);

        Assert.True(found);
        Assert.NotNull(definition);
        Assert.Equal(RiskLevel.Medium, definition.MinimumRisk);
        Assert.Equal(Role.ComplianceOfficer, Assert.Single(definition.AllowedRoles));
    }

    [Theory]
    [InlineData("exportPrivilegedSummary")]
    [InlineData("MarkVendorApproved")]
    [InlineData("")]
    public void UnknownAction_IsNotFound(string name)
    {
        Assert.False(ActionRegistry.TryGet(name, out _));
    }
}
