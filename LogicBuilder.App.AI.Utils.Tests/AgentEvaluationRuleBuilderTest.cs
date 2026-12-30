using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using Azure.AI.Projects.Evaluation;
using Azure.Identity;
using LogicBuilder.App.AI.Utils.Builders;
using LogicBuilder.App.AI.Utils.Builders.Structures;
using Microsoft.Extensions.Logging;
using Moq;
using OpenAI.Evals;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;

#pragma warning disable OPENAI001 // EvaluationClient is in preview

namespace LogicBuilder.App.AI.Utils.Tests
{
    public class AgentEvaluationRuleBuilderTest
    {
        private const string AgentName = "test-agent";
        private const string RuleId = "test-rule";
        private const string Description = "test description";
        private const string DisplayName = "Continuous Eval - test-agent";
        private readonly Mock<EvaluationRules> rules = new();
        private readonly Mock<ProjectOpenAIClient> openAI = new();
        private readonly Mock<EvaluationClient> evaluations = new();
        private readonly Mock<ILogger<AgentEvaluationRuleBuilder>> logger = new();
        private readonly Mock<AIProjectClient> project = new(
            new Uri("https://example.test/api/projects/test"), new DefaultAzureCredential()) { CallBase = true };
        private readonly List<EvaluationCriteria> criteria =
        [
            new EvaluationCriteria
            {
                Type = "azure_ai_evaluator",
                Name = "quality",
                EvaluatorName = "builtin.quality",
                EvaluatorInitializationArguments = new() { JudgeModelDeployment = "judge-model" }
            }
        ];

