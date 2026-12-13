using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using TaskOS.Demo.Data;
using TaskOS.Demo.Models;

namespace TaskOS.Demo;

public partial class DashboardWindow : Window
{
    private readonly IdeaRepository _repository;
    private readonly Guid? _ideaId;
    private bool _closing;

    public DashboardWindow(IdeaRepository repository, Guid? ideaId)
    {
        InitializeComponent();
        _repository = repository;
        _ideaId = ideaId;
        Loaded += async (_, _) => await LoadIdeaAsync();
    }

    private async Task LoadIdeaAsync()
    {
        if (_ideaId is not Guid id)
        {
            PreviewTitle.Text = "TaskOS Dashboard";
            PreviewDate.Text = "Dashboard placeholder";
            StatusText.Text = "Ready";
            DescriptionText.Text = "The full dashboard will be added in a later phase.";
            SummaryText.Text = "No AI summary available yet.";
            DoneButton.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var idea = await _repository.GetIdeaPreviewAsync(id, timeout.Token);
            if (idea is null)
            {
                PreviewTitle.Text = "Idea not found";
                PreviewDate.Text = "This idea may have been removed.";
                StatusText.Text = "Unavailable";
                DescriptionText.Text = "No description available.";
                SummaryText.Text = "No AI summary available yet.";
                DoneButton.Visibility = Visibility.Collapsed;
                return;
            }
            ShowIdea(idea);
        }
        catch (Exception ex)
        {
            PreviewTitle.Text = "Could not load idea";
            PreviewDate.Text = "Database request failed.";
            StatusText.Text = "Unavailable";
            DescriptionText.Text = ex is MySqlConnector.MySqlException ? "Check the MySQL connection and try again." : ex.Message;
            SummaryText.Text = "No AI summary available yet.";
            DoneButton.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowIdea(Idea idea)
    {
        PreviewTitle.Text = idea.Title;
        PreviewDate.Text = $"Reminder · {idea.ReminderDate:d}";
        StatusText.Text = idea.IsCompleted ? "Completed" : idea.IsOverdue ? "Overdue" : "Open";
        DescriptionText.Text = string.IsNullOrWhiteSpace(idea.Description) ? "No description provided." : idea.Description;
        SummaryText.Text = string.IsNullOrWhiteSpace(idea.AiSummary) ? "No AI summary available yet." : idea.AiSummary;
        DoneButton.Visibility = idea.IsCompleted ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void Done_Click(object sender, RoutedEventArgs e)
    {
        if (_ideaId is not Guid id || _closing) return;
        DoneButton.IsEnabled = false;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            await _repository.MarkDoneAsync(id, timeout.Token);
            StatusText.Text = "Completed";
            DoneButton.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not mark this idea as done. {ex.Message}", "TaskOS Demo", MessageBoxButton.OK, MessageBoxImage.Warning);
            DoneButton.IsEnabled = true;
        }
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e)
    {
        App.OpenMainDashboard(_repository);
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var work = SystemParameters.WorkArea;
        Left = work.Left + (work.Width - Width) / 2;
        Top = work.Top + (work.Height - Height) / 2;
        Opacity = 0;
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => _closing = true;
}
