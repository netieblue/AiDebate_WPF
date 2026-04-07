using System.ClientModel;
using AiDebate.Helpers;
using AiDebate.Services.Interfaces;
using OpenAI.Chat;

namespace AiDebate.Services;

public sealed class ChatGptService : IChatGptService
{
    private readonly ChatClient _client;
    private const int TimeoutSeconds = 30;

    public ChatGptService(AppSettings settings)
    {
        _client = new ChatClient(
            model: settings.OpenAiModel,
            apiKey: settings.OpenAiApiKey);
    }

    public async Task<string> GetResponseAsync(
        string            question,
        int               roundNumber,
        string?           opponentPrev,
        CancellationToken ct = default)
    {
        var messages = BuildMessages(question, roundNumber, opponentPrev);

        int delay    = 500;   // 0.5s → 1s → 2s
        int maxRetry = 2;

        for (int attempt = 0; attempt <= maxRetry; attempt++)
        {
            // 요청별 타임아웃 (API 무응답 방지)
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

            try
            {
                var completion = await _client.CompleteChatAsync(
                    messages, cancellationToken: timeout.Token);
                return completion.Value.Content[0].Text;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // 사용자 취소가 아닌 타임아웃
                throw new InvalidOperationException(
                    $"[ChatGPT] Round {roundNumber} — 응답 대기 시간 초과 ({TimeoutSeconds}초).");
            }
            catch (ClientResultException ex) when (ex.Status == 429)
            {
                if (attempt == maxRetry)
                    throw new InvalidOperationException(
                        $"[ChatGPT] Round {roundNumber} — HTTP 429\n{ex.Message}", ex);

                await Task.Delay(delay, ct);
                delay *= 2;
            }
            catch (ClientResultException ex)
            {
                throw new InvalidOperationException(
                    $"[ChatGPT] Round {roundNumber} — HTTP {ex.Status}\n{ex.Message}", ex);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new InvalidOperationException(
                    $"[ChatGPT] Round {roundNumber} — 예기치 않은 오류: {ex.Message}", ex);
            }
        }

        throw new InvalidOperationException("[ChatGPT] 알 수 없는 오류");
    }

    private static List<ChatMessage> BuildMessages(
        string question, int round, string? opponentPrev)
    {
        var system = ChatMessage.CreateSystemMessage(
            "You are a debate participant named ChatGPT. " +
            "Argue your position clearly and concisely in 3-5 sentences. " +
            "Be direct, logical, and persuasive.");

        if (round == 1 || opponentPrev is null)
            return
            [
                system,
                ChatMessage.CreateUserMessage(
                    $"Debate topic: {question}\n\nProvide your opening argument.")
            ];

        return
        [
            system,
            ChatMessage.CreateUserMessage(
                $"Debate topic: {question}\n\n" +
                $"Your opponent (Gemini) just argued:\n\"{opponentPrev}\"\n\n" +
                $"This is round {round}. Provide a concise rebuttal and strengthen your position.")
        ];
    }
}
