using AiDebate.Models;

namespace AiDebate.Services.Interfaces;

public interface IDebateService
{
    /// <summary>
    /// 토론 전체 흐름을 진행합니다.
    /// 각 라운드가 완료될 때마다 onRoundCompleted 콜백을 호출합니다.
    /// 모든 라운드 종료 후 Claude 취합 결과를 반환합니다.
    /// </summary>
    Task<DebateSession> RunDebateAsync(
        string                    question,
        int                       roundCount,
        Action<DebateRound>?      onRoundCompleted  = null,
        Action<string, AiRole>?   onStatusChanged   = null,
        CancellationToken         ct                = default);
}
