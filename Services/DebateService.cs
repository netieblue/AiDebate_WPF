using AiDebate.Models;
using AiDebate.Services.Interfaces;

namespace AiDebate.Services;

public sealed class DebateService : IDebateService
{
    private readonly IChatGptService _chatGpt;
    private readonly IGeminiService  _gemini;
    private readonly IClaudeService  _claude;

    public DebateService(
        IChatGptService chatGpt,
        IGeminiService  gemini,
        IClaudeService  claude)
    {
        _chatGpt = chatGpt;
        _gemini  = gemini;
        _claude  = claude;
    }

    public async Task<DebateSession> RunDebateAsync(
        string                  question,
        int                     roundCount,
        Action<DebateRound>?    onRoundCompleted = null,
        Action<string, AiRole>? onStatusChanged  = null,
        CancellationToken       ct               = default)
    {
        var session = new DebateSession
        {
            Question    = question,
            TotalRounds = roundCount
        };

        bool gptActive    = true;
        bool geminiActive = true;

        string? prevGptAnswer    = null;
        string? prevGeminiAnswer = null;

        // ── 라운드 루프 ──────────────────────────────────────────────
        for (int i = 1; i <= roundCount; i++)
        {
            ct.ThrowIfCancellationRequested();

            // 아직 살아있는 AI에만 상태 알림
            if (gptActive)    NotifyStatus($"Round {i} 진행 중...", AiRole.ChatGpt, onStatusChanged);
            if (geminiActive) NotifyStatus($"Round {i} 진행 중...", AiRole.Gemini,  onStatusChanged);

            // 활성 AI만 호출 (비활성은 즉시 null 반환)
            var gptTask = gptActive
                ? SafeAsync(() => _chatGpt.GetResponseAsync(question, i, prevGeminiAnswer, ct), ct)
                : Task.FromResult<(string?, string?)>((null, null));

            var geminiTask = geminiActive
                ? SafeAsync(() => _gemini.GetResponseAsync(question, i, prevGptAnswer, ct), ct)
                : Task.FromResult<(string?, string?)>((null, null));

            await Task.WhenAll(gptTask, geminiTask);

            var (gptResult, gptError)       = gptTask.Result;
            var (geminiResult, geminiError) = geminiTask.Result;

            // 이번 라운드 실패한 AI를 비활성으로 전환
            if (gptError    is not null) gptActive    = false;
            if (geminiError is not null) geminiActive = false;

            // 둘 다 실패 → 토론 중단
            if (!gptActive && !geminiActive)
                throw new InvalidOperationException(
                    $"Round {i}: ChatGPT와 Gemini 모두 실패하여 토론을 중단합니다.\n" +
                    $"• ChatGPT: {gptError}\n• Gemini: {geminiError}");

            var round = new DebateRound
            {
                RoundNumber     = i,
                ChatGptResponse = gptResult    ?? string.Empty,
                GeminiResponse  = geminiResult ?? string.Empty,
                ChatGptError    = gptError,
                GeminiError     = geminiError,
                IsComplete      = true
            };

            session.Rounds.Add(round);

            // 이전 답변은 성공한 AI만 갱신
            if (gptResult    is not null) prevGptAnswer    = gptResult;
            if (geminiResult is not null) prevGeminiAnswer = geminiResult;

            if (gptActive)    NotifyStatus(gptError    is null ? $"Round {i} 완료" : "오류 발생", AiRole.ChatGpt, onStatusChanged);
            if (geminiActive) NotifyStatus(geminiError is null ? $"Round {i} 완료" : "오류 발생", AiRole.Gemini,  onStatusChanged);

            onRoundCompleted?.Invoke(round);
        }

        // ── Claude 최종 취합 ─────────────────────────────────────────
        ct.ThrowIfCancellationRequested();

        NotifyStatus("최종 결론 작성 중...", AiRole.Claude, onStatusChanged);

        try
        {
            session.ClaudeSummary = await _claude.SummarizeDebateAsync(
                question, session.Rounds, ct);

            NotifyStatus("완료", AiRole.Claude, onStatusChanged);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Claude 실패는 토론 결과를 버리지 않고 오류만 기록
            session.ClaudeError = ex.Message;
            NotifyStatus("오류 발생", AiRole.Claude, onStatusChanged);
        }

        return session;
    }

    /// <summary>
    /// 개별 AI 호출을 안전하게 감싸서 (결과, 오류메시지) 튜플로 반환.
    /// OperationCanceledException은 그대로 전파.
    /// </summary>
    private static async Task<(string? result, string? error)> SafeAsync(
        Func<Task<string>> operation,
        CancellationToken  ct)
    {
        try
        {
            ct.ThrowIfCancellationRequested();
            return (await operation(), null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    private static void NotifyStatus(
        string                  message,
        AiRole                  role,
        Action<string, AiRole>? handler)
        => handler?.Invoke(message, role);
}
