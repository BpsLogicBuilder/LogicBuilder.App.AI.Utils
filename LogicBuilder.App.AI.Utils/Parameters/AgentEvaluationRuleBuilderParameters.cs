using LogicBuilder.App.AI.Utils.Parameters.Interfaces;
using System.Collections.Generic;

namespace LogicBuilder.App.AI.Utils.Parameters
{
    public class AgentEvaluationRuleBuilderParameters(
        string targetAgentName,
        List<EvaluationCriteriaParameters> evaluationCriteria,
        string evaluationRuleId,
        string evaluationRuleDescription,
        string evaluationDisplayName) : IAgentEvaluationRuleBuilderParameters
    {
        public string TargetAgentName { get; } = targetAgentName;
        public List<EvaluationCriteriaParameters> EvaluationCriteria { get; } = evaluationCriteria;
        public string EvaluationRuleId { get; } = evaluationRuleId;
        public string EvaluationRuleDescription { get; } = evaluationRuleDescription;
        public string EvaluationDisplayName{ get; } = evaluationDisplayName;
    }
}
