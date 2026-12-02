using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.ViewModels;

public partial class MusicianViewModel(Musician model, Instrument instrument, Action<MusicianViewModel> remove)
    : ObservableObject
{
    public Guid Id => model.Id;
    public string Name => model.Name;
    public Instrument Instrument => instrument;
    public string InstrumentName => instrument.Name;
    public IBrush Color => InstrumentBrushes.Get(instrument.Color);

    /// <summary>Whether this musician already has a chair; kept up to date by the main window.</summary>
    [ObservableProperty]
    private bool _isSeated;

    public Musician Model => model;

    [RelayCommand]
    private void Remove() => remove(this);
}
