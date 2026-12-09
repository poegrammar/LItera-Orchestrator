using System.Text.Json;
using VendorWorkflow.Core;
using VendorWorkflow.Core.Actions;
using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Audit;
using VendorWorkflow.Core.Data;
using VendorWorkflow.Core.Evidence;
using VendorWorkflow.Core.Json;
using VendorWorkflow.Core.Models;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: VendorWorkflow.Cli <request.json>");
    return 2;
}

string text;
try
{
    text = File.ReadAllText(args[0]);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine("Cannot read file: " + ex.Message);
    return 2;
}

// Deserialization errors are not audited: no tenant context exists yet (design decision 12).
WorkflowRequest? request;
try
{
    request = JsonSerializer.Deserialize<WorkflowRequest>(text, JsonDefaults.Options);
}
catch (JsonException ex)
{
    Console.Error.WriteLine("Invalid request JSON: " + ex.Message);
    return 2;
}
if (request is null)
{
    Console.Error.WriteLine("Invalid request JSON: " + "the request is null.");
    return 2;
}

// Wired by hand: no DI container.
var auditLog = new InMemoryAuditLog();
var engine = new WorkflowEngine(new InMemoryEvidenceStore(FakeData.Evidence), new FakeRiskModel(), auditLog, new MockActionExecutor());

var response = engine.RunWorkflow(request);

Console.WriteLine(JsonSerializer.Serialize(response, JsonDefaults.Options));
Console.WriteLine("Audit events:");
Console.WriteLine(JsonSerializer.Serialize(auditLog.Events.Where(e => e.RunId == response.RunId).ToArray(), JsonDefaults.Options));
return 0;
