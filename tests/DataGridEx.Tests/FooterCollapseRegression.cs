using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Xunit;
using Xunit.Abstractions;

namespace DataGridEx.Tests;

public class FooterCollapseRegression
{
    private readonly ITestOutputHelper _output;
    public FooterCollapseRegression(ITestOutputHelper output) => _output = output;

    private static ControlTemplate LoadDataGridExTemplate()
    {
        var dict = new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/DataGridEx;component/Themes/Generic.xaml")
        };
        var style = (Style)dict[typeof(DataGridEx)];
        return (ControlTemplate)style.Setters.OfType<Setter>()
            .First(s => s.Property == Control.TemplateProperty).Value;
    }

    [Fact]
    public void CollapsingFooter_RemovesRowHeight() => Sta.Run(() =>
    {
        var grid = new DataGridEx();
        grid.Columns.Add(new DataGridTextColumn { Width = new DataGridLength(100) });
        grid.Columns.Add(new DataGridTextColumn { Width = new DataGridLength(150) });
        grid.FooterCells.Add(new DataGridFooterCell { ColumnIndex = 0, Content = "итог" });
        grid.Template = LoadDataGridExTemplate();
        grid.ApplyTemplate();

        var size = new Size(400, 300);
        grid.Measure(size);
        grid.Arrange(new Rect(size));
        grid.UpdateLayout();

        double Row2Height()
        {
            var sv = FindDescendant<ScrollViewer>(grid);
            var innerGrid = (Grid)VisualTreeHelper.GetChild(sv, 0);
            return innerGrid.RowDefinitions[2].ActualHeight;
        }
        var presenter = FindDescendant<DataGridFooterPresenter>(grid);

        double on = Row2Height();
        grid.FooterVisibility = Visibility.Collapsed;
        grid.Measure(size);
        grid.Arrange(new Rect(size));
        grid.UpdateLayout();
        double off = Row2Height();

        _output.WriteLine($"row2 on={on} off={off} presenter.Visibility={presenter.Visibility} presenter.ActualHeight={presenter.ActualHeight}");
        Assert.True(on > 0, "footer row should have height when visible");
        Assert.Equal(0, off, 3);
    });

    private static T FindDescendant<T>(DependencyObject start) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(start);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(start, i);
            if (child is T match) return match;
            if (FindDescendant<T>(child) is T deeper) return deeper;
        }
        return null!;
    }
}