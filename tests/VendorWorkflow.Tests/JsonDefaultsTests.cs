using System.Text.Json;
using VendorWorkflow.Core.Json;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests;

public class JsonDefaultsTests
{
    [Fact]
    public void Enums_SerializeAsSnakeCase()
    {
        Assert.Equal("\"soc2_report\"", JsonSerializer.Serialize(EvidenceKind.Soc2Report, JsonDefaults.Options));
        Assert.Equal("\"data_retention_schedule\"", JsonSerializer.Serialize(EvidenceKind.DataRetentionSchedule, JsonDefaults.Options));
        Assert.Equal("\"blocked_pending_approval\"", JsonSerializer.Serialize(ActionStatus.BlockedPendingApproval, JsonDefaults.Options));
        Assert.Equal("\"high\"", JsonSerializer.Serialize(RiskLevel.High, JsonDefaults.Options));
    }

    [Fact]
    public void Request_WithoutOptionalFields_Deserializes()
    {
        const string json = """
            {"tenantId":"tenant-a","userId":"user-a-1","role":"analyst","question":"q","vendorId":"vendor-x"}
            """;

        var request = JsonSerializer.Deserialize<WorkflowRequest>(json, JsonDefaults.Options);

        Assert.NotNull(request);
        Assert.Null(request.RequestedAction);
        Assert.Null(request.ApprovedBy);
    }

    [Fact]
    public void Request_NullRequiredField_Throws()
    {
        const string json = """
            {"tenantId":null,"userId":"user-a-1","role":"analyst","question":"q","vendorId":"vendor-x"}
            """;

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<WorkflowRequest>(json, JsonDefaults.Options));
    }

    [Fact]
    public void Request_MissingRequiredField_Throws()
    {
        const string json = """
            {"userId":"user-a-1","role":"analyst","question":"q","vendorId":"vendor-x"}
            """;

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<WorkflowRequest>(json, JsonDefaults.Options));
    }

    [Fact]
    public void Request_UnknownField_Throws()
    {
        const string json = """
            {"tenantId":"tenant-a","userId":"user-a-1","role":"analyst","question":"q","vendorId":"vendor-x","isAdmin":true}
            """;

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<WorkflowRequest>(json, JsonDefaults.Options));
    }
}
