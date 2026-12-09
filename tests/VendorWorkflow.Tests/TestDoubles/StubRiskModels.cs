using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests.TestDoubles;

public sealed class FixedResponseRiskModel(string response) : IRiskModel
{
    public int CallCount { get; private set; }

    public string Complete(RiskModelInput input)
    {
        CallCount++;
        return response;
    }
}

public sealed class ThrowingRiskModel : IRiskModel
{
    public int CallCount { get; private set; }

    public string Complete(RiskModelInput input)
    {
        CallCount++;
        throw new InvalidOperationException("model down");
    }
}

public sealed class CountingRiskModel(IRiskModel inner) : IRiskModel
{
    public int CallCount { get; private set; }

    public string Complete(RiskModelInput input)
    {
        CallCount++;
        return inner.Complete(input);
    }
}
