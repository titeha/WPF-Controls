using Xunit;

namespace DataGridEx.Tests;

public class SummaryLogicTests
{
    private static readonly object?[] Vals = { 10m, 20m, 30m };

    [Fact] public void Sum() => Assert.Equal("60,00", SummaryLogic.Compute(SummaryOperand.Sum, Vals).Replace('.', ','));
    [Fact] public void Count() => Assert.Equal("3", SummaryLogic.Compute(SummaryOperand.Count, Vals));
    [Fact] public void Average() => Assert.Equal("20,00", SummaryLogic.Compute(SummaryOperand.Average, Vals).Replace('.', ','));
    [Fact] public void Min() => Assert.Equal("10,00", SummaryLogic.Compute(SummaryOperand.Min, Vals).Replace('.', ','));
    [Fact] public void Max() => Assert.Equal("30,00", SummaryLogic.Compute(SummaryOperand.Max, Vals).Replace('.', ','));
    [Fact] public void None_Empty() => Assert.Equal(string.Empty, SummaryLogic.Compute(SummaryOperand.None, Vals));
    [Fact] public void Count_IgnoresNull() => Assert.Equal("2", SummaryLogic.Compute(SummaryOperand.Count, new object?[] { 1, null, 2 }));
}