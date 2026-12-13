using System.Threading;
using System.Windows;
using TaskOS.Demo.Data;

namespace TaskOS.Demo;

public partial class App : Application
{
    private Mutex? _instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instanceMutex = new Mutex(true, @"Local\TaskOS.Demo.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
        _ = ShowNotificationAsync();
    }

    private async Task ShowNotificationAsync()
    {
        IdeaRepository? repository = null;
        IReadOnlyList<Models.Idea>? ideas = null;
        string? error = null;
        try
        {
            repository = new IdeaRepository();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            ideas = await repository.GetDueIdeasAsync(timeout.Token);
            if (ideas.Count == 0) { Shutdown(); return; }
        }
        catch (Exception ex)
        {
            error = ex is MySqlConnector.MySqlException ? "The local MySQL database could not be reached." : ex.Message;
        }
        var popup = new NotificationWindow(repository, ideas, error);
        MainWindow = popup;
        popup.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
