namespace VendorWorkflow.Core.Models;

public sealed record Vendor(string VendorId, string TenantId, string Name, bool ProcessesPaymentData);
