using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using Anthropic.Services;
using ClaudeAcademyAPI.Models;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace ClaudeAcademyAPI.Services
{
    internal class IAClaudeTestService
    {
        private readonly AnthropicClient _anthropicClient;

        public IAClaudeTestService()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
                .Build();

            var apiKey = configuration["ANTHROPIC_API_KEY"]
                ?? throw new InvalidOperationException("Claude API key 'ANTHROPIC_API_KEY' is not configured.");

            _anthropicClient = new AnthropicClient(new ClientOptions { ApiKey = apiKey });
        }

        public async Task<string> IAEvaluation<T>(List<MessageParam> messages, string? system = null, string[]? stopSequences = null)
    where T : class, new()
        {
            var msgParams = new MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null
            };
            var response = await _anthropicClient.Messages.Create<T>(msgParams);
            foreach (var block in response.Content)
            {
                if (block.ContentBlock.Type == ContentBlockType.Text && block.ContentBlock.TryPickText(out var result))
                {
                    return result.Text;
                }
            }
            return string.Empty;
        }

        public async Task<string> IAEvaluation(List<MessageParam> messages, string? system = null, string[]? stopSequences = null)
        {
            StringBuilder finalResponse = new StringBuilder();
            var msgParams = new MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null
            };
            var response = await _anthropicClient.Messages.Create(msgParams);

            foreach (var block in response.Content)
            {
                if (block.TryPickText(out var textBlock))
                {
                    finalResponse.Append(textBlock.Text);
                }
            }

            return finalResponse.ToString() ?? string.Empty;
        }

        public async Task<List<AITestDataSet>> GenerateDataSet()
        {
            Console.WriteLine("Generating evaluation dataset...");
            var serviceClaude = new IAClaudeServices();
            var prompt = """
                 Generate an evaluation dataset for a prompt evaluation. The dataset will be used to evaluate prompts that generate Python, JSON, or Regex specifically for AWS-related tasks. Generate an array of JSON objects, each representing task that requires Python, JSON, or a Regex to complete.
                example-output:
                <example-output>
                [
                    \{
                    "Task":"question about sales",
                    \},
                ]
                <\example-output>
                * Focus on tasks that can be solved by writing a single Python function, a single JSON object, or a single regex
                * Focus on tasks that do not require writing much code

                Please generate 3 objects.

                *Do not add additional fields to the JSON, respecting the format and fields provided in example-output.
                """;
            // var system = "Respond only with a valid JSON array, without additional text or code blocks.";
            var messages = new List<MessageParam> { new MessageParam(new UserMessageParam(prompt))  };
            var response = await IAEvaluation<List<AITestDataSet>>(messages);
            //var finalResponse = await serviceClaude.GetFinalResponse(response);
            var objectResult = JsonSerializer.Deserialize<List<AITestDataSet>>(response) ?? throw new InvalidOperationException("The model's response does not contain a valid data set."); ;
            Console.WriteLine("Evaluation dataset generated successfully.");
            return objectResult;
        }


        public async Task<string> RunPrompt(AITestDataSet aITestDataSet)
        {
            var serviceClaude = new IAClaudeServices();
            var prompt = $"Please solve the following task: {aITestDataSet.Task}";
            var messages = new List<MessageParam> { new MessageParam(new UserMessageParam(prompt)) };
            var response = await IAEvaluation(messages);
            // var finalResponse = await serviceClaude.GetFinalResponse(response);
            return response;
        }

        public async Task<AITestResult> RunTestCase(AITestDataSet aITestDataSet)
        {
            var result = await RunPrompt(aITestDataSet).ConfigureAwait(false);
            var testResult = new AITestResult { Output = result, TestCase = aITestDataSet.Task };
            var gradeEvaluation = await GradeByModel(testResult);
            return new AITestResult { Output = result, TestCase = aITestDataSet.Task, GradeEvaluation = gradeEvaluation };
        }

        public async Task<List<AITestResult>> RunEvaluation(List<AITestDataSet> aITestDataSet)
        {
            List<AITestResult> results = new List<AITestResult>();
            int n = 1;
            foreach (var testCase in aITestDataSet)
            {
                Console.WriteLine("Running evaluation: " + n++ + " of " + aITestDataSet.Count);
                var result = await RunTestCase(testCase);
                results.Add(result);
            }

            return results;
        }

        public async Task<AITestGradeModelResult> GradeByModel(AITestResult testCase)
        {
            var serviceClaude = new IAClaudeServices();
            var evalPrompt = $$"""
                You are an expert code reviewer. Evaluate this AI-generated solution.
                Evaluate this AI-generated answers.
                Task: {{testCase.TestCase}}
                answer: {{testCase.Output}}

                Provide your evaluation as a structured JSON object with:

                "Strenghts": An string array of 1-3 key strengths,    
                "Weakness": An string array of 1-3 key areas of improvment,
                "Reasoning": A concise explanation of your assessment,
                "Score": An integer from 1 to 10

                example-output:
                <example-output>
                {
                  "Strenghts": [
                    "Stenght 1",
                    "Stenght 2",
                  ],
                  "Weakness": [
                    "Weakness 1",
                    "Weakness 2",
                    "Weakness 3"
                  ],
                  "Reasoning": "Reason",
                  "Score": score
                }
                </example-output>
                *Do not add additional fields to the JSON, respecting the format and fields provided in example-output.
                """;

            var system = "Respond only with a valid JSON, without additional text or code blocks.";
            var messages = new List<MessageParam> { new MessageParam(new UserMessageParam(evalPrompt)) };
            var response = await IAEvaluation<AITestGradeModelResult>(messages);
            //var finalResponse = await serviceClaude.GetFinalResponse(response);
            var objectResult = JsonSerializer.Deserialize<AITestGradeModelResult>(response) ?? throw new InvalidOperationException("The model's response does not contain a valid data set."); ;
            return objectResult;
        }
    }
}
