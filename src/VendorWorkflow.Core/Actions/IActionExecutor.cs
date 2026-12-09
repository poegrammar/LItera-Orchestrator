using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Actions;

public interface IActionExecutor
{
    ActionResult Execute(ActionRequest request);
}
