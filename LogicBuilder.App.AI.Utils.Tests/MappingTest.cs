using AutoMapper;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.Identity;
using LogicBuilder.App.AI.Utils.Builders;
using LogicBuilder.App.AI.Utils.Builders.Structures;
using LogicBuilder.App.AI.Utils.Mapping;
using LogicBuilder.App.AI.Utils.Parameters;
using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics.CodeAnalysis;

namespace LogicBuilder.App.AI.Utils.Tests
{
    public class MappingTest
    {
        static MappingTest()
        {
            InitializeMapperConfiguration();
        }

        public MappingTest()
        {
            Initialize();
        }

        private IServiceProvider serviceProvider;

        [Fact]
        public void TestAgentMapping()
        {
            //arrange
            var testClient = new TestProjectClient();
            AIProjectClient projectClient = testClient.Client;

            AgentParameters agentParameters = new
            (
                "AgentName",
                "gpt-5.2",
                "You are a helpful AI assistant for Contoso, specializing in outdoor camping and hiking products. \r\nYou must ALWAYS search the knowledge base to answer questions about our products or product \r\ncatalog. Provide detailed, accurate information and always cite your sources.\r\nIf you don't find relevant information in the knowledge base, say so clearly.",
                [
                    new McpToolParameters("GreetingTool", "http://www.microsoft.com", true),
                    new McpToolParameters("kb-knowledgebase576-3r10c", "http://www.google.com", true),
                    new WebSearchToolParameters()
                ]
            );
            IMapper mapper = serviceProvider.GetRequiredService<IMapper>();

            //act
            AgentBuilder agentBuilder = mapper.Map<AgentBuilder>
            (
                agentParameters,
                opts => opts.Items[MappingConstants.AI_PROJECT_CLIENT_CONTEXT] = projectClient
            );
            AIAgent agent = agentBuilder.Build();

            //assert
            Assert.Equal("AgentName", agentBuilder.AgentName);
            Assert.Equal("gpt-5.2", agentBuilder.Model);
            Assert.Equal(3, agentBuilder.Tools.Count);
            Assert.Equal("AgentName", agent.Name);
            var invocation = Assert.Single(testClient.Administration.Invocations);
            Assert.Equal("AgentName", invocation.Arguments[0]);
            var options = Assert.IsType<ProjectsAgentVersionCreationOptions>(invocation.Arguments[1]);
            var definition = Assert.IsType<DeclarativeAgentDefinition>(options.Definition);
            Assert.Equal(agentParameters.Model, definition.Model);
            Assert.Equal(agentParameters.Instructions, definition.Instructions);
            Assert.Equal(3, definition.Tools.Count);
        }

        [Fact]
        public void TestAgentEvaluationRuleBuilderParametersMapping()
        {
            //arrange
            var criteriaParameters = new EvaluationCriteriaParameters
            (
                "azure_ai_evaluator",
                "Relevance",
                "relevance",
                new EvaluatorInitializationArgumentsParameters("gpt-4.1")
            );
            var ruleParameters = new AgentEvaluationRuleBuilderParameters
            (
                "SupportAgent",
                [criteriaParameters],
                "rule-123",
                "Evaluate support responses",
                "Continuous Eval - SupportAgent"
            );
            IMapper mapper = serviceProvider.GetRequiredService<IMapper>();
            AIProjectClient projectClient = new(endpoint: new Uri("http://www.google.com"), tokenProvider: new DefaultAzureCredential());

            //act
            AgentEvaluationRuleBuilder ruleBuilder = mapper.Map<AgentEvaluationRuleBuilder>
            (
                ruleParameters,
                opts =>
                {
                    opts.Items[MappingConstants.AI_PROJECT_CLIENT_CONTEXT] = projectClient;
                    opts.Items[MappingConstants.AGENT_EVALUATION_RULEBUILDER_LOGGER] =
                        NullLogger<AgentEvaluationRuleBuilder>.Instance;
                }
            );

            //assert
            Assert.Equal("SupportAgent", GetPrivateField<string>(ruleBuilder, "targetAgentName"));
            Assert.Equal("rule-123", GetPrivateField<string>(ruleBuilder, "evaluationRuleId"));
            Assert.Equal("Evaluate support responses", GetPrivateField<string>(ruleBuilder, "evaluationRuleDescription"));
            Assert.Equal("Continuous Eval - SupportAgent", GetPrivateField<string>(ruleBuilder, "evaluationDisplayName"));

            var criteria = Assert.IsType<List<EvaluationCriteria>>(GetPrivateField<List<EvaluationCriteria>>(ruleBuilder, "evaluationCriteria"));
            EvaluationCriteria criterion = Assert.Single(criteria);
            Assert.Equal("azure_ai_evaluator", criterion.Type);
            Assert.Equal("Relevance", criterion.Name);
            Assert.Equal("relevance", criterion.EvaluatorName);
            Assert.Equal("gpt-4.1", criterion.EvaluatorInitializationArguments.JudgeModelDeployment);
        }

        [Fact]
        public void TestEvaluationCriteriaParametersMapping()
        {
            //arrange
            var criteriaParameters = new EvaluationCriteriaParameters
            (
                "azure_ai_evaluator",
                "Groundedness",
                "groundedness",
                new EvaluatorInitializationArgumentsParameters("gpt-4.1-mini")
            );
            IMapper mapper = serviceProvider.GetRequiredService<IMapper>();

            //act
            EvaluationCriteria criteria = mapper.Map<EvaluationCriteria>(criteriaParameters);

            //assert
            Assert.Equal("azure_ai_evaluator", criteria.Type);
            Assert.Equal("Groundedness", criteria.Name);
            Assert.Equal("groundedness", criteria.EvaluatorName);
            Assert.NotNull(criteria.EvaluatorInitializationArguments);
            Assert.Equal("gpt-4.1-mini", criteria.EvaluatorInitializationArguments.JudgeModelDeployment);
        }

        [Fact]
        public void TestEvaluatorInitializationArgumentsParametersMapping()
        {
            //arrange
            var initializationParameters = new EvaluatorInitializationArgumentsParameters("gpt-5-mini");
            IMapper mapper = serviceProvider.GetRequiredService<IMapper>();

            //act
            EvaluatorInitializationArguments initializationArguments =
                mapper.Map<EvaluatorInitializationArguments>(initializationParameters);

            //assert
            Assert.Equal("gpt-5-mini", initializationArguments.JudgeModelDeployment);
        }

        private static T GetPrivateField<T>(object instance, string fieldName)
        {
            var field = instance.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(field);
            return Assert.IsType<T>(field.GetValue(instance));
        }

        [MemberNotNull(nameof(MapperConfiguration))]
        private static void InitializeMapperConfiguration()
        {
            MapperConfiguration ??= new(
                cfg =>
                {
                    cfg.AddProfile<ParametersToBuilderMappingProfile>();
                },
                NullLoggerFactory.Instance
            );
        }

        static MapperConfiguration MapperConfiguration;

        [MemberNotNull(nameof(serviceProvider))]
        private void Initialize()
        {
            serviceProvider = new ServiceCollection()
                .AddSingleton<AutoMapper.IConfigurationProvider>
                (
                    MapperConfiguration
                )
                .AddTransient<IMapper>(sp => new Mapper(sp.GetRequiredService<AutoMapper.IConfigurationProvider>(), sp.GetService))
                .BuildServiceProvider();
        }
    }
}
