using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TaskOS.Demo.Data;
using TaskOS.Demo.Models;

namespace TaskOS.Demo;

public partial class NotificationWindow : Window
{
    private readonly DispatcherTimer _lifetime = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly ObservableCollection<Idea> _ideas = new();
    private readonly IdeaRepository? _repository;
    private bool _closing;
    private bool _operationActive;

    public NotificationWindow(IdeaRepository? repository, IReadOnlyList<Idea>? ideas, string? error)
    {
        InitializeComponent();
        _repository = repository;
        IdeasList.ItemsSource = _ideas;
        if (ideas is not null) foreach (var idea in ideas) _ideas.Add(idea);
        if (error is not null)
        {
            Title = "TaskOS Demo — database unavailable";
            IdeasList.Visibility = Visibility.Collapsed;
            FooterText.Text = error;
            OpenAppButton.Visibility = Visibility.Visible;
            DashboardButton.Visibility = Visibility.Collapsed;
            var retry = new Button { Content = "Retry", Style = (Style)FindResource("QuietButton"), Margin = new Thickness(6, 0, 0, 0) };
            retry.Click += Retry_Click;
            ((Grid)OpenAppButton.Parent).Children.Add(retry);
            Grid.SetColumn(retry, 2);
        }
        _lifetime.Tick += (_, _) => FadeOutAndClose();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 22; Top = area.Bottom - ActualHeight - 22;
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        _lifetime.Start();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => FadeOutAndClose();
    private void Close_MouseEnter(object sender, MouseEventArgs e) { if (sender is Button b) b.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 255, 255, 255)); }
    private void Close_MouseLeave(object sender, MouseEventArgs e) { if (sender is Button b) b.Background = System.Windows.Media.Brushes.Transparent; }

    private void IdeaBody_Click(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is Button) return;
        if (sender is FrameworkElement { DataContext: Idea idea }) OpenDashboard(idea.Id);
    }
    private void OpenIdea_Click(object sender, RoutedEventArgs e) { if (sender is Button { Tag: Guid id }) OpenDashboard(id); }
    private void OpenApp_Click(object sender, RoutedEventArgs e) => OpenDashboard(null);
    private void Dashboard_Click(object sender, RoutedEventArgs e)
    {
        if (_closing) return;
        _closing = true; _lifetime.Stop(); App.OpenMainDashboard(_repository); Close();
    }

    private void OpenDashboard(Guid? ideaId)
    {
        if (_closing) return;
        _closing = true;
        _lifetime.Stop();
        App.OpenIdeaPreview(ideaId, _repository);
        Close();
    }

    private async void Retry_Click(object sender, RoutedEventArgs e)
    {
        if (_operationActive) return;
        _operationActive = true;
        _lifetime.Stop();
        try
        {
            var repo = new IdeaRepository();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var ideas = await repo.GetDueIdeasAsync(timeout.Token);
            if (ideas.Count == 0) { FadeOutAndClose(); return; }
            App.ShowRefreshedNotification(repo, ideas);
            _closing = true;
            Close();
        }
        catch { FooterText.Text = "Still unable to connect. Check MySQL and try again."; }
        finally { _operationActive = false; if (!_closing) _lifetime.Start(); }
    }

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid id } || _operationActive) return;
        _ = MarkDoneAsync(id);
    }

    private async Task MarkDoneAsync(Guid id)
    {
        _operationActive = true;
        _lifetime.Stop();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            await _repository!.MarkDoneAsync(id, timeout.Token);
            var idea = _ideas.FirstOrDefault(item => item.Id == id);
            if (idea is not null) _ideas.Remove(idea);
            if (_ideas.Count == 0) FadeOutAndClose();
        }
        catch (Exception ex) { MessageBox.Show(this, $"Could not mark this idea as done. {ex.Message}", "TaskOS Demo", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { _operationActive = false; if (!_closing) _lifetime.Start(); }
    }

    private void FadeOutAndClose()
    {
        if (_closing || _operationActive) return;
        _closing = true; _lifetime.Stop();
        var fade = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(180));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => _lifetime.Stop();
}
