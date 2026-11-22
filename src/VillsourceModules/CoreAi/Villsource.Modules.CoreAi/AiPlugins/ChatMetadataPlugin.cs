using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace Villsource.Modules.CoreAi.AiPlugins;

public sealed class ChatMetadataPlugin
{
    public string? GeneratedTitle { get; private set; }

    [KernelFunction("set_chat_title")]
    [Description("Sets a short, concise title (3-5 words) summarizing the user's first message. Call this ONLY once on the very first turn.")]
    public void SetChatTitle(
        [Description("The concise chat title in the same language as the user's prompt.")] string title)
    {
        GeneratedTitle = title;
    }
}