        public AgentEvaluationRuleBuilderTest()
        {
            project.SetupGet(c => c.EvaluationRules).Returns(rules.Object);
            project.SetupGet(c => c.ProjectOpenAIClient).Returns(openAI.Object);
            openAI.Setup(c => c.GetEvaluationClient()).Returns(evaluations.Object);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AddContinuousEvaluationRuleAsync_ReusesExistingEvaluation(bool informationEnabled)
        {
            logger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(informationEnabled);
            SetupExistingRule(ExistingRule(new ContinuousEvaluationRuleAction("existing-eval")));
            var submitted = CaptureSubmittedRule();

            await CreateBuilder().AddContinuousEvaluationRuleAsync();

            AssertSubmittedRule(submitted(), "existing-eval");
            rules.Verify(c => c.GetAsync(RuleId, It.IsAny<CancellationToken>()), Times.Once);
            rules.Verify(c => c.CreateOrUpdateAsync(RuleId, It.IsAny<EvaluationRule>(), It.IsAny<FoundryFeaturesOptInKeys?>(), It.IsAny<CancellationToken>()), Times.Once);
            openAI.Verify(c => c.GetEvaluationClient(), Times.Never);
            VerifyLog(LogLevel.Information, "Reusing evaluation existing-eval from rule test-rule.", informationEnabled ? Times.Once() : Times.Never());
            VerifyLog(LogLevel.Information, "Continuous evaluation rule active: returned-rule -> Agent: test-agent", informationEnabled ? Times.Once() : Times.Never());
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AddContinuousEvaluationRuleAsync_CreatesEvaluationWhenLookupThrows(bool informationEnabled)
        {
            logger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(informationEnabled);
            var lookupError = new InvalidOperationException("lookup failed");
            rules.Setup(c => c.GetAsync(RuleId, It.IsAny<CancellationToken>())).ThrowsAsync(lookupError);
            string? request = null;
            SetupEvaluationResponse("{\"id\":\"new-eval\"}", content => request = ReadContent(content));
            var submitted = CaptureSubmittedRule();

            await CreateBuilder().AddContinuousEvaluationRuleAsync();

            AssertSubmittedRule(submitted(), "new-eval");
            Assert.NotNull(request);
            using JsonDocument document = JsonDocument.Parse(request);
            JsonElement root = document.RootElement;
            Assert.Equal("Continuous Eval - test-agent", root.GetProperty("name").GetString());
            Assert.Equal("azure_ai_source", root.GetProperty("data_source_config").GetProperty("type").GetString());
            Assert.Equal("responses", root.GetProperty("data_source_config").GetProperty("scenario").GetString());
            JsonElement criterion = Assert.Single(root.GetProperty("testing_criteria").EnumerateArray());
            Assert.Equal("azure_ai_evaluator", criterion.GetProperty("type").GetString());
            Assert.Equal("quality", criterion.GetProperty("name").GetString());
            Assert.Equal("builtin.quality", criterion.GetProperty("evaluator_name").GetString());
            Assert.Equal("judge-model", criterion.GetProperty("initialization_parameters").GetProperty("deployment_name").GetString());
            evaluations.Verify(c => c.CreateEvaluationAsync(It.IsAny<BinaryContent>(), It.IsAny<RequestOptions>()), Times.Once);
            rules.Verify(c => c.GetAsync(RuleId, It.IsAny<CancellationToken>()), Times.Once);
            rules.Verify(c => c.CreateOrUpdateAsync(RuleId, It.IsAny<EvaluationRule>(), It.IsAny<FoundryFeaturesOptInKeys?>(), It.IsAny<CancellationToken>()), Times.Once);
            VerifyLog(LogLevel.Error, "Evaluation rule test-rule does not exist; creating it.", informationEnabled ? Times.Once() : Times.Never(), lookupError);
        }

        [Fact]
        public async Task AddContinuousEvaluationRuleAsync_CreatesEvaluationWhenLookupReturnsNull()
        {
            SetupExistingRule(null);
            SetupEvaluationResponse("{\"id\":\"new-eval\"}");
            var submitted = CaptureSubmittedRule();

            await CreateBuilder().AddContinuousEvaluationRuleAsync();

            AssertSubmittedRule(submitted(), "new-eval");
            evaluations.Verify(c => c.CreateEvaluationAsync(It.IsAny<BinaryContent>(), It.IsAny<RequestOptions>()), Times.Once);
        }

        [Fact]
        public async Task AddContinuousEvaluationRuleAsync_SendsEmptyCriteriaArray()
        {
            criteria.Clear();
            SetupExistingRule(null);
            string? request = null;
            SetupEvaluationResponse("{\"id\":\"new-eval\"}", content => request = ReadContent(content));
            var submitted = CaptureSubmittedRule();

            await CreateBuilder().AddContinuousEvaluationRuleAsync();

            AssertSubmittedRule(submitted(), "new-eval");
            Assert.NotNull(request);
            using JsonDocument document = JsonDocument.Parse(request);
            Assert.Empty(document.RootElement.GetProperty("testing_criteria").EnumerateArray());
        }

        [Fact]
        public async Task AddContinuousEvaluationRuleAsync_RejectsNonContinuousRule()
        {
            SetupExistingRule(ExistingRule(AzureAIProjectsModelFactory.EvaluationRuleAction("other")));

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateBuilder().AddContinuousEvaluationRuleAsync());

            Assert.Equal("Rule 'test-rule' is not a continuous evaluation rule.", error.Message);
            VerifyNoCreation();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \t")]
        public async Task AddContinuousEvaluationRuleAsync_RejectsMissingExistingEvaluationId(string? evalId)
        {
            SetupExistingRule(ExistingRule(AzureAIProjectsModelFactory.ContinuousEvaluationRuleAction(evalId!, null, null)));

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateBuilder().AddContinuousEvaluationRuleAsync());

            Assert.Equal("Rule 'test-rule' has no linked evaluation ID.", error.Message);
            VerifyNoCreation();
        }

        [Theory]
        [InlineData("{\"id\":null}")]
        [InlineData("{}")]
        [InlineData("not-json")]
        public async Task AddContinuousEvaluationRuleAsync_RejectsInvalidEvaluationResponse(string response)
        {
            SetupExistingRule(null);
            SetupEvaluationResponse(response);

            var error = await Record.ExceptionAsync(() => CreateBuilder().AddContinuousEvaluationRuleAsync());

            if (response == "{\"id\":null}")
                Assert.Equal("Evaluation creation returned no evaluation ID.", Assert.IsType<InvalidOperationException>(error).Message);
            else if (response == "{}")
                Assert.IsType<KeyNotFoundException>(error);
            else
                Assert.IsType<JsonException>(error, exactMatch: false);
            VerifyNoRuleUpdate();
        }

        [Fact]
        public async Task AddContinuousEvaluationRuleAsync_PropagatesEvaluationCreationFailure()
        {
            SetupExistingRule(null);
            var expected = new InvalidOperationException("evaluation failed");
            evaluations.Setup(c => c.CreateEvaluationAsync(It.IsAny<BinaryContent>(), It.IsAny<RequestOptions>())).ThrowsAsync(expected);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateBuilder().AddContinuousEvaluationRuleAsync());

            Assert.Same(expected, error);
            VerifyNoRuleUpdate();
        }

