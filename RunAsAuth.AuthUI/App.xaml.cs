using System.Windows;

namespace RunAsAuth.AuthUI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Expected: RunAsAuth.AuthUI.exe <pipeName>
        if (e.Args.Length < 1)
        {
            Shutdown(1);
            return;
        }

        var window = new AuthWindow(e.Args[0]);
        window.Show();
    }
}
