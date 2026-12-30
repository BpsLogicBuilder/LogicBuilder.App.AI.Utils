using System.Text.Json.Serialization;

namespace LogicBuilder.App.AI.Utils.Builders.Structures
{
    public class EvaluationCriteria
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "";

        [JsonPropertyName("name")]
        public string Name { get; set; } = ""; 

        [JsonPropertyName("evaluator_name")]
        public string EvaluatorName { get; set; } = "";

        [JsonPropertyName("initialization_parameters")]
        public EvaluatorInitializationArguments EvaluatorInitializationArguments { get; set; } = new();

    }
}
