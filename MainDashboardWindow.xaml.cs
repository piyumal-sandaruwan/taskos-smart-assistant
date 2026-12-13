using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskOS.Demo.Data;
using TaskOS.Demo.Models;

namespace TaskOS.Demo;

public partial class MainDashboardWindow : Window
{
    private readonly IdeaRepository _repository;
    private readonly ObservableCollection<Idea> _ideas = new();
    private string _section = "Overview";
    private bool _loading;

    public MainDashboardWindow(IdeaRepository repository)
    {
        InitializeComponent();
        _repository = repository;
        IdeasList.ItemsSource = _ideas;
    }

    private async Task LoadStatsAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var stats = await _repository.GetStatisticsAsync(timeout.Token);
            TotalCount.Text = stats.Total.ToString(); ActiveCount.Text = stats.Active.ToString(); ScheduledCount.Text = stats.Scheduled.ToString(); CompletedCount.Text = stats.Completed.ToString();
        }
        catch (Exception ex) { ResultCount.Text = $"Could not load database statistics: {ex.Message}"; }
    }

    private async Task LoadIdeasAsync()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var rows = await _repository.GetIdeasAsync(_section, "", timeout.Token);
            _ideas.Clear(); foreach (var idea in rows) _ideas.Add(idea);
            ResultCount.Text = $"{_ideas.Count} ideas · showing up to 500";
        }
        catch (Exception ex) { ResultCount.Text = $"Could not load ideas: {ex.Message}"; }
        finally { _loading = false; }
    }

    private async void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string section }) return;
        _section = section; PageTitle.Text = section; ListHeading.Text = section == "Overview" ? "Your ideas" : section;
        if (section == "Settings") { MessageBox.Show(this, "Settings will be expanded in a later version. Database connection is configured through TASKOS_DB_CONNECTION.", "TaskOS Settings", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        await LoadIdeasAsync();
    }

    private void IdeasList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IdeasList.SelectedItem is Idea idea)
        {
            IdeasList.SelectedItem = null;
            App.OpenIdeaPreview(idea.Id, _repository);
        }
    }

    private async void Complete_Click(object sender, RoutedEventArgs e) => await SetDoneAsync(sender, true);
    private async void Restore_Click(object sender, RoutedEventArgs e) => await SetDoneAsync(sender, false);

    private async Task SetDoneAsync(object sender, bool done)
    {
        if (sender is not Button { Tag: Guid id }) return;
        try { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6)); await _repository.SetCompletedAsync(id, done, timeout.Token); await LoadStatsAsync(); await LoadIdeasAsync(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "TaskOS", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void NewIdea_Click(object sender, RoutedEventArgs e)
    {
        var form = new IdeaEditWindow();
        form.Owner = this;
        if (form.ShowDialog() == true) _ = SaveAndRefreshAsync(form.Result!);
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid id }) return;
        var existing = _ideas.FirstOrDefault(x => x.Id == id);
        if (existing is null) return;
        var form = new IdeaEditWindow(existing) { Owner = this };
        if (form.ShowDialog() == true) await SaveAndRefreshAsync(form.Result!);
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid id }) return;
        if (MessageBox.Show(this, "Delete this idea permanently?", "Delete idea", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6)); await _repository.DeleteIdeaAsync(id, timeout.Token); await LoadStatsAsync(); await LoadIdeasAsync(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "TaskOS", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private async Task SaveAndRefreshAsync(Idea idea)
    {
        try { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6)); await _repository.SaveIdeaAsync(idea, timeout.Token); await LoadStatsAsync(); await LoadIdeasAsync(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not save idea", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) { await LoadStatsAsync(); await LoadIdeasAsync(); }
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_Closing(object? sender, CancelEventArgs e) { }
}
