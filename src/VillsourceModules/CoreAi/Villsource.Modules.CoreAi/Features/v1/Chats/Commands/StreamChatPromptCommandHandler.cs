using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Runtime.CompilerServices;
using System.Text;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Commands;
using Villsource.Modules.CoreAi.Contracts.v1.Chats.Dtos;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.Chats;
using Villsource.Modules.CoreAi.Services;

namespace Villsource.Modules.CoreAi.Features.v1.Chats.Commands;

public sealed class StreamChatPromptCommandHandler(
    CoreAiDbContext dbContext,
    IAiKernelFactory kernelFactory)
    : IRequestHandler<StreamChatPromptCommand, IAsyncEnumerable<ChatStreamChunk>>
{
    public async ValueTask<IAsyncEnumerable<ChatStreamChunk>> Handle(
        StreamChatPromptCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // 1. ตรวจสอบ Chat ก่อนเริ่ม SSE stream (คืน 404 ได้ทันที)
        var chat = await dbContext.Chats
                       .FirstOrDefaultAsync(c => c.ReferenceId == request.ChatRefId, cancellationToken)
                   ?? throw new NotFoundException($"Chat '{request.ChatRefId}' was not found.");

        // 2. Resolve Model + Provider และสร้าง Kernel ก่อนเริ่ม stream
        var level = !string.IsNullOrWhiteSpace(request.Level)
            ? IntelligentLevel.Get(request.Level.Trim().ToUpperInvariant())
            : null;

        var kernel = await kernelFactory.CreateKernelAsync(
            selection:         new AiModelSelection(ModelRefId: request.ModelRefId, Level: level),
            cancellationToken: cancellationToken);

        // 3. บันทึกข้อความของ User ลง DB ก่อนเริ่มยิง LLM
        var userMessage = chat.AddMessage(type: MessageType.User, content: request.Prompt);
        await dbContext.Messages.AddAsync(entity: userMessage, cancellationToken: cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken: cancellationToken);

        // 4. โหลดเฉพาะประวัติที่ต้องส่งเข้า LLM (กรองตั้งแต่ SQL ตาม SummarizeBeforeMessageId)
        var historyQuery = dbContext.Messages
            .AsNoTracking()
            .Where(m => m.ChatId == chat.Id && !m.IsDeleted);

        if (chat.SummarizeBeforeMessageId is { } cutoffId)
        {
            historyQuery = historyQuery.Where(m => m.Type == MessageType.System || m.Id >= cutoffId);
        }

        var windowMessages = await historyQuery
            .OrderBy(m => m.Id)
            .Select(m => new ChatMessageView(m.Type, m.Content))
            .ToListAsync(cancellationToken: cancellationToken);

        var chatHistory = Chat
            .ComposeHistory(orderedWindowMessages: windowMessages, summarizeContent: chat.SummarizeContent)
            .ToSemanticKernelChatHistory();

        var settings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
            Temperature            = request.Temperature ?? 0.1
        };

        return StreamTokensAsync(
            chat:        chat,
            kernel:      kernel,
            chatHistory: chatHistory,
            settings:    settings, cancellationToken: CancellationToken.None);
    }

    private async IAsyncEnumerable<ChatStreamChunk> StreamTokensAsync(
        Chat chat,
        Kernel kernel,
        ChatHistory chatHistory,
        OpenAIPromptExecutionSettings settings,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var chatService    = kernel.GetRequiredService<IChatCompletionService>();
        var responseBuffer = new StringBuilder();
        var persisted      = false;

        try
        {
            await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(
                               chatHistory:       chatHistory,
                               executionSettings: settings,
                               kernel:            kernel,
                               cancellationToken: cancellationToken).ConfigureAwait(false))
            {
                var thinking = CoreAiStreamingHelpers.ExtractReasoningContent(chunk);
                if (!string.IsNullOrEmpty(thinking))
                {
                    yield return new ChatStreamChunk(EventType: "thinking", Delta: thinking);
                }

                if (!string.IsNullOrEmpty(chunk.Content))
                {
                    responseBuffer.Append(chunk.Content);
                    yield return new ChatStreamChunk(EventType: "content", Delta: chunk.Content);
                }
            }

            var assistantRefId = await PersistAssistantMessageAsync(chat: chat, buffer: responseBuffer);
            persisted = true;

            yield return new ChatStreamChunk(EventType: "done", MessageRefId: assistantRefId);
        }
        finally
        {
            // กรณี Client หลุดกลางทาง ให้บันทึกข้อความที่ AI ตอบมาแล้วลง DB โดยไม่ใช้ Token ที่ถูก Cancel
            if (!persisted && responseBuffer.Length > 0)
            {
                await PersistAssistantMessageAsync(chat: chat, buffer: responseBuffer);
            }
        }
    }

    private async ValueTask<string?> PersistAssistantMessageAsync(Chat chat, StringBuilder buffer)
    {
        var content = buffer.ToString().Trim();
        if (content.Length == 0)
        {
            return null;
        }

        var assistantMessage = chat.AddMessage(type: MessageType.Assistant, content: content);
        await dbContext.Messages.AddAsync(entity: assistantMessage, cancellationToken: CancellationToken.None);
        await dbContext.SaveChangesAsync(cancellationToken: CancellationToken.None);

        return assistantMessage.ReferenceId;
    }
}