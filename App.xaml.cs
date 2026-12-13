using System.Threading;
using System.Windows;
using TaskOS.Demo.Data;

namespace TaskOS.Demo;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private int _openWindows;
    private bool _previewOpen;
    private MainDashboardWindow? _mainDashboard;
    private DashboardWindow? _activePreview;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instanceMutex = new Mutex(true, @"Local\TaskOS.Demo.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
        if (e.Args.Contains("--dashboard", StringComparer.OrdinalIgnoreCase))
        {
            try { ShowDashboard(null, new IdeaRepository()); }
            catch { Shutdown(); }
            return;
        }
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
        TrackWindow(popup);
        MainWindow = popup;
        popup.Show();
    }

    public static void OpenIdeaPreview(Guid? selectedIdeaId, IdeaRepository? repository)
    {
        if (Current is App app) app.ShowDashboard(selectedIdeaId, repository);
    }

    public static void OpenMainDashboard(IdeaRepository? repository = null)
    {
        if (Current is App app) app.ShowDashboard(null, repository);
    }

    public static void ShowRefreshedNotification(IdeaRepository repository, IReadOnlyList<Models.Idea> ideas)
    {
        if (Current is not App app) return;
        var popup = new NotificationWindow(repository, ideas, null);
        app.TrackWindow(popup);
        app.MainWindow = popup;
        popup.Show();
    }

    private void ShowDashboard(Guid? selectedIdeaId, IdeaRepository? repository)
    {
        if (selectedIdeaId is not null && _previewOpen)
        {
            _activePreview?.Activate();
            return;
        }
        var repo = repository ?? new IdeaRepository();
        Window window;
        if (selectedIdeaId is Guid id)
        {
            var preview = new DashboardWindow(repo, id);
            window = preview;
            _activePreview = preview;
        }
        else
        {
            var dashboard = new MainDashboardWindow(repo);
            window = dashboard;
            _mainDashboard = dashboard;
        }
        if (selectedIdeaId is not null)
        {
            _previewOpen = true;
            if (_mainDashboard is { IsLoaded: true } owner) window.Owner = owner;
            window.Closed += (_, _) => { _previewOpen = false; _activePreview = null; };
            window.Topmost = true;
            window.Activated += (_, _) => window.Topmost = false;
        }
        TrackWindow(window);
        window.Show();
        window.Activate();
        if (window is MainDashboardWindow main)
            main.Closed += (_, _) => { if (ReferenceEquals(_mainDashboard, main)) _mainDashboard = null; };
    }

    private void TrackWindow(Window window)
    {
        _openWindows++;
        window.Closed += (_, _) =>
        {
            _openWindows--;
            if (_openWindows == 0) Shutdown();
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
