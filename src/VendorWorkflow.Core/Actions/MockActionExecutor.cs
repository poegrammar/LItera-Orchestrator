using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Actions;

public sealed class MockActionExecutor : IActionExecutor
{
    private readonly List<ActionRequest> _executed = [];

    public IReadOnlyList<ActionRequest> Executed => _executed.ToArray();

    public ActionResult Execute(ActionRequest request)
    {
        _executed.Add(request);
        return new ActionResult(request.RunId, request.ActionName,
            "Mock: " + request.ActionName + " recorded for " + request.VendorId + ". No real system was changed.");
    }
}
