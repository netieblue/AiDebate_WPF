using System.Collections.ObjectModel;
using AiDebate.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AiDebate.ViewModels;

public partial class AiPanelViewModel : ViewModelBase
{
    public string Title { get; init; }

    [ObservableProperty] private bool   _isLoading     = false;
    [ObservableProperty] private string _statusText    = string.Empty;
    [ObservableProperty] private bool   _hasFailed     = false;  // 해당 AI가 완전히 탈락
    [ObservableProperty] private string _failureReason = string.Empty;

    public ObservableCollection<DebateRoundViewModel> Rounds { get; } = [];

    public AiPanelViewModel(string title) => Title = title;
}
