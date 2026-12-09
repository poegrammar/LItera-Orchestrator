namespace VendorWorkflow.Core.Models;

public sealed record WorkflowRequest(string TenantId, string UserId, string Role, string Question, string VendorId,
                                     string? RequestedAction = null, string? ApprovedBy = null);
