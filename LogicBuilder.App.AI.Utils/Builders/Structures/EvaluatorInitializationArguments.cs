using System.Text.Json.Serialization;

namespace LogicBuilder.App.AI.Utils.Builders.Structures
{
    public class EvaluatorInitializationArguments
    {
        [JsonPropertyName("deployment_name")]
        public string JudgeModelDeployment { get; set; } = "";
    }
}
