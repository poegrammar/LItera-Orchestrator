# Production notes (draft)

What would change before this ran against real tenants, real data and a real model.

- **Real authentication.** Take `tenantId`, `userId` and `role` from a verified identity token issued by the
  identity provider, not from the request body. Today all three are self-asserted request fields (design decision 13).

- **Approval as a signed, persisted record.** Replace the free-text `approvedBy` field with an approval record that is
  signed by the approver, stored durably, and bound to the specific run, vendor and action, so it cannot be replayed
  for a different vendor or action. The engine should verify the record rather than trust a name in the request.

- **A real LLM behind `IRiskModel`.** `IRiskModel` stays the only AI seam. A real implementation needs timeouts,
  bounded retries and a circuit breaker. Any timeout or error must still map to the existing fail-closed path
  (high risk, action not executed).

- **A durable, append-only audit store.** `InMemoryAuditLog` is lost when the process exits. Production needs a
  write-once store (for example append-only storage or a ledger table with no update/delete permission), with
  tamper evidence and a retention policy.

- **An idempotent executor.** The real action executor should use the `runId` (or an approval-record ID) as an
  idempotency key, so a retry after a timeout cannot apply the action twice.

- **Unaudited CLI parse failures (design decision 12).** Requests that fail JSON deserialization are rejected before
  any tenant context exists and are not audited. Behind a real API, authentication happens first, so these failures
  can be logged with the authenticated tenant and user (without the request body).
  
- **Rethrown exceptions (design decision 15).** Unexpected exceptions are rethrown after the `workflow_run` event is
  written with outcome `failed`. A production host needs a top-level handler that turns them into a generic error
  response and an alert, without exposing exception details to the caller.
