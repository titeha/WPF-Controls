using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace DataGridEx.Tests;

/// <summary>
/// Layout-математика футера: ширины, span, display-порядок, скрытые колонки,
/// горизонтальный offset и замороженные колонки.
/// </summary>
public class DataGridFooterLayoutTests
{
    private static DataGridFooterCell Cell(int columnIndex, int span = 1, string content = "x") =>
        new() { ColumnIndex = columnIndex, ColumnSpan = span, Content = content };

    [Fact]
    public void ThreeColumns_CellPerColumn_PositionsAndWidths() => Sta.Run(() =>
    {
        var c0 = Cell(0); var c1 = Cell(1); var c2 = Cell(2);
        var rig = new FooterRig(new double[] { 100, 150, 200 }, c0, c1, c2);
        rig.Layout(viewportWidth: 600);

        Assert.Equal(0, rig.PositionInPanel(c0).X, 3);
        Assert.Equal(100, rig.PositionInPanel(c1).X, 3);
        Assert.Equal(250, rig.PositionInPanel(c2).X, 3);
        Assert.Equal(100, c0.RenderSize.Width, 3);
        Assert.Equal(150, c1.RenderSize.Width, 3);
        Assert.Equal(200, c2.RenderSize.Width, 3);
        Assert.Equal(450, rig.Panel.DesiredSize.Width, 3);
    });

    [Fact]
    public void Span_TwoColumns_SumsWidths() => Sta.Run(() =>
    {
        var merged = Cell(0, span: 2);
        var tail = Cell(2);
        var rig = new FooterRig(new double[] { 100, 150, 200 }, merged, tail);
        rig.Layout(viewportWidth: 600);

        Assert.Equal(0, rig.PositionInPanel(merged).X, 3);
        Assert.Equal(250, merged.RenderSize.Width, 3);
        Assert.Equal(250, rig.PositionInPanel(tail).X, 3);
    });

    [Fact]
    public void Span_BeyondLastColumn_Clamped() => Sta.Run(() =>
    {
        var cell = Cell(1, span: 5);
        var rig = new FooterRig(new double[] { 100, 150 }, cell);
        rig.Layout(viewportWidth: 400);

        Assert.Equal(150, cell.RenderSize.Width, 3);
    });

    [Fact]
    public void Offset_ShiftsWholeStrip() => Sta.Run(() =>
    {
        var c0 = Cell(0); var c1 = Cell(1);
        var rig = new FooterRig(new double[] { 100, 150 }, c0, c1);
        rig.Layout(viewportWidth: 200, offset: 50);

        // В координатах презентера лента сдвинута на -offset.
        Assert.Equal(-50, rig.PositionInPresenter(c0).X, 3);
        Assert.Equal(50, rig.PositionInPresenter(c1).X, 3);
    });

    [Fact]
    public void FrozenColumn_StaysWhileOthersScroll() => Sta.Run(() =>
    {
        var frozen = Cell(0);
        var scrolling = Cell(1);
        var rig = new FooterRig(new double[] { 100, 150 }, frozen, scrolling);
        rig.Grid.FrozenColumnCount = 1;
        rig.Layout(viewportWidth: 200, offset: 50);

        // Замороженная ячейка компенсует сдвиг ленты и остаётся на месте.
        Assert.Equal(0, rig.PositionInPresenter(frozen).X, 3);
        // Скроллящаяся ячейка уехала под заморозку: видна только часть правее края (100).
        Assert.Equal(50, rig.PositionInPresenter(scrolling).X, 3);
        var clip = Assert.IsType<System.Windows.Media.RectangleGeometry>(scrolling.Clip);
        Assert.Equal(50, clip.Rect.X, 3);
        Assert.Equal(100, clip.Rect.Width, 3);
    });

    [Fact]
    public void SpanCrossingFrozenBoundary_ScrollsAndClipsAtFrozenEdge() => Sta.Run(() =>
    {
        var merged = Cell(0, span: 2);
        var tail = Cell(2);
        var rig = new FooterRig(new double[] { 70, 230, 130 }, merged, tail);
        rig.Grid.FrozenColumnCount = 1;

        // Без скролла: объединённая ячейка покрывает замороженную колонку целиком.
        rig.Layout(viewportWidth: 600, offset: 0);
        Assert.Equal(0, rig.PositionInPresenter(merged).X, 3);
        Assert.Equal(300, merged.RenderSize.Width, 3);
        Assert.Null(merged.Clip);
        Assert.Equal(300, rig.PositionInPresenter(tail).X, 3);

        // Скролл 50: ячейка едет вместе с колонками, клипается у края заморозки (70).
        rig.Layout(viewportWidth: 600, offset: 50);
        Assert.Equal(-50, rig.PositionInPresenter(merged).X, 3);
        var clip = Assert.IsType<System.Windows.Media.RectangleGeometry>(merged.Clip);
        Assert.Equal(120, clip.Rect.X, 3); // 50 (scroll) + 70 (frozen part)
        Assert.Equal(180, clip.Rect.Width, 3);
        Assert.Equal(250, rig.PositionInPresenter(tail).X, 3);
    });

    [Fact]
    public void InvalidColumnIndex_CellHasZeroSize() => Sta.Run(() =>
    {
        var cell = Cell(99);
        var rig = new FooterRig(new double[] { 100, 150 }, cell);
        rig.Layout(viewportWidth: 400);

        Assert.Equal(0, cell.RenderSize.Width, 3);
        Assert.Equal(0, cell.RenderSize.Height, 3);
    });

    [Fact]
    public void HiddenColumn_TakesSlotButNoWidth() => Sta.Run(() =>
    {
        var c0 = Cell(0); var c2 = Cell(2);
        var rig = new FooterRig(new double[] { 100, 150, 200 }, c0, c2);
        rig.Grid.Columns[1].Visibility = Visibility.Collapsed;
        rig.Layout(viewportWidth: 600);

        Assert.Equal(100, rig.PositionInPanel(c2).X, 3);
        Assert.Equal(300, rig.Panel.DesiredSize.Width, 3);
    });

    [Fact]
    public void ReorderedColumns_FollowDisplayIndex() => Sta.Run(() =>
    {
        var c0 = Cell(0); var c1 = Cell(1);
        var rig = new FooterRig(new double[] { 100, 150, 200 }, c0, c1);
        rig.Grid.Columns[0].DisplayIndex = 1; // колонки 0 и 1 меняются местами
        rig.Layout(viewportWidth: 600);

        Assert.Equal(0, rig.PositionInPanel(c1).X, 3);
        Assert.Equal(150, rig.PositionInPanel(c0).X, 3);
    });

    [Fact]
    public void Presenter_DesiredWidthClamped_PanelStretchesToColumns() => Sta.Run(() =>
    {
        var cell = Cell(0);
        var rig = new FooterRig(new double[] { 100, 150, 200 }, cell);
        rig.Presenter.Measure(new Size(300, double.PositiveInfinity));
        Assert.Equal(300, rig.Presenter.DesiredSize.Width, 3);

        rig.Layout(viewportWidth: 300);
        Assert.Equal(450, rig.Panel.RenderSize.Width, 3);
    });

    [Fact]
    public void EmptyFooter_ZeroHeight() => Sta.Run(() =>
    {
        var rig = new FooterRig(new double[] { 100, 150 });
        rig.Layout(viewportWidth: 400);
        Assert.Equal(0, rig.Presenter.DesiredSize.Height, 3);
    });
}