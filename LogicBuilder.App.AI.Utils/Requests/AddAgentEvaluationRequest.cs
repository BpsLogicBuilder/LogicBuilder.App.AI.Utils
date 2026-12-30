using System.Diagnostics.CodeAnalysis;

namespace LogicBuilder.App.AI.Utils.Requests
{
    [ExcludeFromCodeCoverage]
    public class AddAgentEvaluationRequest(string flowName) : IRequest
    {
        public string FlowName { get; } = flowName;
    }
}
