using Avalonia.Controls;
using Avalonia.Interactivity;
using Orkest.Stoelenplan.Shared.Models;

namespace Orkest.Stoelenplan.Desktop.Views;

public sealed record MusicusWijziging(string Naam, Instrument Instrument);

/// <summary>Naam en instrument van een musicus aanpassen; geeft <c>null</c> bij Annuleren.</summary>
public partial class MusicusWijzigenWindow : Window
{
    public MusicusWijzigenWindow() : this("", [], null)
    {
    }

    public MusicusWijzigenWindow(string naam, IEnumerable<Instrument> instrumenten, Instrument? instrument)
    {
        InitializeComponent();
        NaamVeld.Text = naam;
        InstrumentKeuze.ItemsSource = instrumenten;
        InstrumentKeuze.SelectedItem = instrument;

        NaamVeld.TextChanged += (_, _) => WerkKnopBij();
        InstrumentKeuze.SelectionChanged += (_, _) => WerkKnopBij();
        WerkKnopBij();

        Opened += (_, _) =>
        {
            NaamVeld.Focus();
            NaamVeld.SelectAll();
        };
    }

    private void WerkKnopBij()
        => OpslaanKnop.IsEnabled = !string.IsNullOrWhiteSpace(NaamVeld.Text) && InstrumentKeuze.SelectedItem is Instrument;

    private void Opslaan_Click(object? sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(NaamVeld.Text) && InstrumentKeuze.SelectedItem is Instrument instrument)
        {
            Close(new MusicusWijziging(NaamVeld.Text.Trim(), instrument));
        }
    }

    private void Annuleren_Click(object? sender, RoutedEventArgs e) => Close(null);
}
