using System.Windows;
using Xunit;

namespace DataGridEx.Tests;

public class AttributeColumnsTests
{
    private sealed class Model
    {
        [DataGridColumn(Name = "Код", Order = 0, Width = 70)] public string Code { get; set; } = "";
        [DataGridColumn(Name = "Имя", Order = 1)] public string Name { get; set; } = "";
        [System.ComponentModel.Browsable(false)] public string Hidden { get; set; } = "";
        public string Plain { get; set; } = "";
    }

    [Fact]
    public void AutoColumns_RespectAttributes() => Sta.Run(() =>
    {
        var grid = new DataGridEx { AutoGenerateColumns = true };
        grid.ItemsSource = new List<Model> { new() { Code = "a", Name = "n", Hidden = "h", Plain = "p" } };
        grid.Measure(new Size(800, 400));
        grid.UpdateLayout();

        Assert.Equal(3, grid.Columns.Count); // Hidden отменён
        Assert.Equal("Код", grid.Columns[0].Header);
        Assert.Equal("Имя", grid.Columns[1].Header);
        Assert.Equal(0, grid.Columns[0].DisplayIndex);
        Assert.Equal(1, grid.Columns[1].DisplayIndex);
    });

    private sealed class CleanModel
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string Secret { get; set; } = "";
    }

    [Fact]
    public void ColumnDefinitions_CleanModel() => Sta.Run(() =>
    {
        var grid = new DataGridEx { AutoGenerateColumns = true };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Property = "Code", Name = "Код", Order = 0 });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Property = "Name", Name = "Имя", Order = 1 });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Property = "Secret", Browse = false });
        grid.ItemsSource = new List<CleanModel> { new() { Code = "a", Name = "n", Secret = "s" } };
        grid.Measure(new Size(800, 400));
        grid.UpdateLayout();

        Assert.Equal(2, grid.Columns.Count);
        Assert.Equal("Код", grid.Columns[0].Header);
        Assert.Equal("Имя", grid.Columns[1].Header);
    });

    [Fact]
    public void LoadColumnDefinitions_FromJson() => Sta.Run(() =>
    {
        var grid = new DataGridEx();
        grid.LoadColumnDefinitionsFromJson("[{\"Property\":\"Code\",\"Name\":\"Код\",\"Order\":0}]");
        Assert.Single(grid.ColumnDefinitions);
        Assert.Equal("Код", grid.ColumnDefinitions[0].Name);
    });
}