namespace LogicBuilder.App.AI.Utils.Parameters
{
    public class EvaluatorInitializationArgumentsParameters(string deploymentName)
    {
        public string JudgeModelDeployment { get; } = deploymentName;
    }
}
