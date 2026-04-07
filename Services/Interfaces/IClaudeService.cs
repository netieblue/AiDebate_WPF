using AiDebate.Models;

namespace AiDebate.Services.Interfaces;

public interface IClaudeService
{
    /// <summary>
    /// 전체 토론 내용을 받아 최종 결론을 생성.
    /// </summary>
    Task<string> SummarizeDebateAsync(
        string            question,
        List<DebateRound> rounds,
        CancellationToken ct = default);
}
