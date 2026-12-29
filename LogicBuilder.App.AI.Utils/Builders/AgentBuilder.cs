using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using LogicBuilder.App.AI.Utils.Builders.Interfaces;
using Microsoft.Agents.AI;
using OpenAI.Responses;
using System.Collections.Generic;

namespace LogicBuilder.App.AI.Utils.Builders
{
    public class AgentBuilder(AIProjectClient projectClient, string agentName, string model, string instructions, ICollection<IAgentToolBuilder> tools) : IAgentBuilder
    {
        public string AgentName { get; } = agentName;
        public string Model { get; } = model;
        public string Instructions { get; } = instructions;
        public ICollection<IAgentToolBuilder> Tools { get; } = tools;

        public AIAgent Build()
        {
            DeclarativeAgentDefinition definition = new(model: Model)
            {
                Instructions = Instructions
            };

            foreach (IAgentToolBuilder tool in Tools)
                definition.Tools.Add(tool.Build().AsOpenAIResponseTool());

            ProjectsAgentVersion agentVersion =
                projectClient.AgentAdministrationClient.CreateAgentVersion(
                    agentName: AgentName,
                    options: new(definition));

            return projectClient.AsAIAgent(agentVersion);
        }
    }
}
