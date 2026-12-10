using System.Windows;
using System.Windows.Controls;

using DataGridEx;

namespace DataGridExTestApp;

public partial class MainWindow : Window
{
    private readonly TestViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += (_, _) => MainGrid.GroupBy(MainGrid.Columns[2]); // Категория
    }

    private void RowCountBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RowCountBox.SelectedItem is ComboBoxItem item &&
            int.TryParse(item.Content?.ToString(), out int count))
        {
            _viewModel.SetRowCount(count);
        }
    }

    private void FooterToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (MainGrid != null)
        {
            MainGrid.FooterVisibility = FooterToggle.IsChecked == true
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void FrozenSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (MainGrid != null)
        {
            MainGrid.FrozenColumnCount = (int)e.NewValue;
        }
    }
}