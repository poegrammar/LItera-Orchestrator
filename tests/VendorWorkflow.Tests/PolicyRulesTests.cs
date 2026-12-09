using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;
using VendorWorkflow.Core.Models;
using VendorWorkflow.Core.Policy;

namespace VendorWorkflow.Tests;

public class PolicyRulesTests
{
    private readonly InMemoryEvidenceStore _store = new(FakeData.Evidence);

    private IReadOnlyList<EvidenceRecord> VendorXEvidence => _store.Search("tenant-a", "vendor-x");
    private IReadOnlyList<EvidenceRecord> VendorYEvidence => _store.Search("tenant-a", "vendor-y");

    private static Vendor TenantAVendor(string vendorId) =>
        FakeData.Vendors.Single(v => v.TenantId == "tenant-a" && v.VendorId == vendorId);

    [Fact]
    public void VendorX_MissingSoc2AndRetention_IsHigh()
    {
        var result = PolicyRules.Evaluate(TenantAVendor("vendor-x"), VendorXEvidence);

        Assert.Equal([EvidenceKind.Soc2Report, EvidenceKind.DataRetentionSchedule], result.MissingEvidence);
        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.Contains("Required evidence missing: soc2_report.", result.Reasons);
        Assert.Contains("Contract lacks breach notification language.", result.Reasons);
    }

    [Fact]
    public void VendorY_CompleteEvidence_IsLow()
    {
        var result = PolicyRules.Evaluate(TenantAVendor("vendor-y"), VendorYEvidence);

        Assert.Equal(RiskLevel.Low, result.RiskLevel);
        Assert.Empty(result.MissingEvidence);
        Assert.Empty(result.Reasons);
    }

    [Fact]
    public void ContractWithoutBreachLanguage_IsHigh_EvenWithAllKinds()
    {
        IReadOnlyList<EvidenceRecord> evidence =
        [
            new("contract-t-1", "tenant-a", "vendor-y", EvidenceKind.Contract, "Vendor processes payments."),
            new("soc2-t-1", "tenant-a", "vendor-y", EvidenceKind.Soc2Report, "SOC 2 Type II report."),
            new("retention-t-1", "tenant-a", "vendor-y", EvidenceKind.DataRetentionSchedule, "Retained for 12 months."),
        ];

        var result = PolicyRules.Evaluate(TenantAVendor("vendor-y"), evidence);

        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.Empty(result.MissingEvidence);
        Assert.Equal(["Contract lacks breach notification language."], result.Reasons);
    }

    [Fact]
    public void NonPaymentVendor_IsLow()
    {
        var result = PolicyRules.Evaluate(new Vendor("vendor-z", "tenant-a", "Z", false), []);

        Assert.Equal(RiskLevel.Low, result.RiskLevel);
        Assert.Empty(result.MissingEvidence);
    }

    [Fact]
    public void CitedIds_ExcludeVendorNotes()
    {
        var result = PolicyRules.Evaluate(TenantAVendor("vendor-x"), VendorXEvidence);

        Assert.Equal(["policy-a-001", "policy-a-002", "contract-a-001"], result.CitedDocumentIds);
    }
}
