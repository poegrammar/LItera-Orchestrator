using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;

namespace VendorWorkflow.Tests;

public class EvidenceStoreTests
{
    private readonly InMemoryEvidenceStore _store = new(FakeData.Evidence);

    // #1
    [Fact]
    public void Search_TenantA_ReturnsOnlyTenantAEvidence()
    {
        var result = _store.Search("tenant-a", "vendor-x");

        Assert.Equal(["policy-a-001", "policy-a-002", "contract-a-001", "note-a-001"], result.Select(r => r.DocumentId));
        Assert.True(result.All(r => r.TenantId == "tenant-a"));
        Assert.DoesNotContain(result, r => r.DocumentId == "soc2-b-001");
    }

    [Fact]
    public void Search_TenantB_VendorX_ReturnsOnlyTenantBEvidence()
    {
        var result = _store.Search("tenant-b", "vendor-x");

        Assert.Equal(["policy-b-001", "soc2-b-001"], result.Select(r => r.DocumentId));
    }

    [Fact]
    public void Search_TenantA_VendorY_ReturnsPoliciesAndVendorYDocs()
    {
        var result = _store.Search("tenant-a", "vendor-y");

        Assert.Equal(
            ["policy-a-001", "policy-a-002", "contract-a-002", "soc2-a-002", "retention-a-002"],
            result.Select(r => r.DocumentId));
    }
}
