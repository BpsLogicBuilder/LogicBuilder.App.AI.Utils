using Azure.AI.Projects.Agents;
using LogicBuilder.App.AI.Utils.Builders;
using Moq;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace LogicBuilder.App.AI.Utils.Tests
{
    public class AgentBuilderTest
    {
        [Fact]
        public void Build_UsesCreatedAgentVersion()
        {
            var client = new TestProjectClient();
            var version = ProjectsAgentsModelFactory.ProjectsAgentVersion(
                metadata: null, id: "returned-agent:42", name: "returned-agent", version: "42", description: null,
                createdAt: DateTimeOffset.UtcNow, definition: new DeclarativeAgentDefinition("model"));
            client.Administration
                .Setup(c => c.CreateAgentVersion(It.IsAny<string>(), It.IsAny<ProjectsAgentVersionCreationOptions>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(ClientResult.FromValue(version, Mock.Of<PipelineResponse>()));
            var builder = new AgentBuilder(client.Client, "requested-agent", "model", "instructions", []);

            var agent = builder.Build();

            Assert.Equal("returned-agent", agent.Name);
            client.Administration.Verify(c => c.CreateAgentVersion("requested-agent", It.IsAny<ProjectsAgentVersionCreationOptions>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public void Build_PropagatesVersionCreationFailure()
        {
            var client = new TestProjectClient();
            var error = new InvalidOperationException("Version creation failed");
            client.Administration
                .Setup(c => c.CreateAgentVersion(It.IsAny<string>(), It.IsAny<ProjectsAgentVersionCreationOptions>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Throws(error);
            var builder = new AgentBuilder(client.Client, "agent", "model", "instructions", []);

            Assert.Same(error, Assert.Throws<InvalidOperationException>(() => builder.Build()));
        }
    }
}
