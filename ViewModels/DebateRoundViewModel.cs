using AiDebate.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AiDebate.ViewModels;

public partial class DebateRoundViewModel : ViewModelBase
{
    public int RoundNumber { get; init; }

    [ObservableProperty] private string _text      = string.Empty;
    [ObservableProperty] private bool   _isLoading = true;
    [ObservableProperty] private bool   _hasError  = false;
    [ObservableProperty] private string _errorText = string.Empty;

    public void SetResult(string text)
    {
        Text      = text;
        IsLoading = false;
        HasError  = false;
    }

    public void SetError(string error)
    {
        ErrorText = error;
        HasError  = true;
        IsLoading = false;
    }
}
