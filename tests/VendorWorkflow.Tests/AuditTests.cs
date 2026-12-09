using VendorWorkflow.Core.Audit;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests;

public class AuditTests
{
    private static AuditEvent MakeEvent(AuditEventType type) =>
        new(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, "tenant-a", "user-a-1", "compliance_officer",
            type, null, AuditOutcome.Completed, RiskLevel.High, [], [], null, AuditHasher.Sha256Hex("q"));

    [Fact]
    public void Append_PreservesOrder()
    {
        var log = new InMemoryAuditLog();
        var first = MakeEvent(AuditEventType.WorkflowRun);
        var second = MakeEvent(AuditEventType.ActionAttempt);

        log.Append(first);
        log.Append(second);

        Assert.Equal(first, log.Events[0]);
        Assert.Equal(second, log.Events[1]);
    }

    [Fact]
    public void Events_IsSnapshot_NotLiveList()
    {
        var log = new InMemoryAuditLog();
        log.Append(MakeEvent(AuditEventType.WorkflowRun));

        var snapshot = log.Events;
        log.Append(MakeEvent(AuditEventType.ActionAttempt));

        Assert.Single(snapshot);
        Assert.Equal(2, log.Events.Count);
    }

    [Fact]
    public void Sha256Hex_KnownVector()
    {
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", AuditHasher.Sha256Hex("abc"));
    }
}
