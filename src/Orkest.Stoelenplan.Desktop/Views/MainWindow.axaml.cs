using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Orkest.Stoelenplan.Desktop.Services;
using Orkest.Stoelenplan.Desktop.ViewModels;
using Orkest.Stoelenplan.Shared.Models;

namespace Orkest.Stoelenplan.Desktop.Views;

public partial class MainWindow : Window
{
    private const string MusicusFormaat = "application/x-orkest-stoelenplan-musicus";

    // Stoel die nu met de muis versleept wordt, en waar binnen de stoel je hem vastpakte.
    private StoelViewModel? _gesleepteStoel;
    private Point _sleepOffset;
    private Point _sleepStart;

    public MainWindow()
    {
        InitializeComponent();
        Podium.AddHandler(DragDrop.DragOverEvent, Podium_DragOver);
        Podium.AddHandler(DragDrop.DropEvent, Podium_Drop);
    }

    private MainWindowViewModel? ViewModel => DataContext as MainWindowViewModel;

    private async void InstrumentenBeheren_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var venster = new InstrumentenWindow { DataContext = viewModel.MaakInstrumentenBeheer() };
        await venster.ShowDialog(this);
    }

    // --- Exporteren en importeren -------------------------------------------

    private static readonly FilePickerFileType StoelenplanBestand = new("Stoelenplan (JSON)")
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"],
    };

    private async void Exporteren_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var bestand = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Opstelling exporteren",
            SuggestedFileName = viewModel.OpstellingNaam.Trim() + ".json",
            DefaultExtension = "json",
            FileTypeChoices = [StoelenplanBestand],
            ShowOverwritePrompt = true,
        });
        if (bestand is null)
        {
            return;
        }

        await using var stream = await bestand.OpenWriteAsync();
        await viewModel.ExporteerAsync(stream, bestand.Name);
    }

    private static readonly FilePickerFileType PdfBestand = new("PDF-document")
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
    };

    private async void PdfExporteren_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var naam = viewModel.OpstellingNaam.Trim();
        var bestand = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Stoelenplan als PDF bewaren",
            SuggestedFileName = naam + ".pdf",
            DefaultExtension = "pdf",
            FileTypeChoices = [PdfBestand],
            ShowOverwritePrompt = true,
        });
        if (bestand is null)
        {
            return;
        }

        try
        {
            await using var stream = await bestand.OpenWriteAsync();
            await StoelenplanPdf.SchrijfAsync(stream, Podium, naam, viewModel.PlaatsingSamenvatting);
            viewModel.StatusMessage = $"Stoelenplan opgeslagen als PDF \"{bestand.Name}\".";
        }
        catch (Exception ex)
        {
            viewModel.StatusMessage = $"PDF maken mislukt: {ex.Message}";
        }
    }

    private async void LedenlijstExporteren_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var naam = viewModel.OpstellingNaam.Trim();
        var bestand = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Ledenlijst als PDF bewaren",
            SuggestedFileName = $"Ledenlijst {naam}".Trim() + ".pdf",
            DefaultExtension = "pdf",
            FileTypeChoices = [PdfBestand],
            ShowOverwritePrompt = true,
        });
        if (bestand is null)
        {
            return;
        }

        try
        {
            await using var stream = await bestand.OpenWriteAsync();
            await LedenlijstPdf.SchrijfAsync(stream, viewModel.Ledenlijst(), naam);
            viewModel.StatusMessage = $"Ledenlijst opgeslagen als PDF \"{bestand.Name}\".";
        }
        catch (Exception ex)
        {
            viewModel.StatusMessage = $"PDF maken mislukt: {ex.Message}";
        }
    }

    private async void Importeren_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var bestanden = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Opstelling importeren",
            FileTypeFilter = [StoelenplanBestand, FilePickerFileTypes.All],
        });
        if (bestanden is not [var bestand])
        {
            return;
        }

        Opstelling? opstelling;
        await using (var stream = await bestand.OpenReadAsync())
        {
            opstelling = await viewModel.LeesImportAsync(stream, bestand.Name);
        }
        if (opstelling is null)
        {
            return;
        }

        if (viewModel.BestaatAl(opstelling.Naam))
        {
            var nieuweNaam = viewModel.VrijeNaam(opstelling.Naam);
            var keuze = await new NaamBestaatWindow(opstelling.Naam, nieuweNaam).ShowDialog<NaamBestaatKeuze>(this);
            switch (keuze)
            {
                case NaamBestaatKeuze.NieuweNaam:
                    opstelling.Naam = nieuweNaam;
                    break;
                case NaamBestaatKeuze.Annuleren:
                    return;
            }
        }

        await viewModel.ImporteerAsync(opstelling);
    }

    // --- Stoelen verslepen -------------------------------------------------

    private void Stoel_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: StoelViewModel stoel } control)
        {
            return;
        }

        var punt = e.GetCurrentPoint(Podium);
        if (!punt.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _gesleepteStoel = stoel;
        _sleepStart = new Point(stoel.X, stoel.Y);
        _sleepOffset = new Point(punt.Position.X - stoel.X, punt.Position.Y - stoel.Y);
        e.Pointer.Capture(control);
        e.Handled = true;
    }

    private void Stoel_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_gesleepteStoel is not { } stoel)
        {
            return;
        }

        var positie = e.GetPosition(Podium);
        const double straal = StoelViewModel.Diameter / 2;
        stoel.X = Math.Clamp(positie.X - _sleepOffset.X, straal, Opstelling.PodiumBreedte - straal);
        stoel.Y = Math.Clamp(positie.Y - _sleepOffset.Y, straal, Opstelling.PodiumHoogte - straal);
    }

    private void Stoel_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_gesleepteStoel is not { } stoel)
        {
            return;
        }

        _gesleepteStoel = null;
        e.Pointer.Capture(null);

        // Alleen echt verschuiven telt als actie voor "Ongedaan maken", niet een klik.
        if (stoel.X != _sleepStart.X || stoel.Y != _sleepStart.Y)
        {
            ViewModel?.StoelVerplaatst(stoel, _sleepStart.X, _sleepStart.Y);
        }
    }

    // --- Musici wijzigen ------------------------------------------------------

    private async void MusicusWijzigen_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is MusicusViewModel musicus)
        {
            await WijzigMusicusAsync(musicus);
        }
    }

    private async Task WijzigMusicusAsync(MusicusViewModel musicus)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var venster = new MusicusWijzigenWindow(musicus.Naam, viewModel.Instrumenten, musicus.Instrument);
        if (await venster.ShowDialog<MusicusWijziging?>(this) is { } wijziging)
        {
            viewModel.WijzigMusicus(musicus, wijziging.Naam, wijziging.Instrument);
        }
    }

    // --- Musici naar een stoel slepen ---------------------------------------

    private async void Musicus_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: MusicusViewModel musicus } control
            || !e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Dubbelklik: wijzigen in plaats van slepen.
        if (e.ClickCount == 2)
        {
            e.Handled = true;
            await WijzigMusicusAsync(musicus);
            return;
        }

        var data = new DataObject();
        data.Set(MusicusFormaat, musicus.Id.ToString());
        await DragDrop.DoDragDrop(e, data, DragDropEffects.Move);
    }

    private void Podium_DragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = ZoekDoel(e) is not null ? DragDropEffects.Move : DragDropEffects.None;
    }

    private void Podium_Drop(object? sender, DragEventArgs e)
    {
        if (ZoekDoel(e) is ({ } musicus, { } stoel))
        {
            ViewModel?.Plaats(musicus, stoel);
        }
    }

    /// <summary>De gesleepte musicus en de stoel waar de muis boven hangt, als dat allebei klopt.</summary>
    private (MusicusViewModel Musicus, StoelViewModel Stoel)? ZoekDoel(DragEventArgs e)
    {
        if (ViewModel is not { } viewModel
            || e.Data.Get(MusicusFormaat) is not string id
            || !Guid.TryParse(id, out var musicusId)
            || viewModel.ZoekMusicus(musicusId) is not { } musicus
            || (e.Source as Control)?.DataContext is not StoelViewModel stoel)
        {
            return null;
        }

        return (musicus, stoel);
    }
}
