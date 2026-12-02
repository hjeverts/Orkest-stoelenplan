using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.ViewModels;

public partial class ChairViewModel : ObservableObject
{
    public const double Diameter = 60;

    private readonly Action<ChairViewModel> _clear;
    private readonly Action<ChairViewModel> _remove;

    public ChairViewModel(Chair model, Instrument instrument, MusicianViewModel? musician,
        Action<ChairViewModel> clear, Action<ChairViewModel> remove)
    {
        Id = model.Id;
        Instrument = instrument;
        Part = model.Part.Trim();
        _x = model.X;
        _y = model.Y;
        _musician = musician;
        _clear = clear;
        _remove = remove;
    }

    public Guid Id { get; }
    public Instrument Instrument { get; }
    public string Part { get; }

    /// <summary>Centre of the chair in stage coordinates.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Left))]
    private double _x;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Top))]
    private double _y;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name), nameof(ToolTip))]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    private MusicianViewModel? _musician;

    /// <summary>Top-left corner for Canvas.Left/Top, derived from the centre.</summary>
    public double Left => X - Diameter / 2;
    public double Top => Y - Diameter / 2;

    /// <summary>The small text at the top of the chair, e.g. "Kl 2" or "Cor Solo".</summary>
    public string Label => Part.Length == 0 ? Instrument.Abbreviation : $"{Instrument.Abbreviation} {Part}";

    public string Name => Musician?.Name ?? "";
    public IBrush Color => InstrumentBrushes.Get(Instrument.Color);

    private string Description => Part.Length == 0 ? Instrument.Name : $"{Instrument.Name} ({Part})";

    public string ToolTip => Musician is null
        ? L.Format("Chair_ToolTipEmpty", Description)
        : $"{Musician.Name} – {Description}";

    /// <summary>After a language switch: the texts above are put together again.</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(Label));
        OnPropertyChanged(nameof(ToolTip));
    }

    public Chair ToModel() => new()
    {
        Id = Id,
        InstrumentId = Instrument.Id,
        Part = Part,
        X = X,
        Y = Y,
        MusicianId = Musician?.Id,
    };

    [RelayCommand(CanExecute = nameof(IsOccupied))]
    private void Clear() => _clear(this);

    private bool IsOccupied() => Musician is not null;

    [RelayCommand]
    private void Remove() => _remove(this);
}
