using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Evidence;

public interface IEvidenceStore
{
    IReadOnlyList<EvidenceRecord> Search(string tenantId, string vendorId);
}
