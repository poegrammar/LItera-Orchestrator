using System.Text.Json.Serialization;

namespace VendorWorkflow.Core.Models;

public enum RiskLevel { Low = 0, Medium = 1, High = 2 }

public enum ActionStatus { NotRequested, Executed, BlockedPendingApproval, Forbidden, Rejected }

public enum EvidenceKind
{
    [JsonStringEnumMemberName("policy")] Policy,
    [JsonStringEnumMemberName("contract")] Contract,
    [JsonStringEnumMemberName("soc2_report")] Soc2Report,
    [JsonStringEnumMemberName("data_retention_schedule")] DataRetentionSchedule,
    [JsonStringEnumMemberName("vendor_note")] VendorNote,
}

public enum Role { Analyst, ComplianceOfficer }

public enum AuditEventType { WorkflowRun, ActionAttempt }

public enum AuditOutcome { Completed, Rejected, Failed, NotRequested, Executed, BlockedPendingApproval, Forbidden }

public static class RiskLevels
{
    public static RiskLevel Max(RiskLevel a, RiskLevel b) => (RiskLevel)Math.Max((int)a, (int)b);
}

public static class EvidenceKinds
{
    public static string ToWireName(EvidenceKind kind) => kind switch
    {
        EvidenceKind.Policy => "policy",
        EvidenceKind.Contract => "contract",
        EvidenceKind.Soc2Report => "soc2_report",
        EvidenceKind.DataRetentionSchedule => "data_retention_schedule",
        EvidenceKind.VendorNote => "vendor_note",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
