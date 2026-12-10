using System.Runtime.ExceptionServices;

namespace DataGridEx.Tests;

/// <summary>
/// Выполняет действие в STA-потоке (WPF layout работает headless, без окна и Application).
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
        if (exception != null)
        {
            ExceptionDispatchInfo.Capture(exception).Throw();
        }
    }
}