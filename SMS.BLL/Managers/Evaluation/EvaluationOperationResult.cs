namespace SMS.BLL.Managers.Evaluation
{
    /// <summary>Simple success/failure carrier for evaluation operations (mirrors ClassTeacherResult).</summary>
    public class EvaluationOperationResult
    {
        public bool Succeeded { get; private set; }
        public string Message { get; private set; }
        public int EntityId { get; private set; }

        public static EvaluationOperationResult Ok(string message = null, int entityId = 0) =>
            new EvaluationOperationResult { Succeeded = true, Message = message, EntityId = entityId };

        public static EvaluationOperationResult Fail(string message) =>
            new EvaluationOperationResult { Succeeded = false, Message = message };
    }
}
