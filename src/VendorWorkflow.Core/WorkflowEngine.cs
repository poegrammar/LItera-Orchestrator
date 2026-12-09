using VendorWorkflow.Core.Actions;
using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Audit;
using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;
using VendorWorkflow.Core.Models;
using VendorWorkflow.Core.Policy;

namespace VendorWorkflow.Core;

// The AI only recommends. This class owns tenant scoping, the approval decision and action execution.
// Code may raise the AI's risk level but never lower it, and every failure fails closed.
public sealed class WorkflowEngine(IEvidenceStore evidenceStore, IRiskModel riskModel, IAuditLog auditLog, IActionExecutor actionExecutor)
{
    public WorkflowResponse RunWorkflow(WorkflowRequest request)
    {
        var runId = Guid.NewGuid();
        var qHash = AuditHasher.Sha256Hex(request.Question ?? "");
        var runOutcome = AuditOutcome.Failed;
        RiskLevel? runRisk = null;
        IReadOnlyList<string> runCited = [];
        IReadOnlyList<string> runFlagged = [];

        try
        {
            // 1. Validate. Collect every error, in a fixed order.
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.TenantId) || !FakeData.Tenants.Contains(request.TenantId, StringComparer.Ordinal))
            {
                errors.Add("tenantId is missing or unknown.");
            }

            if (string.IsNullOrWhiteSpace(request.UserId))
            {
                errors.Add("userId is required.");
            }

            Role? role = request.Role switch
            {
                "analyst" => Role.Analyst,
                "compliance_officer" => Role.ComplianceOfficer,
                _ => null,
            };
            if (role is null)
            {
                errors.Add("role must be 'analyst' or 'compliance_officer'.");
            }

            if (string.IsNullOrWhiteSpace(request.Question))
            {
                errors.Add("question is required.");
            }

            var vendor = string.IsNullOrWhiteSpace(request.VendorId)
                ? null
                : FakeData.Vendors.FirstOrDefault(v => string.Equals(v.VendorId, request.VendorId, StringComparison.Ordinal)
                                                    && string.Equals(v.TenantId, request.TenantId, StringComparison.Ordinal));
            if (vendor is null)
            {
                errors.Add("vendorId is missing or unknown for this tenant.");
            }

            ActionDefinition? action = null;
            if (request.RequestedAction is not null && !ActionRegistry.TryGet(request.RequestedAction, out action))
            {
                errors.Add("requestedAction is not a known action.");
            }

            // role, vendor and question are only null when an error was added; the extra checks let the compiler see that.
            if (errors.Count > 0 || role is null || vendor is null || request.Question is null)
            {
                runOutcome = AuditOutcome.Rejected;
                runRisk = RiskLevel.High;
                return new WorkflowResponse(runId, RiskLevel.High, "Do not approve yet.", errors.ToArray(), [], [], [], false,
                    ActionStatus.Rejected);
            }

            var tenantId = request.TenantId;
            var userId = request.UserId;
            var vendorId = request.VendorId;

            // 2. Retrieve evidence scoped to the caller's tenant.
            var evidence = evidenceStore.Search(tenantId, vendorId);
            var retrievedIds = new HashSet<string>(evidence.Select(r => r.DocumentId), StringComparer.Ordinal);

            // 3. Flag instruction-like text (a signal only).
            var flagged = InjectionScanner.Scan(evidence);

            // 4. Build the prompt.
            var input = PromptBuilder.Build(request.Question, evidence);

            // 5. and 6. Call and parse the model. Any failure means high risk.
            ParseResult parsed;
            try
            {
                parsed = RiskAssessmentParser.Parse(riskModel.Complete(input), retrievedIds);
            }
            catch (Exception)
            {
                parsed = ParseResult.Failure("Model call failed.");
            }

            RiskLevel aiRisk;
            IReadOnlyList<string> aiReasons;
            IReadOnlyList<string> aiCited;
            if (parsed.Succeeded && parsed.Assessment is { } assessment)
            {
                aiRisk = assessment.RiskLevel;
                aiReasons = assessment.Reasons.Select(r => "Model: " + r).ToArray();
                aiCited = assessment.CitedDocumentIds;
            }
            else
            {
                aiRisk = RiskLevel.High;
                aiReasons = ["AI assessment unavailable or invalid; defaulting to high risk."];
                aiCited = [];
            }

            // 7. Deterministic rules can only raise the AI's risk.
            var policy = PolicyRules.Evaluate(vendor, evidence);
            var finalRisk = RiskLevels.Max(aiRisk, policy.RiskLevel);

