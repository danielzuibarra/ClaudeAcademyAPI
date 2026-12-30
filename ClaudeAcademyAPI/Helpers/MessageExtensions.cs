using Anthropic.Models.Beta.Messages;
using Anthropic.Models.Messages;
using System.Text;

namespace ClaudeAcademyAPI.Helpers
{
    internal static class MessageExtensions
    {
        extension(Message message)
        {
            public List<ContentBlockParam> ToContentBlockParams()
            {
                var blocks = new List<ContentBlockParam>();
                foreach (var block in message.Content)
                {
                    if (block.TryPickText(out var text))
                    {
                        blocks.Add(new TextBlockParam { Text = text.Text });
                    }
                    else if (block.TryPickThinking(out var thinking))
                    {
                        blocks.Add(new ThinkingBlockParam
                        {
                            Thinking = thinking.Thinking,
                            Signature = thinking.Signature
                        });
                    }
                    else if (block.TryPickRedactedThinking(out var redacted))
                    {
                        blocks.Add(new RedactedThinkingBlockParam
                        {
                            Data = redacted.Data
                        });
                    }
                    else if (block.TryPickToolUse(out var toolUse))
                    {
                        blocks.Add(new ToolUseBlockParam
                        {
                            ID = toolUse.ID,
                            Name = toolUse.Name,
                            Input = toolUse.Input
                        });
                    }
                    else if (block.TryPickServerToolUse(out var serverToolUse))
                    {
                        blocks.Add(new ToolUseBlockParam
                        {
                            ID = serverToolUse.ID,
                            Name = serverToolUse.Name,
                            Input = serverToolUse.Input
                        });
                    }
                }
                return blocks;
            }

            public string ToText()
            {
                var text = new StringBuilder();
                foreach (var block in message.Content)
                {
                    if (block.TryPickText(out var textBlock))
                        text.Append(textBlock.Text);
                }
                return text.ToString();
            }
        }

        extension(BetaMessage message)
        {
            public string ToText()
            {
                var text = new StringBuilder();
                foreach (var block in message.Content)
                {
                    if (block.TryPickText(out var textBlock))
                        text.Append(textBlock.Text);
                }
                return text.ToString();
            }
        }
    }
}
