using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ClaudeAcademyAPI.Models
{
    internal class AITestDataSet
    {
        [JsonPropertyName("task")]
        public string Task { get; set; }
    }
}
