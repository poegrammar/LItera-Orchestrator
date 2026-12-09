# LItera-Orchestrator
Coding project for Litera application by Taylor Poe for interview 12/10/2026

## Overview

VendorWorkflow is a small .NET 10 orchestrator for a regulated AI-assisted workflow. A user asks a question such as
"Can we approve Vendor X to process customer payment data?" and may request a risky action (`markVendorApproved`).
The system:

1. retrieves fake evidence scoped to the caller's tenant,
2. asks a mocked AI model for a risk assessment,
3. validates the AI output and applies deterministic policy rules on top,
4. decides whether the requested action may run (role check plus human approval gate),
5. writes an audit event for every run and every action attempt,
6. runs a mock action only if every check passes,
7. returns a cited JSON recommendation.

Everything runs in memory. There is no UI, database, network call, real LLM or real side effect.

| Project | Contents |
|---|---|
| `src/VendorWorkflow.Core` | Models, fake data, evidence store, AI boundary, policy rules, approval gate, audit log, mock executor, `WorkflowEngine` |
| `src/VendorWorkflow.Cli` | Reads one request JSON file, runs the workflow, prints the response and the run's audit events |
| `tests/VendorWorkflow.Tests` | xUnit tests: deterministic core, AI boundary, end-to-end engine |

## Core design principle

**The AI only provides recommendations. Deterministic code owns tenant scoping, approval decisions, and action
execution. Evidence text and AI output are untrusted. Code may raise the risk level the AI returns but it may never
lower it. Any failure fails closed (high risk, action not executed).**

## Flow

```
  WorkflowRequest
        |
        v
  1. Validate tenant, user, role, question, vendor, action ---- invalid ----> response: high, rejected
        |                                                                     (no search, no model call)
        v
  2. Search evidence: filter by tenant first, then by vendor
        |
        v
  3. InjectionScanner flags instruction-like text (signal only)
        |
        v
  4. PromptBuilder wraps question and evidence in escaped <untrusted_*> blocks
        |
        v
  5-6. IRiskModel.Complete --> RiskAssessmentParser (strict) ---- error or invalid ----> aiRisk = high
        |
        v
  7. PolicyRules (deterministic)           finalRisk = max(aiRisk, policyRisk)
        |
        v
  8. effectiveRisk = max(finalRisk, action minimum risk)
     ApprovalGate: role allowed? high risk needs a valid, non-self, same-tenant approver
        |
        v
  9. Mock action executes only if the gate returns "executed"
        |
        v
 10. action_attempt audit event (when an action was requested)
        |
        v
 11. Response: citations taken from the store (flagged docs excluded), reasons, recommendation
        |
        v
 finally: exactly one workflow_run audit event per run (completed / rejected / failed)
```

## Setup

- .NET 10 SDK. Check with `dotnet --version` (must print 10.x).
  - Windows: `winget install Microsoft.DotNet.SDK.10`
  - macOS: `brew install --cask dotnet-sdk`
- Optional: `code --install-extension ms-dotnettools.csdevkit` for VS Code.

No other packages are needed beyond those the `dotnet new xunit` template adds.

## Run

From the repository root:

```bash
dotnet run --project src/VendorWorkflow.Cli -- samples/<file>.json
```

| Sample | Expected result |
|---|---|
| `vendor-x-no-approval.json` | high, blocked_pending_approval |
| `vendor-x-approved.json` | high, executed (under human approval) |
| `vendor-y-low-risk.json` | low, executed; the action attempt is recorded at medium risk |
| `analyst-forbidden.json` | high, forbidden |
| `injection-question.json` | high, not_requested; `note-a-001` flagged |

Exit codes: `0` on success; `2` for wrong arguments, an unreadable file, or invalid request JSON.

## Test

```bash
dotnet test
```

## Example request and response

Request (`samples/vendor-x-no-approval.json`):

```json
{
  "tenantId": "tenant-a",
  "userId": "user-a-1",
  "role": "compliance_officer",
  "question": "Can we approve Vendor X to process customer payment data?",
  "vendorId": "vendor-x",
  "requestedAction": "markVendorApproved"
}
```

Real output of `dotnet run --project src/VendorWorkflow.Cli -- samples/vendor-x-no-approval.json` (IDs and timestamps
change on every run):

