using Avalonia.Controls;
using Avalonia.Interactivity;
using OrchestraSeating.Desktop.Localization;

namespace OrchestraSeating.Desktop.Views;

public enum NameExistsChoice
{
    Cancel,
    Overwrite,
    NewName,
}

/// <summary>Asks what to do when an imported arrangement has the name of an existing one.</summary>
public partial class NameExistsWindow : Window
{
    public NameExistsWindow() : this("", "")
    {
    }

    public NameExistsWindow(string name, string newName)
    {
        InitializeComponent();
        Question.Text = L.Format("NameExists_Question", name, newName);
        NewNameText.Text = L.Format("NameExists_SaveAs", newName);
        ToolTip.SetTip(NewNameButton, NewNameText.Text);
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(NameExistsChoice.Cancel);

    private void Overwrite_Click(object? sender, RoutedEventArgs e) => Close(NameExistsChoice.Overwrite);

    private void NewName_Click(object? sender, RoutedEventArgs e) => Close(NameExistsChoice.NewName);
}
