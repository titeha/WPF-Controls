using Avalonia.Controls;

namespace AvaloniaDataGridExTestApp;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new TestViewModel();
    }
}