namespace VendorWorkflow.Core.Models;

public sealed record ActionRequest(Guid RunId, string TenantId, string VendorId, string ActionName, string RequestedBy, string? ApprovedBy);

public sealed record ActionResult(Guid RunId, string ActionName, string Message);
