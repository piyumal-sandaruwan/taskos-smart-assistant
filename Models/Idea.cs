namespace TaskOS.Demo.Models;

using System.Windows.Media;

public sealed class Idea
{
    public Guid Id { get; init; }
    public string Title { get; init; } = "";
    public DateTime ReminderDate { get; init; }
    public string ReminderLabel { get; init; } = "";
    public string Description { get; init; } = "";
    public string AiSummary { get; init; } = "";
    public bool IsCompleted { get; init; }
    public string StatusLabel => IsCompleted ? "Completed" : IsOverdue ? "Overdue" : ReminderDate.Date > DateTime.Today ? "Scheduled" : "Open";
    public bool IsOverdue => ReminderDate.Date < DateTime.Today;
    public Brush MetadataBrush => IsOverdue ? new SolidColorBrush(Color.FromRgb(210, 177, 132)) : new SolidColorBrush(Color.FromRgb(157, 163, 230));
}
