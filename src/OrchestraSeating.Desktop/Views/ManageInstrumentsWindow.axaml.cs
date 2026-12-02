using Avalonia.Controls;
using Avalonia.Interactivity;

namespace OrchestraSeating.Desktop.Views;

public partial class ManageInstrumentsWindow : Window
{
    public ManageInstrumentsWindow()
    {
        InitializeComponent();
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
