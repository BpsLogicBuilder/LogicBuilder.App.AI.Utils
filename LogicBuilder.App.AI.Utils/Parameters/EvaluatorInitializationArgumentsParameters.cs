namespace LogicBuilder.App.AI.Utils.Parameters
{
    public class EvaluatorInitializationArgumentsParameters(string judgeModelDeployment)
    {
        public string JudgeModelDeployment { get; } = judgeModelDeployment;
    }
}
