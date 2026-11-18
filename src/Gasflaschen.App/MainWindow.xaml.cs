using System.Windows;
using Gasflaschen.App.ViewModels;

namespace Gasflaschen.App;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
