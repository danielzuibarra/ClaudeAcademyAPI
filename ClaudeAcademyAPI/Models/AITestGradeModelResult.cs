using System.Text.Json.Serialization;

namespace ClaudeAcademyAPI.Models
{
    internal class AITestGradeModelResult
    {
        [JsonPropertyName("strenghts")]
        public List<string> Strenghts { get; set; } = new();
        [JsonPropertyName("weakness")]
        public List<string> Weakness { get; set; } = new();
        [JsonPropertyName("reasoning")]
        public string Reasoning { get; set; }
        [JsonPropertyName("score")]
        public int Score { get; set; }
    }
}
