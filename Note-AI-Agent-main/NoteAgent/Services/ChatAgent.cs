using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using NoteAgent.AI_Agents.Plugins;
using NoteAgent.DTOs;
using NoteAgent.Services.Interfaces;

namespace NoteAgent.Services;

public class ChatAgent:IChatAgent
{
    private readonly Kernel _kernel;
    private readonly ChatHistoryAgentThread _thread;

    public ChatAgent(Kernel kernel,ChatHistoryAgentThread thread)
    {
        _kernel = kernel;
        _thread = thread;
        ChatPlugin chatplugin = new();
        //_kernel.ImportPluginFromObject(chatplugin, "chatplugin");
    }
    public async Task<ServiceResponseDto<string>> chat(string prompt)
    {

        try
        {
            ChatCompletionAgent agent = new()
            {
                Name = "AINoteAgent",
                Instructions = """
You are a note-taking assistant.

When generating notes:
- Use clean and proper **Markdown** syntax for formatting.
- Structure the content as bullet points or paragraphs where appropriate.
- Use Markdown headings (`#`, `##`, `###`) for titles and sections.
- Use `**bold**` for emphasis, and `_italic_` if needed.
- Keep notes concise, informative, and well-formatted for easy reading in a Markdown-compatible viewer.

""",
                Kernel = _kernel,
                Arguments = new KernelArguments(new AzureOpenAIPromptExecutionSettings()
                {
                    ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
                })
            };
            KernelArguments arguments = new()
            {
                { "new", "" }
            };

            string responses = "";
            await foreach (ChatMessageContent response in agent.InvokeAsync(
                               new ChatMessageContent(AuthorRole.User, prompt), _thread, options: new()
                               {
                                KernelArguments = arguments
                               }))
            {
                if (response.Content is not null)
                {
                    responses = response.Content;
                }
            }

            return new ServiceResponseDto<string>()
            {
                Data = responses,
                Message = "Success!",
                Success = true
            };
        }
        catch (Exception ex)
        {
            return new ServiceResponseDto<string>()
            {
                Data = $"Error: {ex}",
                Message = "Error!",
                Success = false
            };
        }
    }
}