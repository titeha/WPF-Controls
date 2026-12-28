using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;

[assembly: AvaloniaTestApplication(typeof(TiSoft.Avalonia.Controls.Tests.TestApplication))]

namespace TiSoft.Avalonia.Controls.Tests;

/// <summary>Тестовое приложение: темы как в тестере (порядок включения важен).</summary>
public sealed class TestApplication : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Styles.Add(new StyleInclude((Uri?)null) { Source = new Uri("avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml") });
        Styles.Add(new StyleInclude((Uri?)null) { Source = new Uri("avares://TiSoft.Avalonia.DataGridEx/Themes/Fluent.xaml") });
    }
}