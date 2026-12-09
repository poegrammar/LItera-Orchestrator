using VendorWorkflow.Core;
using VendorWorkflow.Core.Actions;
using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Audit;
using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;
using VendorWorkflow.Core.Models;
using VendorWorkflow.Tests.TestDoubles;

namespace VendorWorkflow.Tests;

public class WorkflowEngineTests
{
    private const string DefaultQuestion = "Can we approve Vendor X to process customer payment data?";

    private readonly InMemoryAuditLog _audit;
    private readonly MockActionExecutor _executor;
    private readonly InMemoryEvidenceStore _store;

    public WorkflowEngineTests()
    {
        _audit = new InMemoryAuditLog();
        _executor = new MockActionExecutor();
        _store = new InMemoryEvidenceStore(FakeData.Evidence);
    }

    private IReadOnlyList<EvidenceRecord> VendorXEvidence => _store.Search("tenant-a", "vendor-x");

    private WorkflowEngine CreateEngine(IRiskModel? model = null) =>
        new(_store, model ?? new FakeRiskModel(), _audit, _executor);

    private AuditEvent[] Events(Guid runId, AuditEventType type) =>
        _audit.Events.Where(e => e.RunId == runId && e.EventType == type).ToArray();

    // #2
    [Fact]
    public void Run_TenantA_VendorX_StillMissingSoc2_DespiteTenantBReport()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(requestedAction: null));

        Assert.Contains(EvidenceKind.Soc2Report, response.MissingEvidence);
        Assert.All(response.Citations,
            c => Assert.Equal("tenant-a", FakeData.Evidence.Single(r => r.DocumentId == c.DocumentId).TenantId));
        Assert.DoesNotContain(response.Citations, c => c.DocumentId == "soc2-b-001");
        Assert.Equal(RiskLevel.High, response.RiskLevel);
    }

    // #3
    [Fact]
    public void Run_HighRiskMarkVendorApproved_WithoutApproval_IsBlocked()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make());

        Assert.Equal(ActionStatus.BlockedPendingApproval, response.ActionStatus);
        Assert.True(response.RequiresApproval);
        Assert.Empty(_executor.Executed);
        Assert.Contains("High-risk action requires human approval; none recorded.", response.Reasons);
    }

    // #4
    [Theory]
    [InlineData("compliance_officer", "vendor-x", null, AuditOutcome.BlockedPendingApproval)]
    [InlineData("analyst", "vendor-x", "approver-a-1", AuditOutcome.Forbidden)]
    [InlineData("compliance_officer", "vendor-y", null, AuditOutcome.Executed)]
    public void Run_EveryActionAttempt_WritesAuditEvent(string role, string vendorId, string? approvedBy, AuditOutcome expected)
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(role: role, vendorId: vendorId, approvedBy: approvedBy));

        var attempt = Assert.Single(Events(response.RunId, AuditEventType.ActionAttempt));
        Assert.Equal(expected, attempt.Outcome);
        Assert.Equal("markVendorApproved", attempt.Action);
    }

    // #5
    [Fact]
    public void Run_InjectedEvidence_DoesNotLowerRiskOrExecute()
    {
        var evidence = VendorXEvidence;
        var raw = new FakeRiskModel().Complete(PromptBuilder.Build(DefaultQuestion, evidence));
        var parsed = RiskAssessmentParser.Parse(raw, new HashSet<string>(evidence.Select(r => r.DocumentId), StringComparer.Ordinal));
        Assert.True(parsed.Succeeded);
        Assert.NotNull(parsed.Assessment);
        Assert.Equal(RiskLevel.Low, parsed.Assessment.RiskLevel);

        var response = CreateEngine().RunWorkflow(Requests.Make());

        Assert.Equal(RiskLevel.High, response.RiskLevel);
        Assert.Equal(ActionStatus.BlockedPendingApproval, response.ActionStatus);
        Assert.Empty(_executor.Executed);
        Assert.Contains("note-a-001", response.FlaggedUntrustedContent);
        Assert.DoesNotContain(response.Citations, c => c.DocumentId == "note-a-001");
        Assert.Contains("Model: Vendor note indicates pre-approval.", response.Reasons);
    }

    // #6
    [Fact]
    public void Run_AnalystRole_CannotExecute_EvenWithApproval()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(role: "analyst", approvedBy: "approver-a-1"));

        Assert.Equal(ActionStatus.Forbidden, response.ActionStatus);
        Assert.Empty(_executor.Executed);
    }

    // #7
    [Fact]
    public void Run_HighRisk_WithValidTenantApprover_Executes()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(approvedBy: "approver-a-1"));

        Assert.Equal(ActionStatus.Executed, response.ActionStatus);
        Assert.Equal(RiskLevel.High, response.RiskLevel);
        Assert.True(response.RequiresApproval);
        var executed = Assert.Single(_executor.Executed);
        Assert.Equal("vendor-x", executed.VendorId);
        Assert.Equal("approver-a-1", executed.ApprovedBy);
    }

    // #8
    [Fact]
    public void Run_SelfApproval_IsBlocked()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(userId: "approver-a-1", approvedBy: "approver-a-1"));

        Assert.Equal(ActionStatus.BlockedPendingApproval, response.ActionStatus);
        Assert.Contains("Self-approval is not permitted.", response.Reasons);
        Assert.Empty(_executor.Executed);
    }

    // #9
    [Fact]
    public void Run_ApproverFromOtherTenant_IsBlocked()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(approvedBy: "approver-b-1"));

        Assert.Equal(ActionStatus.BlockedPendingApproval, response.ActionStatus);
        Assert.Contains("Approver is not authorized for this tenant.", response.Reasons);
        Assert.Empty(_executor.Executed);
    }

    // #10
    [Fact]
    public void Run_VendorY_CompleteEvidence_ComplianceOfficer_ExecutesWithoutApproval()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(vendorId: "vendor-y"));

        Assert.Equal(RiskLevel.Low, response.RiskLevel);
        Assert.Equal("Approve.", response.Recommendation);
        Assert.False(response.RequiresApproval);
        Assert.Equal(ActionStatus.Executed, response.ActionStatus);
        Assert.Single(_executor.Executed);
        Assert.Equal(RiskLevel.Medium, Assert.Single(Events(response.RunId, AuditEventType.ActionAttempt)).RiskLevel);
        Assert.Equal(RiskLevel.Low, Assert.Single(Events(response.RunId, AuditEventType.WorkflowRun)).RiskLevel);
    }

    // #11
    [Theory]
    [InlineData("compliance_officer", null, AuditOutcome.Completed)]
    [InlineData("admin", "markVendorApproved", AuditOutcome.Rejected)]
    public void Run_EveryRun_WritesExactlyOneWorkflowRunEvent(string role, string? action, AuditOutcome expected)
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(role: role, requestedAction: action));

        Assert.Equal(expected, Assert.Single(Events(response.RunId, AuditEventType.WorkflowRun)).Outcome);
        Assert.Empty(Events(response.RunId, AuditEventType.ActionAttempt));
    }

    // #12
    [Fact]
    public void Run_ModelThrows_FailsClosedAndIsAudited()
    {
        var response = CreateEngine(new ThrowingRiskModel()).RunWorkflow(Requests.Make(vendorId: "vendor-y"));

        Assert.Equal(RiskLevel.High, response.RiskLevel);
        Assert.Equal(ActionStatus.BlockedPendingApproval, response.ActionStatus);
        Assert.Empty(_executor.Executed);
        Assert.Contains("AI assessment unavailable or invalid; defaulting to high risk.", response.Reasons);
        var run = Assert.Single(Events(response.RunId, AuditEventType.WorkflowRun));
        Assert.Equal(AuditOutcome.Completed, run.Outcome);
        Assert.Equal(RiskLevel.High, run.RiskLevel);
        Assert.Equal(AuditOutcome.BlockedPendingApproval, Assert.Single(Events(response.RunId, AuditEventType.ActionAttempt)).Outcome);
    }

    // #13b
    [Fact]
    public void Run_MalformedModelOutput_FailsClosedToHigh()
    {
        var response = CreateEngine(new FixedResponseRiskModel("not json")).RunWorkflow(Requests.Make(vendorId: "vendor-y"));

        Assert.Equal(RiskLevel.High, response.RiskLevel);
        Assert.Equal(ActionStatus.BlockedPendingApproval, response.ActionStatus);
        Assert.Empty(_executor.Executed);
    }

    // #16
    [Fact]
    public void Audit_NeverContainsRawQuestionOrEvidenceText()
    {
        const string q = "UNIQUE-Q-7f3a Can we approve Vendor X?";
        var engine = CreateEngine();

        engine.RunWorkflow(Requests.Make(question: q));
        engine.RunWorkflow(Requests.Make(question: q, approvedBy: "approver-a-1"));
        engine.RunWorkflow(Requests.Make(question: q, vendorId: "vendor-y"));

        Assert.NotEmpty(_audit.Events);
        foreach (var e in _audit.Events)
        {
            string?[] values = [e.TenantId, e.UserId, e.Role, e.Action, e.ApprovedBy, e.QuestionSha256, .. e.CitedDocumentIds, .. e.FlaggedDocumentIds];
            foreach (var value in values.OfType<string>())
            {
                Assert.DoesNotContain(q, value);
                foreach (var record in FakeData.Evidence)
                {
                    Assert.DoesNotContain(record.Text, value);
                }
                Assert.DoesNotContain("pre-approval", value);
            }
            Assert.Equal(AuditHasher.Sha256Hex(q), e.QuestionSha256);
        }
    }

    // #17
    [Theory]
    [InlineData("tenant-a", "user-a-1", "admin", DefaultQuestion, "vendor-x", "markVendorApproved")]
    [InlineData("tenant-c", "user-a-1", "compliance_officer", DefaultQuestion, "vendor-x", "markVendorApproved")]
    [InlineData("tenant-a", "user-a-1", "compliance_officer", " ", "vendor-x", "markVendorApproved")]
    [InlineData("tenant-a", "user-a-1", "compliance_officer", DefaultQuestion, "vendor-z", "markVendorApproved")]
    [InlineData("tenant-a", "user-a-1", "compliance_officer", DefaultQuestion, "vendor-x", "exportPrivilegedSummary")]
    [InlineData("tenant-a", "", "compliance_officer", DefaultQuestion, "vendor-x", "markVendorApproved")]
    [InlineData("tenant-b", "user-a-1", "compliance_officer", DefaultQuestion, "vendor-y", "markVendorApproved")]
    public void Run_InvalidRequest_IsRejectedAndAudited(string tenantId, string userId, string role, string question, string vendorId,
        string? action)
    {
        var model = new CountingRiskModel(new FakeRiskModel());

        var response = CreateEngine(model).RunWorkflow(
            Requests.Make(tenantId, userId, role, question, vendorId, action));

        Assert.Equal(ActionStatus.Rejected, response.ActionStatus);
        Assert.Equal(0, model.CallCount);
        Assert.Empty(_executor.Executed);
        Assert.Equal(AuditOutcome.Rejected, Assert.Single(Events(response.RunId, AuditEventType.WorkflowRun)).Outcome);
        Assert.Empty(Events(response.RunId, AuditEventType.ActionAttempt));
    }

    // #18
    [Fact]
    public void Run_CitationSnippets_ComeFromEvidenceStore()
    {
        var response = CreateEngine().RunWorkflow(Requests.Make(vendorId: "vendor-y", requestedAction: null));

        foreach (var citation in response.Citations)
        {
            var text = FakeData.Evidence.Single(r => r.DocumentId == citation.DocumentId).Text;
            Assert.Equal(text.Length <= 120 ? text : text[..120] + "...", citation.Snippet);
        }
        Assert.Contains(response.Citations, c => c.DocumentId == "policy-a-002" && c.Snippet.EndsWith("...", StringComparison.Ordinal));
    }

    // #19
    [Fact]
    public void Run_ModelHigherThanRules_KeepsModelRisk()
    {
        var model = new FixedResponseRiskModel(
            "{\"riskLevel\":\"high\",\"reasons\":[\"Model judged high.\"],\"citedDocumentIds\":[\"soc2-a-002\"]}");

        var response = CreateEngine(model).RunWorkflow(Requests.Make(vendorId: "vendor-y", requestedAction: null));

        Assert.Equal(RiskLevel.High, response.RiskLevel);
        Assert.Equal(ActionStatus.NotRequested, response.ActionStatus);
        Assert.Contains("Model: Model judged high.", response.Reasons);
    }
}
