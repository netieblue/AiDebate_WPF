using AiDebate.Models;
using AiDebate.Services.Interfaces;
using AiDebate.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiDebate.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IDebateService _debateService;

    // ── 입력 바인딩 ──────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartDebateCommand))]
    private string _question = string.Empty;

    [ObservableProperty] private int _roundCount = 2;

    // ── 상태 바인딩 ──────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartDebateCommand))]
    private bool _isDebating = false;

    [ObservableProperty] private bool   _claudeLoading = false;
    [ObservableProperty] private string _claudeStatus  = string.Empty;
    [ObservableProperty] private string _claudeSummary = string.Empty;
    [ObservableProperty] private string _claudeError   = string.Empty;
    [ObservableProperty] private string _errorMessage  = string.Empty;

    // ── 패널 ViewModel ───────────────────────────────────────────────
    public AiPanelViewModel ChatGptPanel { get; } = new("ChatGPT");
    public AiPanelViewModel GeminiPanel  { get; } = new("Gemini");

    private CancellationTokenSource? _cts;

    public MainViewModel(IDebateService debateService)
    {
        _debateService = debateService;
    }

    // ── 커맨드 ───────────────────────────────────────────────────────
    [RelayCommand(CanExecute = nameof(CanStartDebate))]
    private async Task StartDebateAsync()
    {
        ResetState();

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        IsDebating = true;

        try
        {
            var session = await _debateService.RunDebateAsync(
                question:         Question,
                roundCount:       RoundCount,
                onRoundCompleted: OnRoundCompleted,
                onStatusChanged:  OnStatusChanged,
                ct:               ct);

            RunOnUi(() =>
            {
                ClaudeSummary = session.ClaudeSummary;

                // Claude 자체 오류 표시 (토론 결과는 유지)
                if (session.ClaudeError is not null)
                    ClaudeError = session.ClaudeError;
            });
        }
        catch (OperationCanceledException)
        {
            RunOnUi(() => ErrorMessage = "토론이 취소되었습니다.");
        }
        catch (Exception ex)
        {
            // 두 AI 모두 실패한 경우 등 치명적 오류
            RunOnUi(() => ErrorMessage = ex.Message);
        }
        finally
        {
            RunOnUi(() =>
            {
                IsDebating             = false;
                ChatGptPanel.IsLoading = false;
                GeminiPanel.IsLoading  = false;
                ClaudeLoading          = false;
            });
            _cts?.Dispose();
            _cts = null;
        }
    }

    private bool CanStartDebate()
        => !IsDebating && !string.IsNullOrWhiteSpace(Question);

    [RelayCommand]
    private void CancelDebate() => _cts?.Cancel();

    // ── 콜백 핸들러 ──────────────────────────────────────────────────

    private void OnRoundCompleted(DebateRound round)
    {
        RunOnUi(() =>
        {
            // ChatGPT 패널
            var gptVm = GetOrCreate(ChatGptPanel, round.RoundNumber);
            if (round.ChatGptError is not null)
            {
                gptVm.SetError(round.ChatGptError);
                // 처음 실패한 라운드에서 패널 전체를 "탈락" 표시
                if (!ChatGptPanel.HasFailed)
                {
                    ChatGptPanel.HasFailed     = true;
                    ChatGptPanel.FailureReason = round.ChatGptError;
                }
            }
            else
            {
                gptVm.SetResult(round.ChatGptResponse);
            }

            // Gemini 패널
            var geminiVm = GetOrCreate(GeminiPanel, round.RoundNumber);
            if (round.GeminiError is not null)
            {
                geminiVm.SetError(round.GeminiError);
                if (!GeminiPanel.HasFailed)
                {
                    GeminiPanel.HasFailed     = true;
                    GeminiPanel.FailureReason = round.GeminiError;
                }
            }
            else
            {
                geminiVm.SetResult(round.GeminiResponse);
            }
        });
    }

    private void OnStatusChanged(string status, AiRole role)
    {
        RunOnUi(() =>
        {
            switch (role)
            {
                case AiRole.ChatGpt:
                    ChatGptPanel.StatusText = status;
                    ChatGptPanel.IsLoading  = status.Contains("진행");
                    break;
                case AiRole.Gemini:
                    GeminiPanel.StatusText = status;
                    GeminiPanel.IsLoading  = status.Contains("진행");
                    break;
                case AiRole.Claude:
                    ClaudeStatus  = status;
                    ClaudeLoading = status.Contains("작성");
                    break;
            }
        });
    }

    // ── 헬퍼 ─────────────────────────────────────────────────────────

    private void ResetState()
    {
        ErrorMessage  = string.Empty;
        ClaudeSummary = string.Empty;
        ClaudeStatus  = string.Empty;
        ClaudeError   = string.Empty;
        ClaudeLoading = false;
        ChatGptPanel.Rounds.Clear();
        ChatGptPanel.StatusText    = string.Empty;
        ChatGptPanel.HasFailed     = false;
        ChatGptPanel.FailureReason = string.Empty;
        GeminiPanel.Rounds.Clear();
        GeminiPanel.StatusText    = string.Empty;
        GeminiPanel.HasFailed     = false;
        GeminiPanel.FailureReason = string.Empty;
    }

    private static DebateRoundViewModel GetOrCreate(AiPanelViewModel panel, int roundNumber)
    {
        var existing = panel.Rounds.FirstOrDefault(r => r.RoundNumber == roundNumber);
        if (existing is not null) return existing;

        var vm = new DebateRoundViewModel { RoundNumber = roundNumber };
        panel.Rounds.Add(vm);
        return vm;
    }

    private static void RunOnUi(Action action)
    {
        if (System.Windows.Application.Current?.Dispatcher.CheckAccess() == true)
            action();
        else
            System.Windows.Application.Current?.Dispatcher.Invoke(action);
    }
}
