using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Evidence;

public sealed class InMemoryEvidenceStore(IReadOnlyList<EvidenceRecord> records) : IEvidenceStore
{
    public IReadOnlyList<EvidenceRecord> Search(string tenantId, string vendorId)
    {
        // Step 1 must run first: filter by the caller's tenant. The tenant never comes from evidence content.
        var tenantRecords = records.Where(r => string.Equals(r.TenantId, tenantId, StringComparison.Ordinal));

        // Step 2: keep tenant-wide records (no vendor) and records for the requested vendor.
        return tenantRecords
            .Where(r => r.VendorId == null || string.Equals(r.VendorId, vendorId, StringComparison.Ordinal))
            .ToArray();
    }
}
