using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DataGridEx.Tests;

/// <summary>
/// Headless-стенд: DataGrid с пиксельными колонками hosting'ит презентер футера
/// через минимальный шаблон. Позиции ячеек проверяются после Measure/Arrange.
/// </summary>
internal sealed class FooterRig
{
    public DataGrid Grid { get; }
    public DataGridFooterPresenter Presenter { get; }
    public DataGridColumnHeadersPresenter HeadersPresenter { get; }

    public FooterRig(double[] columnWidths, params DataGridFooterCell[] cells)
    {
        Grid = new DataGrid();
        // Без viewport headless реальная панель колонок должна генерировать всё сразу.
        Grid.EnableColumnVirtualization = false;
        foreach (double width in columnWidths)
        {
            Grid.Columns.Add(new DataGridTextColumn { Width = new DataGridLength(width) });
        }

        // Шаблон грида hosting'ит ОБА презентера: реальный заголовочный (эталон)
        // и наш футер — для сравнения позиций.
        var gridTemplate = new ControlTemplate(typeof(DataGrid));
        var stack = new FrameworkElementFactory(typeof(StackPanel));
        stack.AppendChild(new FrameworkElementFactory(typeof(DataGridColumnHeadersPresenter)));
        stack.AppendChild(new FrameworkElementFactory(typeof(DataGridFooterPresenter)));
        gridTemplate.VisualTree = stack;
        Grid.Template = gridTemplate;
        Grid.ApplyTemplate();
        var panel = (StackPanel)VisualTreeHelper.GetChild(Grid, 0);
        HeadersPresenter = (DataGridColumnHeadersPresenter)panel.Children[0];
        Presenter = (DataGridFooterPresenter)panel.Children[1];

        var headersTemplate = new ControlTemplate(typeof(DataGridColumnHeadersPresenter));
        headersTemplate.VisualTree = new FrameworkElementFactory(typeof(ItemsPresenter));
        HeadersPresenter.Template = headersTemplate;
        HeadersPresenter.ApplyTemplate(); // self-wiring: ItemsSource = Columns

        var presenterTemplate = new ControlTemplate(typeof(DataGridFooterPresenter));
        presenterTemplate.VisualTree = new FrameworkElementFactory(typeof(ItemsPresenter));
        Presenter.Template = presenterTemplate;
        Presenter.ItemsSource = new ObservableCollection<DataGridFooterCell>(cells);

        // DisplayIndexMap колонок инициализируется при первом Measure грида (upstream).
        Grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Grid.UpdateLayout();
    }

    public DataGridFooterPanel Panel => FindPanel() ?? throw new InvalidOperationException("Панель футера не найдена");

    public void Layout(double viewportWidth, double offset = 0d)
    {
        Presenter.HorizontalOffset = offset;
        // В реальном приложении изменения колонок инвалидируют layout через подписку
        // презентера (Loaded). Headless Loaded не происходит — симулируем инвалидацию.
        Presenter.InvalidateMeasure();
        FindPanel()?.InvalidateMeasure();
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        Presenter.Measure(infinite);
        Presenter.UpdateLayout(); // генерация контейнеров
        Presenter.Measure(infinite);
        Presenter.Arrange(new Rect(0d, 0d, viewportWidth, Presenter.DesiredSize.Height));
        Presenter.UpdateLayout();
        // Эталонные заголовки: раскладка на уровне грида (offset у них headless = 0).
        Grid.Measure(new Size(viewportWidth, double.PositiveInfinity));
        Grid.Arrange(new Rect(0d, 0d, viewportWidth, Grid.DesiredSize.Height));
        Grid.UpdateLayout();
    }

    /// <summary>Позиция эталонного заголовка колонки в координатах грида.</summary>
    public Point HeaderPosition(int columnIndex)
    {
        var header = (DataGridColumnHeader)HeadersPresenter.ItemContainerGenerator.ContainerFromIndex(columnIndex);
        return header.TransformToAncestor(Grid).Transform(new Point(0d, 0d));
    }

    /// <summary>Позиция ячейки футера в координатах грида.</summary>
    public Point PositionInGrid(DataGridFooterCell cell) =>
        cell.TransformToAncestor(Grid).Transform(new Point(0d, 0d));

    /// <summary>Позиция ячейки в координатах панели.</summary>
    public Point PositionInPanel(DataGridFooterCell cell) =>
        cell.TransformToAncestor(Panel).Transform(new Point(0d, 0d));

    /// <summary>Позиция ячейки в координатах презентера (с учётом сдвига ленты).</summary>
    public Point PositionInPresenter(DataGridFooterCell cell) =>
        cell.TransformToAncestor(Presenter).Transform(new Point(0d, 0d));

    private DataGridFooterPanel? FindPanel()
    {
        static DataGridFooterPanel? Find(DependencyObject start)
        {
            int count = VisualTreeHelper.GetChildrenCount(start);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(start, i);
                if (child is DataGridFooterPanel panel)
                {
                    return panel;
                }
                if (Find(child) is DataGridFooterPanel deeper)
                {
                    return deeper;
                }
            }
            return null;
        }
        return Find(Presenter);
    }
}