using Xunit;

namespace DataGridEx.Tests;

/// <summary>
/// Сравнение футера с ЭТАЛОННЫМ заголовком (реальный DataGridColumnHeadersPresenter
/// и DataGridCellsPanel из PresentationFramework) в одном headless-гриде.
/// </summary>
public class DataGridFooterAlignmentTests
{
    [Fact]
    public void FooterAlignsWithHeaders_FrozenOne() => Sta.Run(() =>
    {
        // Ширины как в тестере; frozen = 1.
        double[] widths = { 70, 230, 130, 110, 90, 130, 110, 260 };
        var merged = new DataGridFooterCell { ColumnIndex = 0, ColumnSpan = 2, Content = "Итого:" };
        var cat = new DataGridFooterCell { ColumnIndex = 2, Content = "позиций" };
        var qty = new DataGridFooterCell { ColumnIndex = 4, Content = "1223" };
        var sum = new DataGridFooterCell { ColumnIndex = 5, Content = "145930" };
        var service = new DataGridFooterCell { ColumnIndex = 6, ColumnSpan = 2, Content = "зона" };
        var rig = new FooterRig(widths, merged, cat, qty, sum, service);
        rig.Grid.FrozenColumnCount = 1;
        rig.Layout(viewportWidth: 1000);

        Assert.Equal(rig.HeaderPosition(0).X, rig.PositionInGrid(merged).X, 3);
        Assert.Equal(rig.HeaderPosition(2).X, rig.PositionInGrid(cat).X, 3);
        Assert.Equal(rig.HeaderPosition(4).X, rig.PositionInGrid(qty).X, 3);
        Assert.Equal(rig.HeaderPosition(5).X, rig.PositionInGrid(sum).X, 3);
        Assert.Equal(rig.HeaderPosition(6).X, rig.PositionInGrid(service).X, 3);
        Assert.Equal(widths[0] + widths[1], merged.RenderSize.Width, 3);
        Assert.Equal(widths[6] + widths[7], service.RenderSize.Width, 3);
    });

    [Fact]
    public void FooterAlignsWithHeaders_NoFrozen() => Sta.Run(() =>
    {
        double[] widths = { 100, 150, 200 };
        var c0 = new DataGridFooterCell { ColumnIndex = 0, Content = "a" };
        var c1 = new DataGridFooterCell { ColumnIndex = 1, Content = "b" };
        var c2 = new DataGridFooterCell { ColumnIndex = 2, Content = "c" };
        var rig = new FooterRig(widths, c0, c1, c2);
        rig.Layout(viewportWidth: 600);

        Assert.Equal(rig.HeaderPosition(0).X, rig.PositionInGrid(c0).X, 3);
        Assert.Equal(rig.HeaderPosition(1).X, rig.PositionInGrid(c1).X, 3);
        Assert.Equal(rig.HeaderPosition(2).X, rig.PositionInGrid(c2).X, 3);
    });
}