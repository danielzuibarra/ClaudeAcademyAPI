using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using ClaudeAcademyAPI.Helpers;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace ClaudeAcademyAPI.Tools
{
    internal class BasicTools
    {

        private readonly AnthropicClient _anthropicClient;

        public BasicTools()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
                .Build();

            var apiKey = configuration["ANTHROPIC_API_KEY"]
                ?? throw new InvalidOperationException("Claude API key 'ANTHROPIC_API_KEY' is not configured.");

            _anthropicClient = new AnthropicClient(new ClientOptions { ApiKey = apiKey });
        }


        public async Task<string> IAToolChat(List<MessageParam> messages, string? system = null, string[]? stopSequences = null)
        {

            StringBuilder finalResponse = new StringBuilder();
            var claudeHelper = new IAClaudeHelper();
            var msgParams = new MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null,
                Tools = claudeHelper.ToolsDefinition()
            };

            var response = await _anthropicClient.Messages.Create(msgParams);

            // 1. Convertir los bloques de respuesta a bloques de parámetro
            //    y guardarlos como mensaje del asistente
            var content = response.ToContentBlockParams();

            messages.Add(new AssistantMessageParam { Content = content });

            // 2. Si no hay tool_use, esta es la respuesta final
            if (response.StopReason != StopReason.ToolUse)
            {
                return response.ToText();
            }

            // 3. Ejecutar cada herramienta pedida y preparar sus tool_result
            var toolResults = new List<ContentBlockParam>();
            foreach (var block in content)
            {
                if (!block.TryPickToolUse(out var toolUse))
                    continue;

                string output = claudeHelper.ExecuteTool(toolUse.Name, toolUse.Input);
                Console.WriteLine($"[Ejecutada localmente] {toolUse.Name} -> {output}");

                toolResults.Add(new ToolResultBlockParam
                {
                    ToolUseID = toolUse.ID,
                    Content = output,
                    IsError = false
                });
            }

            // 4. Enviar los resultados como mensaje de usuario y repetir
            messages.Add(new UserMessageParam { Content = toolResults });

            return await IAToolChat(messages, system, stopSequences);
        }

    }
}