            // 8. Decide.
            var effectiveRisk = action is null ? finalRisk : RiskLevels.Max(finalRisk, action.MinimumRisk);
            var decision = ApprovalGate.Decide(action, role.Value, userId, request.ApprovedBy, effectiveRisk,
                FakeData.ApproversByTenant[tenantId]);

            // Citations (step 11) are computed here because the action_attempt event needs their IDs.
            // Snippets always come from the store, never from model text. Flagged documents are never cited.
            var citedIds = new HashSet<string>(policy.CitedDocumentIds, StringComparer.Ordinal);
            citedIds.UnionWith(aiCited);
            var flaggedIds = new HashSet<string>(flagged, StringComparer.Ordinal);
            var citations = evidence
                .Where(r => citedIds.Contains(r.DocumentId) && !flaggedIds.Contains(r.DocumentId))
                .Select(r => new Citation(r.DocumentId, Snippet(r.Text)))
                .ToArray();
            var citationIds = citations.Select(c => c.DocumentId).ToArray();

            // 9. Execute, only if every check passed.
            if (action is not null && decision.Status == ActionStatus.Executed)
            {
                try
                {
                    actionExecutor.Execute(new ActionRequest(runId, tenantId, vendorId, action.Name, userId, request.ApprovedBy));
                }
                catch (Exception)
                {
                    auditLog.Append(CreateEvent(runId, request, AuditEventType.ActionAttempt, action.Name, AuditOutcome.Failed,
                        effectiveRisk, citationIds, flagged, qHash));
                    throw;
                }
            }

            // 10. One action_attempt event per requested action.
            if (action is not null)
            {
                var attemptOutcome = decision.Status switch
                {
                    ActionStatus.Executed => AuditOutcome.Executed,
                    ActionStatus.BlockedPendingApproval => AuditOutcome.BlockedPendingApproval,
                    ActionStatus.Forbidden => AuditOutcome.Forbidden,
                    _ => throw new InvalidOperationException("Unexpected action status."),
                };
                auditLog.Append(CreateEvent(runId, request, AuditEventType.ActionAttempt, action.Name, attemptOutcome,
                    effectiveRisk, citationIds, flagged, qHash));
            }

            // 11. Build the response.
            var reasons = new List<string>();
            reasons.AddRange(policy.Reasons);
            reasons.AddRange(aiReasons);
            foreach (var id in flagged)
            {
                reasons.Add("Document " + id + " contains instruction-like text and was treated as untrusted data.");
            }
            if (decision.Status is ActionStatus.BlockedPendingApproval or ActionStatus.Forbidden)
            {
                reasons.Add(decision.Reason);
            }
            if (decision.Status == ActionStatus.Executed && effectiveRisk == RiskLevel.High)
            {
                reasons.Add("High-risk action executed under human approval by " + request.ApprovedBy + ".");
            }

            var recommendation = finalRisk switch
            {
                RiskLevel.High => "Do not approve yet.",
                RiskLevel.Medium => "Approve only after review.",
                RiskLevel.Low => "Approve.",
                _ => throw new InvalidOperationException("Unexpected risk level."),
            };

            var response = new WorkflowResponse(runId, finalRisk, recommendation, reasons.ToArray(), citations,
                policy.MissingEvidence, flagged, effectiveRisk == RiskLevel.High, decision.Status);

            runOutcome = AuditOutcome.Completed;
            runRisk = finalRisk;
            runCited = citationIds;
            runFlagged = flagged;
            return response;
        }
        finally
        {
            auditLog.Append(CreateEvent(runId, request, AuditEventType.WorkflowRun, request.RequestedAction, runOutcome, runRisk,
                runCited, runFlagged, qHash));
        }
    }

    private static string Snippet(string text) => text.Length <= 120 ? text : text[..120] + "...";

    // Audit events never hold question text, evidence text or model output; the question is stored only as its hash.
    private static AuditEvent CreateEvent(Guid runId, WorkflowRequest request, AuditEventType eventType, string? action,
        AuditOutcome outcome, RiskLevel? riskLevel, IReadOnlyList<string> citedDocumentIds, IReadOnlyList<string> flaggedDocumentIds,
        string qHash) =>
        new(Guid.NewGuid(), runId, DateTimeOffset.UtcNow, request.TenantId ?? "", request.UserId ?? "", request.Role ?? "",
            eventType, action, outcome, riskLevel, citedDocumentIds, flaggedDocumentIds, request.ApprovedBy, qHash);
}
