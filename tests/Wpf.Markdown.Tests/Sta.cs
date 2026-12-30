using System.Runtime.ExceptionServices;

namespace Wpf.Markdown.Tests;

/// <summary>
/// Выполняет действие в STA-потоке: WPF layout работает headless (без окна и Application),
/// но каждый UIElement должен быть создан в потоке с STA.
/// </summary>
internal static class Sta
{
    public static void Run(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (exception is not null)
        {
            ExceptionDispatchInfo.Capture(exception).Throw();
        }
    }
}
