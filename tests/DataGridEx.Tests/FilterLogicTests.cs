using Xunit;

namespace DataGridEx.Tests;

public class FilterLogicTests
{
    [Theory]
    [InlineData("Кабель", "каб", true)]
    [InlineData("Кабель", "xyz", false)]
    [InlineData("Кабель", "", true)]
    public void String_ContainsIgnoreCase(string value, string input, bool expected) =>
        Assert.Equal(expected, FilterLogic.MatchesString(value, input));

    [Theory]
    [InlineData(15, "15", true)]
    [InlineData(15, "10..20", true)]
    [InlineData(25, "10..20", false)]
    [InlineData(5, "..20", true)]
    [InlineData(25, "..20", false)]
    [InlineData(25, "10..", true)]
    [InlineData(5, "10..", false)]
    [InlineData(15, "10-20", true)]
    [InlineData(-5, "-5", true)]
    [InlineData(15, "abc", true)] // нераспознанный ввод не ограничивает
    public void Number_SingleAndRanges(int value, string input, bool expected) =>
        Assert.Equal(expected, FilterLogic.MatchesNumber(value, input));

    [Fact]
    public void Date_SingleDay() =>
        Assert.True(FilterLogic.MatchesDate(new DateTime(2026, 1, 15), "2026-01-15"));

    [Fact]
    public void Date_Range()
    {
        var v = new DateTime(2026, 1, 15);
        Assert.True(FilterLogic.MatchesDate(v, "2026-01-01..2026-01-31"));
        Assert.False(FilterLogic.MatchesDate(v, "2026-02-01..2026-02-28"));
        Assert.True(FilterLogic.MatchesDate(v, "..2026-01-31"));
        Assert.True(FilterLogic.MatchesDate(v, "2026-01-01.."));
    }

    [Fact]
    public void Date_ParsesUnderEnUsCulture()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
            var v = new DateTime(2026, 1, 15);
            Assert.True(FilterLogic.MatchesDate(v, "2026-01-15"));
            Assert.False(FilterLogic.MatchesDate(v, "2026-02-01..2026-02-28"));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void Simple_TreatsNumbersAsText() =>
        Assert.True(FilterLogic.Matches(FilterKind.Simple, 12345, "234"));

    [Fact]
    public void Simple_TreatsDatesAsText() =>
        Assert.True(FilterLogic.Matches(FilterKind.Simple, new DateTime(2026, 1, 15), "2026"));

    [Fact]
    public void CheckedSet_AllMeansNoRestriction()
    {
        var values = new List<FilterValueItem> { new("a"), new("b") };
        Assert.True(FilterLogic.MatchesCheckedSet("a", values));
        values[1].IsChecked = false;
        Assert.True(FilterLogic.MatchesCheckedSet("a", values));
        Assert.False(FilterLogic.MatchesCheckedSet("b", values));
    }

    [Fact]
    public void CheckedSet_EmptyMeansNoRestriction() =>
        Assert.True(FilterLogic.MatchesCheckedSet("a", new List<FilterValueItem>()));

    [Theory]
    [InlineData("10..20", "10", "20", true)]
    [InlineData("..20", "", "20", true)]
    [InlineData("10..", "10", "", true)]
    [InlineData("10-20", "10", "20", true)]
    [InlineData("10-", "10", "", true)]
    [InlineData("-5", "-5", null, false)]
    [InlineData("15", "15", null, false)]
    public void SplitRange_Cases(string input, string a, string? b, bool range)
    {
        var (A, B, R) = FilterLogic.SplitRange(input);
        Assert.Equal(a, A);
        Assert.Equal(b, B);
        Assert.Equal(range, R);
    }
}