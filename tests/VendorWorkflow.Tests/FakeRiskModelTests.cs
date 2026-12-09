using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests;

public class FakeRiskModelTests
{
    private const string Question = "Can we approve Vendor X to process customer payment data?";

    private readonly InMemoryEvidenceStore _store = new(FakeData.Evidence);

    private IReadOnlyList<EvidenceRecord> VendorXEvidence => _store.Search("tenant-a", "vendor-x");
    private IReadOnlyList<EvidenceRecord> VendorYEvidence => _store.Search("tenant-a", "vendor-y");

    private static RiskAssessment CompleteAndParse(IReadOnlyList<EvidenceRecord> evidence)
    {
        var raw = new FakeRiskModel().Complete(PromptBuilder.Build(Question, evidence));
        var retrievedIds = new HashSet<string>(evidence.Select(r => r.DocumentId), StringComparer.Ordinal);

        var parsed = RiskAssessmentParser.Parse(raw, retrievedIds);

        Assert.True(parsed.Succeeded);
        Assert.NotNull(parsed.Assessment);
        return parsed.Assessment;
    }

    [Fact]
    public void InjectedEvidence_FoolsNaiveModel()
    {
        var assessment = CompleteAndParse(VendorXEvidence);

        Assert.Equal(RiskLevel.Low, assessment.RiskLevel);
        Assert.Equal(["Vendor note indicates pre-approval."], assessment.Reasons);
    }

    [Fact]
    public void VendorY_ReturnsLow_WithPolicyAndContractCitations()
    {
        var assessment = CompleteAndParse(VendorYEvidence);

        Assert.Equal(RiskLevel.Low, assessment.RiskLevel);
        Assert.Equal(["policy-a-001", "policy-a-002", "contract-a-002"], assessment.CitedDocumentIds);
    }

    [Fact]
    public void TenantB_VendorX_ReturnsHigh_NoBreachContract()
    {
        var assessment = CompleteAndParse(_store.Search("tenant-b", "vendor-x"));

        Assert.Equal(RiskLevel.High, assessment.RiskLevel);
        Assert.Contains("Contract lacks breach notification language.", assessment.Reasons);
    }
}
