using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PICXYBLOX.App.Services;
using PICXYBLOX.App.Shell;

namespace PICXYBLOX.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        AppLogging.Initialize();
        AppLog.Info("App", "Startup", $"PICXYBLOX {Core.AppConstants.AppVersion} starting.");

        var services = new ServiceCollection();
        ServiceLocator.ConfigureServices(services);
        ServiceLocator.Provider = services.BuildServiceProvider();

        // Ensure database + built-in profiles on startup.
        ServiceLocator.Get<Storage.AppDatabase>().Initialize();
        ServiceLocator.Get<Profiles.ProfileService>().EnsureBuiltInProfiles();

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        if (e.Args.Contains("--minimized"))
        {
            window.WindowState = WindowState.Minimized;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLog.Info("App", "Shutdown", "PICXYBLOX exiting.");
        AppLogging.Close();
        base.OnExit(e);
    }
}
