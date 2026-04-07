namespace AiDebate.Services.Interfaces;

public interface IChatGptService
{
    /// <summary>
    /// Round 1이면 opponentPrev = null (첫 답변),
    /// Round 2 이상이면 상대방(Gemini)의 이전 답변을 받아 반박.
    /// </summary>
    Task<string> GetResponseAsync(
        string            question,
        int               roundNumber,
        string?           opponentPrev,
        CancellationToken ct = default);
}
