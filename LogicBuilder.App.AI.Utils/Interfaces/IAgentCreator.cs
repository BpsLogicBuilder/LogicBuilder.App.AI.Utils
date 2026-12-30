using LogicBuilder.App.AI.Utils.Parameters;
using Microsoft.Agents.AI;
using System.Threading.Tasks;

namespace LogicBuilder.App.AI.Utils.Interfaces
{
    public interface IAgentCreator
    {
        AIAgent CreateAgent(AgentParameters agentParameters);
        Task CreateAgentEvaluationRule(AgentEvaluationRuleBuilderParameters agentEvaluationRuleBuilderParameters);
    }
}
