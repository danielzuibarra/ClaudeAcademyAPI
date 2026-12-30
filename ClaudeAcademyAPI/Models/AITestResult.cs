namespace ClaudeAcademyAPI.Models
{
    internal class AITestResult
    {
        public string Output { get; set; }
        public string TestCase { get; set; }
        public int Score { get; set; }
        public AITestGradeModelResult GradeEvaluation { get; set; } = new();
    }
}
