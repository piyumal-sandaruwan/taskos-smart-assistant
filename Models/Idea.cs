namespace TaskOS.Demo.Models;

public sealed class Idea
{
    public Guid Id { get; init; }
    public string Title { get; init; } = "";
    public DateTime ReminderDate { get; init; }
    public string ReminderLabel { get; init; } = "";
}
