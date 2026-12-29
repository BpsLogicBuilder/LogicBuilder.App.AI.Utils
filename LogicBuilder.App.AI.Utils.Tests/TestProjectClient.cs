using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.Identity;
using Moq;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace LogicBuilder.App.AI.Utils.Tests
{
    internal sealed class TestProjectClient
    {
        public Mock<AgentAdministrationClient> Administration { get; } = new();
        public AIProjectClient Client { get; }

        public TestProjectClient()
        {
            var client = new Mock<AIProjectClient>(
                new Uri("https://example.test/api/projects/test"),
                new DefaultAzureCredential()) { CallBase = true };
            client.SetupGet(c => c.AgentAdministrationClient).Returns(Administration.Object);
            Administration
                .Setup(c => c.CreateAgentVersion(It.IsAny<string>(), It.IsAny<ProjectsAgentVersionCreationOptions>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns((string name, ProjectsAgentVersionCreationOptions options, string features, CancellationToken token) =>
                    ClientResult.FromValue(
                        ProjectsAgentsModelFactory.ProjectsAgentVersion(
                            metadata: null, id: $"{name}:1", name: name, version: "1", description: null,
                            createdAt: DateTimeOffset.UtcNow, definition: options.Definition),
                        Mock.Of<PipelineResponse>()));
            Client = client.Object;
        }
    }
}
