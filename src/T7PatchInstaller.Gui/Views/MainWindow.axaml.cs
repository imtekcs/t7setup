using Avalonia.Controls;
using T7PatchInstaller.Gui.ViewModels;

namespace T7PatchInstaller.Gui.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(this);
    }
}
