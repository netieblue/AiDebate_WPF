using System.Net;
using System.Net.Http;
using AiDebate.Helpers;
using AiDebate.Services.Interfaces;
using Mscc.GenerativeAI;

namespace AiDebate.Services;

public sealed class GeminiService : IGeminiService
{
    private readonly GenerativeModel _model;
    private const int TimeoutSeconds = 120; // gemini-2.5-pro(thinking model) 전체 시도 합산 타임아웃

    public GeminiService(AppSettings settings)
    {
        var googleAI = new GoogleAI(apiKey: settings.GeminiApiKey, apiVersion: "v1beta");
        _model = googleAI.GenerativeModel(model: settings.GeminiModel);
    }

    public async Task<string> GetResponseAsync(
        string            question,
        int               roundNumber,
        string?           opponentPrev,
        CancellationToken ct = default)
    {
        var prompt   = BuildPrompt(question, roundNumber, opponentPrev);
        int delay    = 500;
        int maxRetry = 2;

        // gemini-2.5-pro는 thinking model이라 응답이 느림 → 전체 시도에 대한 총 타임아웃 사용
        using var totalTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        totalTimeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

        for (int attempt = 0; attempt <= maxRetry; attempt++)
        {
            try
            {
                var response = await _model.GenerateContent(
                    prompt, cancellationToken: totalTimeout.Token);
                return response.Text ?? string.Empty;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new InvalidOperationException(
                    $"[Gemini] Round {roundNumber} — 응답 시간 초과 ({TimeoutSeconds}초)\n" +
                    "실제 서버 오류가 429일 수 있습니다. API 할당량을 확인하세요.");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
            {
                if (attempt == maxRetry)
                    throw new InvalidOperationException(
                        $"[Gemini] Round {roundNumber} — HTTP 429\n{ex.Message}", ex);

                await Task.Delay(delay, totalTimeout.Token);
                delay *= 2;
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException(
                    $"[Gemini] Round {roundNumber} — HTTP {(int?)ex.StatusCode}\n{ex.Message}", ex);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (ex.Message.Contains("429") || ex.Message.Contains("quota") ||
                    ex.Message.ToLower().Contains("too many"))
                {
                    if (attempt == maxRetry)
                        throw new InvalidOperationException(
                            $"[Gemini] Round {roundNumber} — HTTP 429\n{ex.Message}", ex);

                    await Task.Delay(delay, totalTimeout.Token);
                    delay *= 2;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"[Gemini] Round {roundNumber} — 예기치 않은 오류\n{ex.Message}", ex);
                }
            }
        }

        throw new InvalidOperationException("[Gemini] 알 수 없는 오류");
    }

    private static string BuildPrompt(string question, int round, string? opponentPrev)
    {
        const string persona =
            "You are a debate participant named Gemini. " +
            "Argue your position clearly and concisely in 3-5 sentences. " +
            "Be direct, logical, and persuasive.\n\n";

        if (round == 1 || opponentPrev is null)
            return persona + $"Debate topic: {question}\n\nProvide your opening argument.";

        return persona +
               $"Debate topic: {question}\n\n" +
               $"Your opponent (ChatGPT) just argued:\n\"{opponentPrev}\"\n\n" +
               $"This is round {round}. Provide a concise rebuttal and strengthen your position.";
    }
}
