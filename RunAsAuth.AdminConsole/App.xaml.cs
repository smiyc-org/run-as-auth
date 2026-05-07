using System.Windows;

namespace RunAsAuth.AdminConsole;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!AdminGuard.IsAuthorised())
        {
            MessageBox.Show(
                "RunAsAuth Admin Console requires local administrator privileges.\n\nPlease run as administrator.",
                "Access Denied",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }

        new MainWindow().Show();
    }
}
