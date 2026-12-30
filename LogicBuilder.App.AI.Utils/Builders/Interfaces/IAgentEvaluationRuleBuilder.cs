using System.Threading.Tasks;

namespace LogicBuilder.App.AI.Utils.Builders.Interfaces
{
    public interface IAgentEvaluationRuleBuilder
    {
        Task AddContinuousEvaluationRuleAsync();
    }
}
