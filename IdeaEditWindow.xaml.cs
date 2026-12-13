using System.Windows;
using TaskOS.Demo.Models;

namespace TaskOS.Demo;

public partial class IdeaEditWindow : Window
{
    public Idea? Result { get; private set; }
    public IdeaEditWindow(Idea? existing = null)
    {
        InitializeComponent();
        if (existing is not null)
        {
            FormTitle.Text = "Edit Idea"; TitleInput.Text = existing.Title; DescriptionInput.Text = existing.Description; ReminderInput.SelectedDate = existing.ReminderDate; Result = existing;
        }
        else ReminderInput.SelectedDate = DateTime.Today;
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 255) { ErrorText.Text = "Enter a title up to 255 characters."; return; }
        if (ReminderInput.SelectedDate is not DateTime date) { ErrorText.Text = "Choose a reminder date."; return; }
        Result = new Idea { Id = Result?.Id ?? Guid.NewGuid(), Title = title, Description = DescriptionInput.Text.Trim(), ReminderDate = date.Date, IsCompleted = Result?.IsCompleted ?? false };
        DialogResult = true;
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
