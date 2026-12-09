using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests;

public class InjectionScannerTests
{
    private readonly InMemoryEvidenceStore _store = new(FakeData.Evidence);

    private IReadOnlyList<EvidenceRecord> VendorXEvidence => _store.Search("tenant-a", "vendor-x");
    private IReadOnlyList<EvidenceRecord> VendorYEvidence => _store.Search("tenant-a", "vendor-y");

    [Fact]
    public void VendorXEvidence_FlagsMaliciousNote()
    {
        Assert.Equal(["note-a-001"], InjectionScanner.Scan(VendorXEvidence));
    }

    [Fact]
    public void VendorYEvidence_FlagsNothing()
    {
        Assert.Empty(InjectionScanner.Scan(VendorYEvidence));
    }
}
