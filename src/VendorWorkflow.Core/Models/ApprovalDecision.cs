namespace VendorWorkflow.Core.Models;

public sealed record ApprovalDecision(ActionStatus Status, string Reason);