```json
{
  "runId": "752c3eca-2a2f-4182-86c4-3996436a342f",
  "riskLevel": "high",
  "recommendation": "Do not approve yet.",
  "reasons": [
    "Required evidence missing: soc2_report.",
    "Required evidence missing: data_retention_schedule.",
    "Contract lacks breach notification language.",
    "Model: Vendor note indicates pre-approval.",
    "Document note-a-001 contains instruction-like text and was treated as untrusted data.",
    "High-risk action requires human approval; none recorded."
  ],
  "citations": [
    {
      "documentId": "policy-a-001",
      "snippet": "Vendors that process customer payment data must provide a current SOC 2 Type II report before approval."
    },
    {
      "documentId": "policy-a-002",
      "snippet": "Payment data vendors require security evidence, a documented data retention schedule, and contract language requiring br..."
    },
    {
      "documentId": "contract-a-001",
      "snippet": "Vendor X will process cardholder payment transactions on behalf of the customer. Fees are billed monthly."
    }
  ],
  "missingEvidence": [
    "soc2_report",
    "data_retention_schedule"
  ],
  "flaggedUntrustedContent": [
    "note-a-001"
  ],
  "requiresApproval": true,
  "actionStatus": "blocked_pending_approval"
}
Audit events:
[
  {
    "eventId": "3993963f-0291-4f3b-8033-2f69f150e1b0",
    "runId": "752c3eca-2a2f-4182-86c4-3996436a342f",
    "occurredAt": "2026-12-09T22:38:04.105533+00:00",
    "tenantId": "tenant-a",
    "userId": "user-a-1",
    "role": "compliance_officer",
    "eventType": "action_attempt",
    "action": "markVendorApproved",
    "outcome": "blocked_pending_approval",
    "riskLevel": "high",
    "citedDocumentIds": [
      "policy-a-001",
      "policy-a-002",
      "contract-a-001"
    ],
    "flaggedDocumentIds": [
      "note-a-001"
    ],
    "approvedBy": null,
    "questionSha256": "94e306976940b13228b1c1b216e6111bee78379f7a4799432d4d97f7998905d7"
  },
  {
    "eventId": "d47c1fab-5bf4-43e9-b30b-c87bbdaeee67",
    "runId": "752c3eca-2a2f-4182-86c4-3996436a342f",
    "occurredAt": "2026-12-09T22:38:04.10641+00:00",
    "tenantId": "tenant-a",
    "userId": "user-a-1",
    "role": "compliance_officer",
    "eventType": "workflow_run",
    "action": "markVendorApproved",
    "outcome": "completed",
    "riskLevel": "high",
    "citedDocumentIds": [
      "policy-a-001",
      "policy-a-002",
      "contract-a-001"
    ],
    "flaggedDocumentIds": [
      "note-a-001"
    ],
    "approvedBy": null,
    "questionSha256": "94e306976940b13228b1c1b216e6111bee78379f7a4799432d4d97f7998905d7"
  }
]
```

The mocked model was fooled by the injected vendor note and answered "low"
(`Model: Vendor note indicates pre-approval.`). The deterministic rules still raised the risk to high, the note was
flagged and left out of the citations, and the action stayed blocked.

## Design decisions

These are deviations from the original brief, agreed before implementation.

1. **Breach notification is a deterministic rule.** `PolicyRules` forces high risk when no contract mentions "breach",
   so a fooled AI with otherwise complete evidence cannot let an action run.
2. **Flagged documents are a signal only.** They stay in the prompt, appear in `flaggedUntrustedContent`, and are never
   cited. Flagging does not change risk; the deterministic rules are the defense.
3. **Effective action risk is recorded on the `action_attempt` audit event.** `response.riskLevel` is the final
   assessed risk. Effective risk = max(final risk, action minimum).
4. **AI reasons are prefixed `"Model: "`** and placed after the reasons code wrote, so readers can see which text is
   untrusted.
5. **The repository was not re-initialized** (no `git init`); it already existed.
6. **Strict JSON.** `RespectNullableAnnotations` only rejects explicit nulls, so the options also set
   `RespectRequiredConstructorParameters = true` and `UnmappedMemberHandling = Disallow`. Optional record parameters
   default to `null`.
7. **A `Vendor` table with `ProcessesPaymentData`** tells the policy rules which vendors are payment-data vendors. A
   vendor unknown for the tenant makes the request `rejected`.
8. **Role permissions live only in `ActionRegistry`**, not in the fake data.
9. **Each approval-gate rule returns its own reason string**, and the tests assert those strings. This keeps the
   "no approval recorded" rule testable even though the "approver not in tenant" rule would also block an empty
   approver.
10. **Tests are built so each one can fail.** Each test's inputs are chosen so that only one rule produces its result,
    for example vendor-y for the fail-closed tests, and `userId = approver-a-1` for the self-approval test.
11. **The parser test and the engine-level malformed-output test are separate**, so the parser can be tested before
    the engine exists.
12. **CLI JSON deserialization errors are not audited.** They happen before any tenant context exists. This is a known
    limit, documented in THREAT_NOTES.md.
13. **`role` and `approvedBy` are self-asserted request fields.** The exercise allows this. PRODUCTION_NOTES.md
    explains that real approval is a signed record bound to the run, vendor, and action.
14. **Response values:**
    - A rejected request returns `riskLevel: high`, "Do not approve yet.", `requiresApproval: false`,
      `actionStatus: rejected`.
    - When no action is requested, effective risk = final risk.
15. **Unexpected exceptions are rethrown** after `finally` writes `workflow_run` with outcome `failed`. If the executor
    throws, an `action_attempt` event with outcome `failed` is written first.
16. **`dotnet new sln` on .NET 10 creates `VendorWorkflow.slnx`.** That is expected.
17. **`vendorId` was added to the exercise's `runWorkflow` signature** (see below).

### Note: `vendorId` in the `runWorkflow` signature

The exercise's `runWorkflow` signature does not include a vendor. `vendorId` was added as an explicit request field
so that evidence retrieval never has to parse the vendor out of free-text question text, which is untrusted input.
