using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using AiDebate.Helpers;
using AiDebate.Models;
using AiDebate.Services.Interfaces;

namespace AiDebate.Services;

public sealed class ClaudeService : IClaudeService
{
    private readonly HttpClient _http;
    private readonly string     _model;
    private const string        ApiUrl = "https://api.anthropic.com/v1/messages";

    public ClaudeService(AppSettings settings, HttpClient http)
    {
        _model          = settings.ClaudeModel;
        _http           = http;
        _http.Timeout   = TimeSpan.FromSeconds(60); // Claude는 긴 응답 생성 허용
        _http.DefaultRequestHeaders.Add("x-api-key",         settings.AnthropicKey);
        _http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public async Task<string> SummarizeDebateAsync(
        string            question,
        List<DebateRound> rounds,
        CancellationToken ct = default)
    {
        var transcript = BuildTranscript(question, rounds);

        var payload = new
        {
            model      = _model,
            max_tokens = 1500,
            messages   = new[]
            {
                new { role = "user", content = transcript }
            }
        };

        int delay    = 1000;
        int maxRetry = 3;

        for (int attempt = 0; attempt <= maxRetry; attempt++)
        {
            HttpResponseMessage response;

            try
            {
                response = await _http.PostAsJsonAsync(ApiUrl, payload, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new InvalidOperationException(
                    $"[Claude] 취합 단계 — 네트워크 오류: {ex.Message}", ex);
            }

            // 429 재시도
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                if (attempt == maxRetry)
                    throw new InvalidOperationException(
                        $"[Claude] 취합 단계 — 요청 한도 초과 (429). " +
                        $"{maxRetry}회 재시도 후에도 실패했습니다.");

                await Task.Delay(delay, ct);
                delay *= 2;
                continue;
            }

            // 기타 실패 상태 — 응답 본문까지 읽어 상세 메시지 제공
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                throw new InvalidOperationException(
                    $"[Claude] 취합 단계 — API 오류 (HTTP {(int)response.StatusCode}): {errorBody}");
            }

            var result = await response.Content
                .ReadFromJsonAsync<AnthropicResponse>(cancellationToken: ct);

            return result?.Content?[0]?.Text ?? string.Empty;
        }

        throw new InvalidOperationException("[Claude] 알 수 없는 오류");
    }

    private static string BuildTranscript(string question, List<DebateRound> rounds)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("You are a neutral expert moderator. Below is a debate transcript.");
        sb.AppendLine($"Debate question: {question}");
        sb.AppendLine();

        foreach (var r in rounds)
        {
            sb.AppendLine($"=== Round {r.RoundNumber} ===");
            sb.AppendLine($"[ChatGPT]\n{r.ChatGptResponse}");
            sb.AppendLine();
            sb.AppendLine($"[Gemini]\n{r.GeminiResponse}");
            sb.AppendLine();
        }

        sb.AppendLine("Based on the full debate above, provide a balanced final conclusion:");
        sb.AppendLine("1. Summarize the strongest points from each side.");
        sb.AppendLine("2. Identify areas of agreement or synthesis.");
        sb.AppendLine("3. Give your overall verdict or recommendation.");

        return sb.ToString();
    }

    private sealed class AnthropicResponse
    {
        [JsonPropertyName("content")]
        public List<AnthropicContent>? Content { get; init; }
    }

    private sealed class AnthropicContent
    {
        [JsonPropertyName("text")]
        public string? Text { get; init; }
    }
}
