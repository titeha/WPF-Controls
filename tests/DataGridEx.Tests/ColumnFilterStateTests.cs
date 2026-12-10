using Xunit;

namespace DataGridEx.Tests;

public class ColumnFilterStateTests
{
    private static ColumnFilterState WithValues()
    {
        var s = new ColumnFilterState();
        s.Values.Add(new FilterValueItem("a"));
        s.Values.Add(new FilterValueItem("b"));
        s.Values.Add(new FilterValueItem("c"));
        return s;
    }

    [Fact]
    public void ToggleAll_FromAll_ClearsAll()
    {
        var s = WithValues();
        Assert.True(s.IsAllSelected);
        s.ToggleAllCommand.Execute(null);
        Assert.False(s.IsAllSelected);
        Assert.All(s.Values, v => Assert.False(v.IsChecked));
    }

    [Fact]
    public void ToggleAll_FromNone_SelectsAll()
    {
        var s = WithValues();
        s.ClearAllCommand.Execute(null);
        Assert.False(s.IsAllSelected);
        s.ToggleAllCommand.Execute(null);
        Assert.True(s.IsAllSelected);
        Assert.All(s.Values, v => Assert.True(v.IsChecked));
    }

    [Fact]
    public void ToggleAll_FromPartial_SelectsAll()
    {
        var s = WithValues();
        s.Values[0].IsChecked = false;
        Assert.Null(s.IsAllSelected);
        s.ToggleAllCommand.Execute(null);
        Assert.True(s.IsAllSelected);
    }
}