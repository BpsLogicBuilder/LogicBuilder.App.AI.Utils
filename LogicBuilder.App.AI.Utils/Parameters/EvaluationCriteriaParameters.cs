namespace LogicBuilder.App.AI.Utils.Parameters
{
    public class EvaluationCriteriaParameters(
        string type,
        string name,
        string evaluatorName,
        EvaluatorInitializationArgumentsParameters evaluatorInitializationArguments)
    {
        public string Type { get; } = type;

        public string Name { get; } = name;

        public string EvaluatorName { get; } = evaluatorName;

        public EvaluatorInitializationArgumentsParameters EvaluatorInitializationArguments { get; } = evaluatorInitializationArguments;
    }
}
