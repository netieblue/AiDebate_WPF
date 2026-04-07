using System.Windows;
using System.Windows.Controls;

namespace AiDebate.Views.Controls;

public partial class RoundEntry : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(RoundEntry),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(RoundEntry),
            new PropertyMetadata(true));

    public static readonly DependencyProperty RoundNumberProperty =
        DependencyProperty.Register(nameof(RoundNumber), typeof(int), typeof(RoundEntry),
            new PropertyMetadata(0));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public int RoundNumber
    {
        get => (int)GetValue(RoundNumberProperty);
        set => SetValue(RoundNumberProperty, value);
    }

    public RoundEntry() => InitializeComponent();
}
