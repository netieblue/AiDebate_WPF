using System.Windows;
using System.Windows.Controls;
using AiDebate.ViewModels;

namespace AiDebate;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void RoundCountComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is ComboBox cb)
            vm.RoundCount = cb.SelectedIndex + 1;
    }
}
