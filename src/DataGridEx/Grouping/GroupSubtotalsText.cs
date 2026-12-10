using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DataGridEx;

/// <summary>
/// Текст промежуточных итогов группы. На Loaded находит грид по визуальному дереву
/// и считает итоги по столбцам (DataGridSummary.Operand) над элементами группы.
/// DataContext = CollectionViewGroup.
/// </summary>
public sealed class GroupSubtotalsText : TextBlock
{
    public GroupSubtotalsText()
    {
        Loaded += OnLoaded;
        Foreground = Brushes.DarkSlateBlue;
        Margin = new Thickness(8, 2, 4, 2);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not System.Windows.Data.CollectionViewGroup group) { Text = string.Empty; return; }
        var grid = FindAncestor<DataGridEx>(this);
        if (grid == null || !grid.ShowGroupSubtotals) { Text = string.Empty; return; }

        var items = Flatten(group).ToList();
        var parts = new List<string>();
        foreach (var column in grid.Columns)
        {
            var operand = DataGridSummary.GetOperand(column);
            if (operand == SummaryOperand.None) continue;
            var path = column is DataGridBoundColumn bc && bc.Binding is System.Windows.Data.Binding b ? b.Path?.Path : null;
            if (path == null) continue;
            var vals = items.Select(v => ReadPath(v, path));
            var t = SummaryLogic.Compute(operand, vals);
            if (!string.IsNullOrEmpty(t)) parts.Add($"{column.Header}: {t}");
        }
        Text = string.Join(";  ", parts);
    }

    private static IEnumerable<object> Flatten(System.Windows.Data.CollectionViewGroup g)
    {
        foreach (var item in g.Items)
        {
            if (item is System.Windows.Data.CollectionViewGroup sub)
                foreach (var x in Flatten(sub)) yield return x;
            else yield return item;
        }
    }

    private static object? ReadPath(object? item, string path)
    {
        var cur = item;
        foreach (var seg in path.Split('.'))
        {
            if (cur == null) return null;
            cur = cur.GetType().GetProperty(seg)?.GetValue(cur);
        }
        return cur;
    }

    private static T? FindAncestor<T>(DependencyObject start) where T : DependencyObject
    {
        var cur = VisualTreeHelper.GetParent(start);
        while (cur != null)
        {
            if (cur is T match) return match;
            cur = VisualTreeHelper.GetParent(cur);
        }
        return null;
    }
}