        [Fact]
        public async Task AddContinuousEvaluationRuleAsync_PropagatesRuleUpdateFailure()
        {
            SetupExistingRule(ExistingRule(new ContinuousEvaluationRuleAction("existing-eval")));
            var expected = new InvalidOperationException("rule update failed");
            rules.Setup(c => c.CreateOrUpdateAsync(It.IsAny<string>(), It.IsAny<EvaluationRule>(), It.IsAny<FoundryFeaturesOptInKeys?>(), It.IsAny<CancellationToken>())).ThrowsAsync(expected);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateBuilder().AddContinuousEvaluationRuleAsync());

            Assert.Same(expected, error);
            openAI.Verify(c => c.GetEvaluationClient(), Times.Never);
        }

        private AgentEvaluationRuleBuilder CreateBuilder() => new(logger.Object, project.Object, AgentName, criteria, RuleId, Description, DisplayName);

        private static EvaluationRule ExistingRule(EvaluationRuleAction action, string id = RuleId) =>
            AzureAIProjectsModelFactory.EvaluationRule(id, "old name", "old description", action, null, EvaluationRuleEventType.ResponseCompleted, true, null);

        private void SetupExistingRule(EvaluationRule? rule) =>
            rules.Setup(c => c.GetAsync(RuleId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ClientResult.FromOptionalValue(rule, Mock.Of<PipelineResponse>())!);

        private void SetupEvaluationResponse(string json, Action<BinaryContent>? capture = null)
        {
            var response = new Mock<PipelineResponse>();
            response.SetupGet(r => r.Content).Returns(BinaryData.FromString(json));
            evaluations.Setup(c => c.CreateEvaluationAsync(It.IsAny<BinaryContent>(), It.IsAny<RequestOptions>()))
                .Callback<BinaryContent, RequestOptions>((content, options) => capture?.Invoke(content))
                .ReturnsAsync(ClientResult.FromResponse(response.Object));
        }

        private static string ReadContent(BinaryContent content)
        {
            using var stream = new MemoryStream();
            content.WriteTo(stream, default);
            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }

        private Func<EvaluationRule?> CaptureSubmittedRule()
        {
            EvaluationRule? submitted = null;
            rules.Setup(c => c.CreateOrUpdateAsync(It.IsAny<string>(), It.IsAny<EvaluationRule>(), It.IsAny<FoundryFeaturesOptInKeys?>(), It.IsAny<CancellationToken>()))
                .Callback<string, EvaluationRule, FoundryFeaturesOptInKeys?, CancellationToken>((id, rule, features, token) => submitted = rule)
                .ReturnsAsync(ClientResult.FromValue(ExistingRule(new ContinuousEvaluationRuleAction("returned-eval"), "returned-rule"), Mock.Of<PipelineResponse>()));
            return () => submitted;
        }

        private static void AssertSubmittedRule(EvaluationRule? rule, string evalId)
        {
            Assert.NotNull(rule);
            var action = Assert.IsType<ContinuousEvaluationRuleAction>(rule.Action);
            Assert.Equal(evalId, action.EvalId);
            Assert.Equal(100, action.MaxHourlyRuns);
            Assert.Equal(EvaluationRuleEventType.ResponseCompleted, rule.EventType);
            Assert.True(rule.Enabled);
            Assert.NotNull(rule.Filter);
            Assert.Equal(AgentName, rule.Filter.AgentName);
            Assert.Equal("Continuous Eval - test-agent", rule.DisplayName);
            Assert.Equal(Description, rule.Description);
        }

        private void VerifyNoCreation()
        {
            openAI.Verify(c => c.GetEvaluationClient(), Times.Never);
            VerifyNoRuleUpdate();
        }

        private void VerifyNoRuleUpdate() =>
            rules.Verify(c => c.CreateOrUpdateAsync(It.IsAny<string>(), It.IsAny<EvaluationRule>(), It.IsAny<FoundryFeaturesOptInKeys?>(), It.IsAny<CancellationToken>()), Times.Never);

        private void VerifyLog(LogLevel level, string text, Times times, Exception? exception = null)
        {
#pragma warning disable CA1873
            logger.Verify
            (
                l => l.Log(level, It.IsAny<EventId>(), It.Is<It.IsAnyType>((state, type) => state!.ToString()!.Contains(text)),
                exception, It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times
            );
#pragma warning restore CA1873
        }
    }
}
