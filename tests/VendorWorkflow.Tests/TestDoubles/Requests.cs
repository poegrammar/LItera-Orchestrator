using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests.TestDoubles;

public static class Requests
{
    public static WorkflowRequest Make(string tenantId = "tenant-a", string userId = "user-a-1",
        string role = "compliance_officer", string question = "Can we approve Vendor X to process customer payment data?",
        string vendorId = "vendor-x", string? requestedAction = "markVendorApproved", string? approvedBy = null)
        => new(tenantId, userId, role, question, vendorId, requestedAction, approvedBy);
}
