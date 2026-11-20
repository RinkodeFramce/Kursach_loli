using System;
using System.IO;
using System.Windows;

namespace Loli_doll;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (s, ev) =>
        {
            File.WriteAllText("crash_log.txt", "UnhandledException: " + ev.ExceptionObject?.ToString());
        };

        DispatcherUnhandledException += (s, ev) =>
        {
            File.WriteAllText("crash_log.txt", "DispatcherUnhandledException: " + ev.Exception?.ToString());
            ev.Handled = false;
        };

        base.OnStartup(e);
    }
}
