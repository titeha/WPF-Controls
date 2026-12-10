using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DataGridEx;

/// <summary>
/// Expander группы, берущий начальное состояние раскрытия из DataGridEx.IsGroupExpanded
/// (ancestor-биндинги в шаблоне GroupItem не резолвятся, поэтому читаем вручную на Loaded).
/// </summary>
public sealed class GroupExpander : Expander
{
    private DataGridEx? _grid;
    private DependencyPropertyDescriptor? _descriptor;

    public GroupExpander()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _grid = FindAncestor<DataGridEx>(this);
        if (_grid == null) return;
        IsExpanded = _grid.IsGroupExpanded;
        _descriptor = DependencyPropertyDescriptor.FromProperty(DataGridEx.IsGroupExpandedProperty, typeof(DataGridEx));
        _descriptor.AddValueChanged(_grid, OnGridChanged);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_grid != null && _descriptor != null)
            _descriptor.RemoveValueChanged(_grid, OnGridChanged);
        _grid = null;
        _descriptor = null;
    }

    private void OnGridChanged(object? sender, System.EventArgs e)
    {
        if (_grid != null) IsExpanded = _grid.IsGroupExpanded;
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