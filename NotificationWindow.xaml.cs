using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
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

    public NotificationWindow(IdeaRepository? repository, IReadOnlyList<Idea>? ideas, string? error)
    {
        InitializeComponent();
        _repository = repository;
        IdeasList.ItemsSource = _ideas;
        if (ideas is not null) foreach (var idea in ideas) _ideas.Add(idea);
        if (error is not null) { Title = "TaskOS Demo — database unavailable"; _ideas.Add(new Idea { Id = Guid.Empty, Title = error, ReminderLabel = "Check database configuration and try again." }); }
        _lifetime.Tick += (_, _) => FadeOutAndClose();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 24; Top = area.Bottom - ActualHeight - 24;
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250)));
        _lifetime.Start();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => FadeOutAndClose();

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid id }) return;
        _ = MarkDoneAsync(id);
    }

    private async Task MarkDoneAsync(Guid id)
    {
        _lifetime.Stop();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            await _repository!.MarkDoneAsync(id, timeout.Token);
            var idea = _ideas.FirstOrDefault(item => item.Id == id);
            if (idea is not null) _ideas.Remove(idea);
            if (_ideas.Count == 0) FadeOutAndClose();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not mark this idea as done. {ex.Message}", "TaskOS Demo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { if (!_closing) _lifetime.Start(); }
    }

    private void FadeOutAndClose()
    {
        if (_closing) return;
        _closing = true; _lifetime.Stop();
        var fade = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(220));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => _lifetime.Stop();
}
