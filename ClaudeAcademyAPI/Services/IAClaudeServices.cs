using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Beta;
using Anthropic.Models.Beta.Agents;
using Anthropic.Models.Beta.Environments;
using Anthropic.Models.Beta.Messages;
using Anthropic.Models.Beta.Sessions;
using Anthropic.Models.Beta.Sessions.Events;
using Anthropic.Models.Messages;
using Anthropic.Models.Organization.ApiKeys;
using Anthropic.Services;
using ClaudeAcademyAPI.Helpers;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using VoyageAI;
using VoyageAI.Models;
using Effort = Anthropic.Models.Messages.Effort;
using MessageCreateParams = Anthropic.Models.Messages.MessageCreateParams;
using Model = Anthropic.Models.Messages.Model;
using StopReason = Anthropic.Models.Messages.StopReason;

namespace ClaudeAcademyAPI.Services
{
    internal class IAClaudeServices
    {
        private readonly AnthropicClient _anthropicClient;
        private readonly VoyageClient _voyageClient;

        public readonly string linearMcpKey;
        public IAClaudeServices()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
                .Build();

            var claudeApiKey = configuration["ANTHROPIC_API_KEY"]
                ?? throw new InvalidOperationException("Claude API key 'ANTHROPIC_API_KEY' is not configured.");

            _anthropicClient = new AnthropicClient(new ClientOptions { ApiKey = claudeApiKey });

            var voyageApiKey = configuration["VOYAGE_API_KEY"]
                ?? throw new InvalidOperationException("Voyage API key 'VOYAGE_API_KEY' is not configured.");

            var http = new HttpClient
            {
                BaseAddress = new Uri("https://api.voyageai.com/v1/"),
                DefaultRequestHeaders = { Authorization = new AuthenticationHeaderValue("Bearer", voyageApiKey) }
            };

            linearMcpKey = configuration["LINEAR_MCP_KEY"]
               ?? throw new InvalidOperationException("Voyage API key 'LINEAR_MCP_KEY' is not configured.");

            _voyageClient = new VoyageClient(http);
        }

        public async Task<BetaMessage> ClaudeChatBeta(List<BetaMessageParam> messages, string? system = null, string[]? stopSequences = null, List<ToolUnion>? tools = null)
        {
            var claudeHelper = new IAClaudeHelper();

            List<BetaRequestMcpServerUrlDefinition> mcpServers =
            [
                new()
                    {
                        Url = "https://mcp.linear.app/mcp",
                        Name = "linear",
                        AuthorizationToken = linearMcpKey
                    }
            ];

            var msgParams = new Anthropic.Models.Beta.Messages.MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null,
                McpServers = mcpServers,
                Tools = new List<BetaToolUnion>
                {
                    new BetaMcpToolset("linear")
                    {
                        DefaultConfig = new BetaMcpToolDefaultConfig() { Enabled = false },
                        Configs = new Dictionary<string, BetaMcpToolConfig>
                        {
                            ["ListEligibleTeamsForSkillSharing"] = new BetaMcpToolConfig() { Enabled = true },
                            ["ListIssueTemplates"] = new BetaMcpToolConfig() { Enabled = true }
                        }
                    }
                },
                ContextManagement = new BetaContextManagementConfig { Edits = [new BetaClearToolUses20250919Edit()] },
                Betas = [AnthropicBeta.McpClient2026_09_15, AnthropicBeta.ContextManagement2025_06_27],
            };
            var response = await _anthropicClient.Beta.Messages.Create(msgParams);

