using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Desktop.ViewModels;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Views;

public partial class MainWindow : Window
{
    private const string MusicianFormat = "application/x-orchestra-seating-musician";

    // The chair being dragged with the mouse right now, and where inside the chair it was grabbed.
    private ChairViewModel? _draggedChair;
    private Point _dragOffset;
    private Point _dragStart;

    public MainWindow()
    {
        InitializeComponent();
        Stage.AddHandler(DragDrop.DragOverEvent, Stage_DragOver);
        Stage.AddHandler(DragDrop.DropEvent, Stage_Drop);
    }

    private MainWindowViewModel? ViewModel => DataContext as MainWindowViewModel;

    private async void ManageInstruments_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var window = new ManageInstrumentsWindow { DataContext = viewModel.CreateManageInstruments() };
        await window.ShowDialog(this);
    }

    // --- Export and import ----------------------------------------------------

    // Made when needed, so the name follows the chosen language.
    private static FilePickerFileType SeatingPlanFile => new(L.Get("File_SeatingPlanType"))
    {
        Patterns = ["*.json"],
        MimeTypes = ["application/json"],
    };

    private async void Export_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = L.Get("Export_Title"),
            SuggestedFileName = viewModel.ArrangementName.Trim() + ".json",
            DefaultExtension = "json",
            FileTypeChoices = [SeatingPlanFile],
            ShowOverwritePrompt = true,
        });
        if (file is null)
        {
            return;
        }

        await using var stream = await file.OpenWriteAsync();
        await viewModel.ExportAsync(stream, file.Name);
    }

    private static FilePickerFileType PdfFile => new(L.Get("File_PdfType"))
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
    };

    private async void ExportPdf_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var name = viewModel.ArrangementName.Trim();
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = L.Get("ExportPdf_Title"),
            SuggestedFileName = name + ".pdf",
            DefaultExtension = "pdf",
            FileTypeChoices = [PdfFile],
            ShowOverwritePrompt = true,
        });
        if (file is null)
        {
            return;
        }

        try
        {
            await using var stream = await file.OpenWriteAsync();
            await SeatingPlanPdf.WriteAsync(stream, Stage, name, viewModel.SeatingSummary);
            viewModel.StatusMessage = L.Format("ExportPdf_Done", file.Name);
        }
        catch (Exception ex)
        {
            viewModel.StatusMessage = L.Format("Pdf_Failed", ex.Message);
        }
    }

    private async void ExportMemberList_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var name = viewModel.ArrangementName.Trim();
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = L.Get("MemberList_DialogTitle"),
            SuggestedFileName = L.Format("MemberList_Title", name).Trim() + ".pdf",
            DefaultExtension = "pdf",
            FileTypeChoices = [PdfFile],
            ShowOverwritePrompt = true,
        });
        if (file is null)
        {
            return;
        }

        try
        {
            await using var stream = await file.OpenWriteAsync();
            await MemberListPdf.WriteAsync(stream, viewModel.MemberList(), name);
            viewModel.StatusMessage = L.Format("MemberList_Done", file.Name);
        }
        catch (Exception ex)
        {
            viewModel.StatusMessage = L.Format("Pdf_Failed", ex.Message);
        }
    }

    private async void Import_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = L.Get("Import_Title"),
            FileTypeFilter = [SeatingPlanFile, FilePickerFileTypes.All],
        });
        if (files is not [var file])
        {
            return;
        }

        Arrangement? arrangement;
        await using (var stream = await file.OpenReadAsync())
        {
            arrangement = await viewModel.ReadImportAsync(stream, file.Name);
        }
        if (arrangement is null)
        {
            return;
        }

        if (viewModel.NameExists(arrangement.Name))
        {
            var newName = viewModel.FreeName(arrangement.Name);
            var choice = await new NameExistsWindow(arrangement.Name, newName).ShowDialog<NameExistsChoice>(this);
            switch (choice)
            {
                case NameExistsChoice.NewName:
                    arrangement.Name = newName;
                    break;
                case NameExistsChoice.Cancel:
                    return;
            }
        }

        await viewModel.ImportAsync(arrangement);
    }

    // --- Dragging chairs --------------------------------------------------------

    private void Chair_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: ChairViewModel chair } control)
        {
            return;
        }

        var point = e.GetCurrentPoint(Stage);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _draggedChair = chair;
        _dragStart = new Point(chair.X, chair.Y);
        _dragOffset = new Point(point.Position.X - chair.X, point.Position.Y - chair.Y);
        e.Pointer.Capture(control);
        e.Handled = true;
    }

    private void Chair_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_draggedChair is not { } chair)
        {
            return;
        }

        var position = e.GetPosition(Stage);
        const double radius = ChairViewModel.Diameter / 2;
        chair.X = Math.Clamp(position.X - _dragOffset.X, radius, Arrangement.StageWidth - radius);
        chair.Y = Math.Clamp(position.Y - _dragOffset.Y, radius, Arrangement.StageHeight - radius);
    }

    private void Chair_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_draggedChair is not { } chair)
        {
            return;
        }

        _draggedChair = null;
        e.Pointer.Capture(null);

        // Only an actual move counts as an action for "Undo", not a click.
        if (chair.X != _dragStart.X || chair.Y != _dragStart.Y)
        {
            ViewModel?.ChairMoved(chair, _dragStart.X, _dragStart.Y);
        }
    }

    // --- Editing musicians ------------------------------------------------------

    private async void EditMusician_Click(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is MusicianViewModel musician)
        {
            await EditMusicianAsync(musician);
        }
    }

    private async Task EditMusicianAsync(MusicianViewModel musician)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        var window = new EditMusicianWindow(musician.Name, viewModel.Instruments, musician.Instrument);
        if (await window.ShowDialog<MusicianEdit?>(this) is { } edit)
        {
            viewModel.EditMusician(musician, edit.Name, edit.Instrument);
        }
    }

    // --- Dragging musicians onto a chair ----------------------------------------

    private async void Musician_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: MusicianViewModel musician } control
            || !e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Double-click: edit instead of drag.
        if (e.ClickCount == 2)
        {
            e.Handled = true;
            await EditMusicianAsync(musician);
            return;
        }

        var data = new DataObject();
        data.Set(MusicianFormat, musician.Id.ToString());
        await DragDrop.DoDragDrop(e, data, DragDropEffects.Move);
    }

    private void Stage_DragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = FindTarget(e) is not null ? DragDropEffects.Move : DragDropEffects.None;
    }

    private void Stage_Drop(object? sender, DragEventArgs e)
    {
        if (FindTarget(e) is ({ } musician, { } chair))
        {
            ViewModel?.Seat(musician, chair);
        }
    }

    /// <summary>The dragged musician and the chair the mouse is over, if both are valid.</summary>
    private (MusicianViewModel Musician, ChairViewModel Chair)? FindTarget(DragEventArgs e)
    {
        if (ViewModel is not { } viewModel
            || e.Data.Get(MusicianFormat) is not string id
            || !Guid.TryParse(id, out var musicianId)
            || viewModel.FindMusician(musicianId) is not { } musician
            || (e.Source as Control)?.DataContext is not ChairViewModel chair)
        {
            return null;
        }

        return (musician, chair);
    }
}
