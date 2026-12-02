using Avalonia.Controls;
using Avalonia.Interactivity;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Views;

public sealed record MusicianEdit(string Name, Instrument Instrument);

/// <summary>Edits the name and instrument of a musician; returns <c>null</c> on Cancel.</summary>
public partial class EditMusicianWindow : Window
{
    public EditMusicianWindow() : this("", [], null)
    {
    }

    public EditMusicianWindow(string name, IEnumerable<Instrument> instruments, Instrument? instrument)
    {
        InitializeComponent();
        NameField.Text = name;
        InstrumentPicker.ItemsSource = instruments;
        InstrumentPicker.SelectedItem = instrument;

        NameField.TextChanged += (_, _) => UpdateSaveButton();
        InstrumentPicker.SelectionChanged += (_, _) => UpdateSaveButton();
        UpdateSaveButton();

        Opened += (_, _) =>
        {
            NameField.Focus();
            NameField.SelectAll();
        };
    }

    private void UpdateSaveButton()
        => SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameField.Text) && InstrumentPicker.SelectedItem is Instrument;

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(NameField.Text) && InstrumentPicker.SelectedItem is Instrument instrument)
        {
            Close(new MusicianEdit(NameField.Text.Trim(), instrument));
        }
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(null);
}
