using System.Diagnostics.CodeAnalysis;

namespace LogicBuilder.App.AI.Utils.Responses
{
    [ExcludeFromCodeCoverage]
    public class AddAgentEvaluationResponse : IResponse
    {
        public bool Success { get; set; }
    }
}
