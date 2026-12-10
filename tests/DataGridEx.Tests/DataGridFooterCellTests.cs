using System.Windows;
using Xunit;

namespace DataGridEx.Tests;

public class DataGridFooterCellTests
{
    [Fact]
    public void ColumnSpan_DefaultIsOne() => Sta.Run(() =>
    {
        var cell = new DataGridFooterCell();
        Assert.Equal(1, cell.ColumnSpan);
    });

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void ColumnSpan_BelowOne_CoercedToOne(int value) => Sta.Run(() =>
    {
        var cell = new DataGridFooterCell { ColumnSpan = value };
        Assert.Equal(1, cell.ColumnSpan);
    });

    [Fact]
    public void ColumnIndex_Negative_CoercedToZero() => Sta.Run(() =>
    {
        var cell = new DataGridFooterCell { ColumnIndex = -5 };
        Assert.Equal(0, cell.ColumnIndex);
    });

    [Fact]
    public void IsHighlighted_DefaultIsFalse() => Sta.Run(() =>
    {
        var cell = new DataGridFooterCell();
        Assert.False(cell.IsHighlighted);
    });

    [Fact]
    public void DataGridEx_FooterCells_DefaultIsEmptyAndNotNull() => Sta.Run(() =>
    {
        var grid = new DataGridEx();
        Assert.NotNull(grid.FooterCells);
        Assert.Empty(grid.FooterCells);
        Assert.Equal(Visibility.Visible, grid.FooterVisibility);
    });
}