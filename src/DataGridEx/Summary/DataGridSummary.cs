using System.Windows;
using System.Windows.Controls;

namespace DataGridEx;

/// <summary>Операция автоитога по колонке.</summary>
public enum SummaryOperand
{
    None,
    Sum,
    Count,
    Average,
    Min,
    Max,
}

/// <summary>Attached-свойство автоитога колонки (выводится в футере).</summary>
public static class DataGridSummary
{
    public static readonly DependencyProperty OperandProperty =
        DependencyProperty.RegisterAttached(
            "Operand",
            typeof(SummaryOperand),
            typeof(DataGridSummary),
            new FrameworkPropertyMetadata(SummaryOperand.None));

    public static SummaryOperand GetOperand(DependencyObject obj) => (SummaryOperand)obj.GetValue(OperandProperty);
    public static void SetOperand(DependencyObject obj, SummaryOperand value) => obj.SetValue(OperandProperty, value);
}

/// <summary>Чистая логика автоитогов (тестируема).</summary>
public static class SummaryLogic
{
    public static string Compute(SummaryOperand operand, IEnumerable<object?> values)
    {
        if (operand == SummaryOperand.None) return string.Empty;
        var nums = new List<decimal>();
        int count = 0;
        foreach (var v in values)
        {
            if (v == null) continue;
            count++;
            if (operand is SummaryOperand.Sum or SummaryOperand.Average or SummaryOperand.Min or SummaryOperand.Max)
            {
                try { nums.Add(Convert.ToDecimal(v, System.Globalization.CultureInfo.CurrentCulture)); }
                catch { /* нечисловое пропускаем */ }
            }
        }
        return operand switch
        {
            SummaryOperand.Count => count.ToString(),
            SummaryOperand.Sum => nums.Sum().ToString("N2"),
            SummaryOperand.Average => nums.Count > 0 ? nums.Average().ToString("N2") : string.Empty,
            SummaryOperand.Min => nums.Count > 0 ? nums.Min().ToString("N2") : string.Empty,
            SummaryOperand.Max => nums.Count > 0 ? nums.Max().ToString("N2") : string.Empty,
            _ => string.Empty,
        };
    }
}