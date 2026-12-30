using LogicBuilder.App.AI.Utils.Interfaces;
using LogicBuilder.App.AI.Utils.Requests;
using LogicBuilder.App.AI.Utils.Responses;
using System;

namespace LogicBuilder.App.AI.Utils
{
    public class AddAgentEvaluationFlowHelper(IFlowManager flowManager) : IAddAgentEvaluationFlowHelper
    {
        public AddAgentEvaluationResponse RunFlow(AddAgentEvaluationRequest flowRequest)
        {
            flowManager.FlowDataCache.Request = flowRequest;

            flowManager.Start(flowRequest.FlowName);

            if (flowManager.FlowDataCache.Response is ErrorResponse errorResponse)
                throw new InvalidOperationException(string.Join(Environment.NewLine, errorResponse.ErrorMessages));

            return (AddAgentEvaluationResponse)flowManager.FlowDataCache.Response!;//Response is never null - an ErrorResponse will alwasy be returned if the initial response is null.
        }
    }
}
