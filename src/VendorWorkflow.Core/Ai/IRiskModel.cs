using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Core.Ai;

// The only AI seam. Returns raw JSON text, which is untrusted until RiskAssessmentParser validates it.
public interface IRiskModel
{
    string Complete(RiskModelInput input);
}
