using AutoMapper;
using Azure.AI.Projects;
using Azure.AI.Projects.Evaluation;
using Azure.Core;
using LogicBuilder.App.AI.Utils.Builders;
using LogicBuilder.App.AI.Utils.Mapping;
using LogicBuilder.App.AI.Utils.Parameters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace LogicBuilder.App.AI.Utils.Tests
{
    public class AgentCreatorUtilsTest
    {
        private readonly Mock<IConfiguration> configurationMock = new();
        private readonly Mock<IMapper> mapperMock = new();
        private readonly Mock<IServiceProvider> serviceProviderMock = new();

        [Fact]
        public void CreateAgent_Throws_WhenEndpointConfigIsMissing()
        {

            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns((string?)null);

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);
            var agentParameters = new AgentParameters("agent", "model", "instructions", []);

            var ex = Assert.Throws<InvalidOperationException>(() => AgentCreatorUtils.CreateAgent(creator, agentParameters));

            Assert.Equal("Missing Foundry Endpoint config.", ex.Message);
            mapperMock.Verify(m => m.Map<AgentBuilder>
            (
                It.IsAny<object>(),
                It.IsAny<Action<IMappingOperationOptions<object, AgentBuilder>>>()),
                Times.Never
            );
        }

        [Fact]
        public void CreateAgent_Throws_WhenEndpointConfigIsEmpty()
        {
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns("");

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);
            var agentParameters = new AgentParameters("agent", "model", "instructions", []);

            Assert.Throws<InvalidOperationException>(() => AgentCreatorUtils.CreateAgent(creator, agentParameters));
        }

        [Fact]
        public void CreateAgent_PassesAgentParametersAndProjectClient_ToMapper()
        {
            const string endpoint = "https://fake-foundry-endpoint.services.ai.azure.com/api/projects/fake-project";
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns(endpoint);

            var agentParameters = new AgentParameters("agent-name", "gpt-test-model", "test-instructions", []);

            object? capturedSource = null;
            AIProjectClient? capturedClient = null;

            mapperMock
                .Setup(m => m.Map<AgentBuilder>(It.IsAny<object>(), It.IsAny<Action<IMappingOperationOptions<object, AgentBuilder>>>()))
                .Returns((object source, Action<IMappingOperationOptions<object, AgentBuilder>> opts) =>
                {
                    capturedSource = source;

                    var options = new FakeMappingOperationOptions();
                    opts(options);

                    capturedClient = options.Items[MappingConstants.AI_PROJECT_CLIENT_CONTEXT] as AIProjectClient;

                    return new AgentBuilder(new TestProjectClient().Client, "agent-name", "gpt-test-model", "test-instructions", []);
                });

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);

            var result = AgentCreatorUtils.CreateAgent(creator, agentParameters);
            Assert.NotNull(result);

            Assert.Same(agentParameters, capturedSource);
            Assert.NotNull(capturedClient);
            mapperMock.Verify(m => m.Map<AgentBuilder>(agentParameters, It.IsAny<Action<IMappingOperationOptions<object, AgentBuilder>>>()), Times.Once);
        }

        [Fact]
        public void CreateAgent_ReturnsResultOf_AgentBuilderBuild()
        {
            const string endpoint = "https://fake-foundry-endpoint.services.ai.azure.com/api/projects/fake-project";
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns(endpoint);

            var agentParameters = new AgentParameters("agent-name", "gpt-test-model", "test-instructions", []);

            mapperMock
                .Setup(m => m.Map<AgentBuilder>(It.IsAny<object>(), It.IsAny<Action<IMappingOperationOptions<object, AgentBuilder>>>()))
                .Returns((object source, Action<IMappingOperationOptions<object, AgentBuilder>> opts) =>
                {
                    var options = new FakeMappingOperationOptions();
                    opts(options);

                    Assert.IsType<AIProjectClient>(options.Items[MappingConstants.AI_PROJECT_CLIENT_CONTEXT], exactMatch: false);

                    return new AgentBuilder(new TestProjectClient().Client, "agent-name", "gpt-test-model", "test-instructions", []);
                });

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);

            var result = AgentCreatorUtils.CreateAgent(creator, agentParameters);

            Assert.NotNull(result);
        }

        [Fact]
        public async Task CreateAgentEvaluationRule_Throws_WhenEndpointConfigIsMissing()
        {
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns((string?)null);

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);
            var ruleParameters = CreateAgentEvaluationRuleParameters();

            var ex = Assert.Throws<InvalidOperationException>(() => AgentCreatorUtils.CreateAgentEvaluationRule(creator, ruleParameters));

            Assert.Equal("Missing Foundry Endpoint config.", ex.Message);
            mapperMock.Verify(m => m.Map<AgentEvaluationRuleBuilder>
            (
                It.IsAny<object>(),
                It.IsAny<Action<IMappingOperationOptions<object, AgentEvaluationRuleBuilder>>>()),
                Times.Never
            );
        }

        [Fact]
        public async Task CreateAgentEvaluationRule_Throws_WhenEndpointConfigIsEmpty()
        {
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns("");

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);

            Assert.Throws<InvalidOperationException>(() => AgentCreatorUtils.CreateAgentEvaluationRule(creator, CreateAgentEvaluationRuleParameters()));
        }

        [Fact]
        public async Task CreateAgentEvaluationRule_PassesParametersProjectClientAndLogger_ToMapper()
        {
            const string endpoint = "https://fake-foundry-endpoint.services.ai.azure.com/api/projects/fake-project";
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns(endpoint);

            var ruleParameters = CreateAgentEvaluationRuleParameters();
            var logger = Mock.Of<ILogger<AgentEvaluationRuleBuilder>>();
            serviceProviderMock.Setup(p => p.GetService(typeof(ILogger<AgentEvaluationRuleBuilder>))).Returns(logger);

            object? capturedSource = null;
            AIProjectClient? capturedClient = null;
            ILogger<AgentEvaluationRuleBuilder>? capturedLogger = null;

            mapperMock
                .Setup(m => m.Map<AgentEvaluationRuleBuilder>(It.IsAny<object>(), It.IsAny<Action<IMappingOperationOptions<object, AgentEvaluationRuleBuilder>>>()))
                .Returns((object source, Action<IMappingOperationOptions<object, AgentEvaluationRuleBuilder>> opts) =>
                {
                    capturedSource = source;

                    var options = new FakeAgentEvaluationRuleMappingOperationOptions();
                    opts(options);

                    capturedClient = options.Items[MappingConstants.AI_PROJECT_CLIENT_CONTEXT] as AIProjectClient;
                    capturedLogger = options.Items[MappingConstants.AGENT_EVALUATION_RULEBUILDER_LOGGER] as ILogger<AgentEvaluationRuleBuilder>;

                    return CreateAgentEvaluationRuleBuilder(logger, ruleParameters);
                });

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);

            AgentCreatorUtils.CreateAgentEvaluationRule(creator, ruleParameters);

            Assert.Same(ruleParameters, capturedSource);
            Assert.NotNull(capturedClient);
            Assert.Same(logger, capturedLogger);
            mapperMock.Verify(m => m.Map<AgentEvaluationRuleBuilder>(ruleParameters, It.IsAny<Action<IMappingOperationOptions<object, AgentEvaluationRuleBuilder>>>()), Times.Once);
        }

        [Fact]
        public async Task CreateAgentEvaluationRule_CompletesAgentEvaluationRuleBuilderTask()
        {
            const string endpoint = "https://fake-foundry-endpoint.services.ai.azure.com/api/projects/fake-project";
            configurationMock.Setup(c => c["AZURE_AI_FOUNDRY_PROJECT_ENDPOINT"]).Returns(endpoint);

            var ruleParameters = CreateAgentEvaluationRuleParameters();
            var logger = Mock.Of<ILogger<AgentEvaluationRuleBuilder>>();
            serviceProviderMock.Setup(p => p.GetService(typeof(ILogger<AgentEvaluationRuleBuilder>))).Returns(logger);

            mapperMock
                .Setup(m => m.Map<AgentEvaluationRuleBuilder>(It.IsAny<object>(), It.IsAny<Action<IMappingOperationOptions<object, AgentEvaluationRuleBuilder>>>()))
                .Returns((object source, Action<IMappingOperationOptions<object, AgentEvaluationRuleBuilder>> opts) =>
                {
                    var options = new FakeAgentEvaluationRuleMappingOperationOptions();
                    opts(options);

                    Assert.IsType<AIProjectClient>(options.Items[MappingConstants.AI_PROJECT_CLIENT_CONTEXT], exactMatch: false);
                    Assert.Same(logger, options.Items[MappingConstants.AGENT_EVALUATION_RULEBUILDER_LOGGER]);

                    return CreateAgentEvaluationRuleBuilder(logger, ruleParameters);
                });

            var creator = new AgentCreator(configurationMock.Object, mapperMock.Object, serviceProviderMock.Object);

            AgentCreatorUtils.CreateAgentEvaluationRule(creator, ruleParameters);
        }

        private static AgentEvaluationRuleBuilderParameters CreateAgentEvaluationRuleParameters() => new
        (
            "agent-name",
            [],
            "rule-123",
            "test evaluation rule",
            "Continuous Eval - agent-name"
        );

        private static AgentEvaluationRuleBuilder CreateAgentEvaluationRuleBuilder(
            ILogger<AgentEvaluationRuleBuilder> logger,
            AgentEvaluationRuleBuilderParameters parameters)
        {
            var rules = new Mock<EvaluationRules>();
            var existingRule = AzureAIProjectsModelFactory.EvaluationRule(
                "rule-123", "old name", "old description",
                new ContinuousEvaluationRuleAction("existing-eval"), null,
                EvaluationRuleEventType.ResponseCompleted, true, null);

            rules.Setup(r => r.GetAsync(parameters.EvaluationRuleId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ClientResult.FromOptionalValue(existingRule, Mock.Of<PipelineResponse>())!);
            rules.Setup(r => r.CreateOrUpdateAsync(parameters.EvaluationRuleId, It.IsAny<EvaluationRule>(), It.IsAny<FoundryFeaturesOptInKeys?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ClientResult.FromValue(existingRule, Mock.Of<PipelineResponse>()));

            var projectClient = new Mock<AIProjectClient>(
                new Uri("https://example.test/api/projects/test"),
                new Azure.Identity.DefaultAzureCredential())
            { CallBase = true };
            projectClient.SetupGet(c => c.EvaluationRules).Returns(rules.Object);

            return new AgentEvaluationRuleBuilder
            (
                logger,
                projectClient.Object,
                parameters.TargetAgentName,
                [],
                parameters.EvaluationRuleId,
                parameters.EvaluationRuleDescription,
                parameters.EvaluationDisplayName
            );
        }

        // Minimal fake implementation used to capture the Items dictionary populated by
        // AgentCreator's mapping options callback (AutoMapper's concrete options type is
        // not directly instantiable without going through the real mapping pipeline).
        private sealed class FakeAgentEvaluationRuleMappingOperationOptions : IMappingOperationOptions<object, AgentEvaluationRuleBuilder>
        {
            public Dictionary<string, object> Items { get; } = [];

            public Func<Type, object> ServiceCtor => throw new NotImplementedException();

            public object State { get => null!; set { /*used for testing*/} }

            Dictionary<string, object> IMappingOperationOptions.Items => Items;

            public void BeforeMap(Action<object, AgentEvaluationRuleBuilder> beforeFunction)
            {
            }

            public void AfterMap(Action<object, AgentEvaluationRuleBuilder> afterFunction)
            {
            }

            public void ConstructServicesUsing(Func<Type, object> constructor)
            {
                throw new NotImplementedException();
            }

            public void BeforeMap(Action<object, object> beforeFunction)
            {
                throw new NotImplementedException();
            }

            public void AfterMap(Action<object, object> afterFunction)
            {
                throw new NotImplementedException();
            }
        }

        // Minimal fake implementation used to capture the Items dictionary populated by
        // AgentCreator's mapping options callback (AutoMapper's concrete options type is
        // not directly instantiable without going through the real mapping pipeline).
        private sealed class FakeMappingOperationOptions : IMappingOperationOptions<object, AgentBuilder>
        {
            public Dictionary<string, object> Items { get; } = [];

            public Func<Type, object> ServiceCtor => throw new NotImplementedException();

            public object State { get => null!; set { /*used for testing*/} }

            Dictionary<string, object> IMappingOperationOptions.Items => Items;

            public void BeforeMap(Action<object, AgentBuilder> beforeFunction)
            {
            }

            public void AfterMap(Action<object, AgentBuilder> afterFunction)
            {
            }

            public void ConstructServicesUsing(Func<Type, object> constructor)
            {
                throw new NotImplementedException();
            }

            public void BeforeMap(Action<object, object> beforeFunction)
            {
                throw new NotImplementedException();
            }

            public void AfterMap(Action<object, object> afterFunction)
            {
                throw new NotImplementedException();
            }
        }

        public class ApiKeyTokenCredential(string apiKey) : TokenCredential
        {
            private readonly string _apiKey = apiKey;

            public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
                => new(_apiKey, DateTimeOffset.MaxValue);

            public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
                => new(new AccessToken(_apiKey, DateTimeOffset.MaxValue));
        }
    }
}
