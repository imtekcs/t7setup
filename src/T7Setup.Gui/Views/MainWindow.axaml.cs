using Avalonia.Controls;
using T7Setup.Gui.ViewModels;

namespace T7Setup.Gui.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(this);
    }
}
