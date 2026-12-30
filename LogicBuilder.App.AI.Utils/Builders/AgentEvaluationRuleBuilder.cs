using Azure.AI.Projects;
using Azure.AI.Projects.Evaluation;
using LogicBuilder.App.AI.Utils.Builders.Interfaces;
using LogicBuilder.App.AI.Utils.Builders.Structures;
using Microsoft.Extensions.Logging;
using OpenAI.Evals;
using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace LogicBuilder.App.AI.Utils.Builders
{
    public class AgentEvaluationRuleBuilder(
        ILogger<AgentEvaluationRuleBuilder> logger,
        AIProjectClient projectClient,
        string targetAgentName,
        List<EvaluationCriteria> evaluationCriteria,
        string evaluationRuleId,
        string evaluationRuleDescription,
        string evaluationDisplayName) : IAgentEvaluationRuleBuilder
    {
        private readonly AIProjectClient projectClient = projectClient;
        private readonly string targetAgentName = targetAgentName;
        private readonly List<EvaluationCriteria> evaluationCriteria = evaluationCriteria;
        private readonly string evaluationRuleId = evaluationRuleId;
        private readonly string evaluationRuleDescription = evaluationRuleDescription;
        private readonly string evaluationDisplayName = evaluationDisplayName;
        private readonly ILogger<AgentEvaluationRuleBuilder> _logger = logger;

        public async Task AddContinuousEvaluationRuleAsync()
        {
            ContinuousEvaluationRuleAction continuousAction = new(await GetContinuousEvaluationId())
            {
                MaxHourlyRuns = 100
            };

            EvaluationRule continuousRule = new
            (
                action: continuousAction,
                eventType: EvaluationRuleEventType.ResponseCompleted,
                enabled: true
            )
            {
                Filter = new EvaluationRuleFilter(agentName: targetAgentName),
                DisplayName = evaluationDisplayName,
                Description = evaluationRuleDescription
            };

            EvaluationRule createdRule = await projectClient.EvaluationRules.CreateOrUpdateAsync
            (
                id: evaluationRuleId,
                evaluationRule: continuousRule
            );

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Continuous evaluation rule active: {RuleId} -> Agent: {AgentName}", createdRule.Id, targetAgentName);
            }
        }

        private async Task<string> GetContinuousEvaluationId()
        {
            EvaluationRule? existingRule = null;
            try
            {
                existingRule = await projectClient.EvaluationRules.GetAsync(
                    id: evaluationRuleId);
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogError(ex, "Evaluation rule {RuleId} does not exist; creating it. {Exception} ", evaluationRuleId, ex);
                }
            }


            string continuousEvaluationId;

            if (existingRule is not null)
            {
                if (existingRule.Action is not ContinuousEvaluationRuleAction action)
                    throw new InvalidOperationException($"Rule '{evaluationRuleId}' is not a continuous evaluation rule.");

                if (string.IsNullOrWhiteSpace(action.EvalId))
                    throw new InvalidOperationException($"Rule '{evaluationRuleId}' has no linked evaluation ID.");

                continuousEvaluationId = action.EvalId;

                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("Reusing evaluation {EvaluationId} from rule {RuleId}.", continuousEvaluationId, evaluationRuleId);
            }
            else
            {
#pragma warning disable OPENAI001 // EvaluationClient is in preview
                EvaluationClient evaluationClient = projectClient.ProjectOpenAIClient.GetEvaluationClient();
#pragma warning restore OPENAI001

                var evalConfig = new
                {
                    name = evaluationDisplayName,
                    data_source_config = new
                    {
                        type = "azure_ai_source",
                        scenario = "responses"
                    },
                    testing_criteria = evaluationCriteria.ToArray()
                };

                using BinaryContent content = BinaryContent.Create(BinaryData.FromObjectAsJson(evalConfig));
                ClientResult evalResult = await evaluationClient.CreateEvaluationAsync(content);

                using JsonDocument evalDoc = JsonDocument.Parse(evalResult.GetRawResponse().Content);
                continuousEvaluationId = evalDoc.RootElement.GetProperty("id").GetString() ?? throw new InvalidOperationException("Evaluation creation returned no evaluation ID.");
            }

            return continuousEvaluationId;
        }
    }
}
