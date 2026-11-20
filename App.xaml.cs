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

        if (e.Args.Length > 0 && (e.Args[0].Equals("--wardrobe", StringComparison.OrdinalIgnoreCase) || 
                                  e.Args[0].Equals("-wardrobe", StringComparison.OrdinalIgnoreCase) || 
                                  e.Args[0].Equals("/wardrobe", StringComparison.OrdinalIgnoreCase)))
        {
            var wardrobe = new WardrobeWindow();
            this.MainWindow = wardrobe;
            wardrobe.Show();
        }
        else
        {
            var mainWindow = new MainWindow();
            this.MainWindow = mainWindow;
            mainWindow.Show();
        }
    }
}