            var listing = response.Content
            .Select(block => block.Value)
            .OfType<BetaMcpToolListingBlock>()
            .First();
            return response;
        }

        public async Task<Message> ClaudeChat(List<MessageParam> messages, string? system = null, string[]? stopSequences = null, List<ToolUnion>? tools = null)
        {
            var claudeHelper = new IAClaudeHelper();
            var msgParams = new MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null,
                Tools = tools ?? claudeHelper.ToolsDefinition(),
                Container = new ContainerParams
                {
                    Skills = [
                        new SkillParams{
                            Type = SkillParamsType.Custom,
                            SkillID = "skill_01P8wodZh95Z2snNYcEJNhrc",
                            Version = "latest"
                        }]
                },
                // Thinking = new ThinkingConfigParam(new ThinkingConfigAdaptive()),
                OutputConfig =  new OutputConfig() { Effort = Effort.Medium},
                
            };
            var response = await _anthropicClient.Messages.Create(msgParams);
            var content = response.ToContentBlockParams();

            messages.Add(new AssistantMessageParam { Content = content });

            if (response.StopReason != StopReason.ToolUse)
            {
                return response;
            }

            var toolResults = new List<ContentBlockParam>();
            foreach (var block in content)
            {
                if (!block.TryPickToolUse(out var toolUse))
                    continue;
                try
                {
                    string output = claudeHelper.ExecuteTool(toolUse.Name, toolUse.Input);
                    Console.WriteLine($"[Ejecutada localmente] {toolUse.Name} -> {output}");

                    toolResults.Add(new ToolResultBlockParam
                    {
                        ToolUseID = toolUse.ID,
                        Content = output,
                        IsError = false
                    });
                }
                catch (Exception ex)
                {

                    toolResults.Add(new ToolResultBlockParam
                    {
                        ToolUseID = toolUse.ID,
                        Content = $"Error: {ex}",
                        IsError = true
                    });
                }
            }

            messages.Add(new UserMessageParam { Content = toolResults });

            return await ClaudeChat(messages, system, stopSequences);
        }

        public async Task ClaudeAgent()
        {
            var agent = await _anthropicClient.Beta.Agents.Create(new AgentCreateParams
            {
                Name = "Line Counter",
                System = "You are a helpful agent that completes small file tasks.",
                Model = new BetaManagedAgentsModelConfigParams()
                {
                    ID = BetaManagedAgentsModel.ClaudeHaiku5_5,
                    Effort = BetaManagedAgentsEffortLevel.Medium,
                    InferenceGeo = "us",
                    Speed = BetaManagedAgentsModelConfigParamsSpeed.Standard,
                },
                Tools =
                [
                    new BetaManagedAgentsAgentToolset20260401Params
                    {
                        Configs =
                        [
                            new BetaManagedAgentsWebSearchToolConfigParams { Enabled = false },
                            new BetaManagedAgentsWebFetchToolConfigParams { Enabled = false },
                        ],
                    },
                ]

            });
            Console.WriteLine($"Agent ID: {agent.ID}, version: {agent.Version}");

            var environment = await _anthropicClient.Beta.Environments.Create(new Anthropic.Models.Beta.Environments.EnvironmentCreateParams {
                Name = "line-counter-env",
                Config = new BetaCloudConfigParams
                {
                    Networking = new BetaLimitedNetworkParams { AllowPackageManagers = true },
                }
            });
            Console.WriteLine($"Environment ID: {environment.ID}");

            var session = await _anthropicClient.Beta.Sessions.Create(new()
            {
                Agent = agent.ID,
                EnvironmentID = environment.ID,
                Title = "Count lines demo",
            });
            Console.WriteLine($"Session ID: {session.ID}");

            var stream = _anthropicClient.Beta.Sessions.Events.StreamStreaming(session.ID);
            // Envía el mensaje del usuario después de que se abra el stream
            await _anthropicClient.Beta.Sessions.Events.Send(session.ID, new()
            {
                Events =
                [
                    new BetaManagedAgentsUserMessageEventParams
                    {
                        Content =
                        [
                            new BetaManagedAgentsTextBlock
                            {
                                Text = "Create a file in the temp directory, count its lines, and report back.",
                            },
                        ],
                    },
                ],
            });

            await foreach (var streamEvent in stream)
            {
                if (streamEvent.Value is BetaManagedAgentsAgentMessageEvent message)
                {
                    foreach (var block in message.Content)
                    {
                        if (block.Value is BetaManagedAgentsTextBlock textBlock)
                        {
                            Console.Write($"\n[Text: {textBlock.Text}]");
                        }
                    }
                }
                else if (streamEvent.Value is BetaManagedAgentsAgentToolUseEvent toolUse)
                {
                    Console.WriteLine($"\n[Using tool: {toolUse.Name}]");
                }
                else if (streamEvent.Value is BetaManagedAgentsSessionStatusIdleEvent)
                {
                    Console.WriteLine("\n\nAgent finished.");
                    break;
                }
            }
        }

        public async Task<Message> ClaudeVision(List<MessageParam> messages, string? system = null, string[]? stopSequences = null, List<ToolUnion>? tools = null)
        {
            var claudeHelper = new IAClaudeHelper();
            var msgParams = new MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null,

            };
            var response = await _anthropicClient.Messages.Create(msgParams);
            return response;
        }

        public void AddAssistantMessage(List<MessageParam> messages, string text)
        {
            var assistantMessage = new AssistantMessageParam { Content = text };
            messages.Add(assistantMessage);
        }

        public void AddUserMessage(List<MessageParam> messages, string text)
        {
            var userMessage = new UserMessageParam { Content = text };
            messages.Add(userMessage);
        }

        public IAsyncEnumerable<RawMessageStreamEvent> IAChat(List<MessageParam> messages, string? system = null, string[]? stopSequences = null)
        {
            var msgParams = new MessageCreateParams()
            {
                Model = Model.ClaudeHaiku5_5,
                MaxTokens = 3000,
                Messages = messages,
                System = system ?? string.Empty,
                StopSequences = stopSequences ?? null
            };
            var response = _anthropicClient.Messages.CreateStreaming(msgParams);

            return response;
        }

        public async Task<string> GetFinalResponse(IAsyncEnumerable<RawMessageStreamEvent> response)
        {
            var responseBuilder = new StringBuilder();
            await foreach (var streamEvent in response)
            {
                if (streamEvent.Type == RawMessageStreamEventType.MessageStart)
                {
                    // Console.WriteLine(streamEvent);
                }
                if (streamEvent.Type == RawMessageStreamEventType.ContentBlockDelta && streamEvent.TryPickContentBlockDelta(out var contentBlockDelta))
                {
                    if (contentBlockDelta.Delta.TryPickText(out var textDelta))
                    {
                        Console.Write(textDelta.Text);
                        responseBuilder.Append(textDelta.Text);
                    }
                }
            }
            return responseBuilder.ToString();
        }


        public async Task<string> StreamMessage(IAsyncEnumerable<RawMessageStreamEvent> message)
        {
            var responseBuilder = new StringBuilder();

            const string thinkingText = "Pensando...";
            Console.Write(thinkingText);
            await foreach (var streamEvent in message)
            {
                if (streamEvent.Type == RawMessageStreamEventType.ContentBlockStart)
                {
                    Console.Write("\r" + new string(' ', thinkingText.Length) + "\r");
                    Console.Write("Claude: ");
                }
                else if (streamEvent.Type == RawMessageStreamEventType.ContentBlockDelta && streamEvent.TryPickContentBlockDelta(out var contentBlockDelta))
                {
                    if (contentBlockDelta.Delta.TryPickText(out var textDelta))
                    {
                        Console.Write(textDelta.Text);
                        responseBuilder.Append(textDelta.Text);
                    }
                }
                else if (streamEvent.Type == RawMessageStreamEventType.MessageStop)
                {

                    Console.WriteLine("\n===================================================\n");
                }
            }
            return responseBuilder.ToString();
        }

         public async Task<List<EmbeddingData>> GenerateEmbedding(List<string> text)
        {
            var r = await _voyageClient.EmbedAsync(text, VoyageModels.Voyage4, InputType.Document);
            /*var r = await _voyageClient.EmbedAsync(new EmbeddingRequest
            {
                Input = "hello world",                  // string or IEnumerable<string>
                Model = VoyageModels.Voyage4,           // required
                InputType = InputType.Query,            // "query" or "document" (optional)
                OutputDimension = 512,                  // 256, 512, 1024, 2048 (optional)
                OutputDtype = "float",                  // "float", "int8", "uint8", "binary", "ubinary"
                EncodingFormat = "base64",              // null or "base64" (optional)
                Truncation = true                       // default: true
            });*/
            return r.Data;
        }

        public async Task<List<EmbeddingData>> GenerateEmbedding(string text)
        {
            var r = await _voyageClient.EmbedAsync(text, VoyageModels.Voyage4, InputType.Query);
            return r.Data;
        }
    }
}
