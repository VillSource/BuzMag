using System.ClientModel.Primitives;
using System.Text.Json;
using FSH.Framework.Core.Exceptions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using OpenAI.Chat;
using Villsource.Modules.CoreAi.Contracts.Constaints;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Domain.Chats;
using Villsource.Modules.CoreAi.Domain.ModelConfigs;

namespace Villsource.Modules.CoreAi.Services;

// ============================================================================
// API Key Protection (ใช้ร่วมกันระหว่าง ModelConfig และ KernelFactory)
// ============================================================================

public interface IAiApiKeyProtector
{
    (string KeyHint, string KeyEncrypted) Protect(string rawApiKey);
    string Unprotect(string keyEncrypted);
}

public sealed class AiApiKeyProtector(IDataProtectionProvider dataProtectionProvider) : IAiApiKeyProtector
{
    private const string Purpose = "Villsource.CoreAi.Provider.ApiKey.v1";

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector(Purpose);

    public (string KeyHint, string KeyEncrypted) Protect(string rawApiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawApiKey);

        var trimmed = rawApiKey.Trim();
        var encrypted = _protector.Protect(trimmed);
        var hint = trimmed.Length <= 8
            ? $"{trimmed[..Math.Min(2, trimmed.Length)]}***"
            : $"{trimmed[..4]}...{trimmed[^4..]}";

        return (hint, encrypted);
    }

    public string Unprotect(string keyEncrypted)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyEncrypted);
        return _protector.Unprotect(keyEncrypted);
    }
}

// ============================================================================
// Dynamic Semantic Kernel Factory (resolve จาก Provider/Model ใน DB)
// ============================================================================

public readonly record struct AiModelSelection(
    string? ModelRefId = null,
    IntelligentLevel? Level = null);

public interface IAiKernelFactory
{
    ValueTask<Kernel> CreateKernelAsync(
        AiModelSelection selection,
        CancellationToken cancellationToken = default);
}

public sealed class AiKernelFactory(
    CoreAiDbContext dbContext,
    IAiApiKeyProtector apiKeyProtector,
    IHttpClientFactory httpClientFactory) : IAiKernelFactory
{
    public const string HttpClientName = "CoreAi.LlmStreaming";

    public async ValueTask<Kernel> CreateKernelAsync(
        AiModelSelection selection,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Models
            .AsNoTracking()
            .Where(m => !m.IsDeleted && m.IsActive && !m.Provider.IsDeleted && m.Provider.IsActive);

        if (!string.IsNullOrWhiteSpace(selection.ModelRefId))
        {
            var modelRefId = selection.ModelRefId.Trim();
            query = query.Where(m => m.ReferenceId == modelRefId);
        }
        else
        {
            var targetLevel = selection.Level ?? IntelligentLevel.Normal;
            query = query
                .Where(m => m.Level == targetLevel)
                .OrderBy(m => m.Id);
        }

        var resolved = await query
                           .Select(m => new
                           {
                               ModelName = m.Name,
                               BaseUrl = m.Provider.BaseUrl,
                               KeyEncrypted = m.Provider.KeyEncrypted
                           })
                           .FirstOrDefaultAsync(cancellationToken: cancellationToken)
                       ?? throw new NotFoundException(
                           !string.IsNullOrWhiteSpace(selection.ModelRefId)
                               ? $"Active model '{selection.ModelRefId}' was not found."
                               : $"No active model found for level '{(selection.Level ?? IntelligentLevel.Normal).Key}'.");

        var apiKey = apiKeyProtector.Unprotect(resolved.KeyEncrypted);
        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        var builder = Kernel.CreateBuilder();

        if (!string.IsNullOrWhiteSpace(resolved.BaseUrl))
        {
            builder.AddOpenAIChatCompletion(
                modelId: resolved.ModelName,
                endpoint: new Uri(resolved.BaseUrl, UriKind.Absolute),
                apiKey: apiKey,
                httpClient: httpClient);
        }
        else
        {
            builder.AddOpenAIChatCompletion(
                modelId: resolved.ModelName,
                apiKey: apiKey,
                httpClient: httpClient);
        }

        // หากมี Global Plugins (เช่น ERP Tools) สามารถเพิ่มตรงนี้ได้:
#pragma warning disable S125
        // builder.Plugins.AddFromObject(...);
#pragma warning restore S125

        return builder.Build();
    }
}

// ============================================================================
// Helpers: ChatHistory Conversion & DeepSeek Reasoning Extraction
// ============================================================================

public static class CoreAiStreamingHelpers
{
    public static ChatHistory ToSemanticKernelChatHistory(this IReadOnlyList<ChatMessageView> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var history = new ChatHistory();
        foreach (var message in messages)
        {
            if (message.Type == MessageType.System)
            {
                history.AddSystemMessage(message.Content);
            }
            else if (message.Type == MessageType.User)
            {
                history.AddUserMessage(message.Content);
            }
            else if (message.Type == MessageType.Assistant)
            {
                history.AddAssistantMessage(message.Content);
            }
        }

        return history;
    }

    public static string? ExtractReasoningContent(StreamingChatMessageContent chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        if (chunk.InnerContent is not StreamingChatCompletionUpdate update)
        {
            return null;
        }

        var rawJson = ModelReaderWriter.Write(update);
        using var doc = JsonDocument.Parse(rawJson);

        if (doc.RootElement.TryGetProperty("choices", out var choices)
            && choices.ValueKind == JsonValueKind.Array
            && choices.GetArrayLength() > 0
            && choices[0].TryGetProperty("delta", out var delta)
            && delta.TryGetProperty("reasoning_content", out var reasoning)
            && reasoning.ValueKind == JsonValueKind.String)
        {
            return reasoning.GetString();
        }

        return null;
    }
}