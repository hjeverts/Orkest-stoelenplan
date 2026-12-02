using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Desktop.ViewModels;

public sealed record ColorOption(string Hex)
{
    public IBrush Brush => InstrumentBrushes.Get(Hex);
}

/// <summary>One line in the instrument list of the management window.</summary>
public partial class InstrumentRow(Instrument instrument, Func<InstrumentRow, Task> remove) : ObservableObject
{
    public Instrument Instrument => instrument;
    public string Name => instrument.Name;
    public string Abbreviation => instrument.Abbreviation;
    public string Group => DisplayNames.Of(instrument.Group);
    public IBrush Color => InstrumentBrushes.Get(instrument.Color);
    public bool IsCustom => InstrumentCatalog.IsCustom(instrument);

    [RelayCommand(CanExecute = nameof(IsCustom))]
    private Task RemoveAsync() => remove(this);
}

/// <summary>
/// Window to add or remove custom instruments. Changes go straight into the catalog (and so
/// into the pickers of the main window) and are saved.
/// </summary>
public partial class ManageInstrumentsViewModel : ObservableObject
{
    private readonly InstrumentCatalog _catalog;
    private readonly IArrangementStore _store;
    private readonly Func<Instrument, bool> _isInUse;

    public ManageInstrumentsViewModel(InstrumentCatalog catalog, IArrangementStore store, Func<Instrument, bool> isInUse)
    {
        _catalog = catalog;
        _store = store;
        _isInUse = isInUse;
        _color = ColorOptions[0];
        _group = Groups[^1];
        _statusMessage = L.Get("ManageInstruments_Intro");
        RefreshRows();
    }

    public ObservableCollection<InstrumentRow> Rows { get; } = [];
    public IReadOnlyList<InstrumentGroupChoice> Groups { get; } =
        Enum.GetValues<InstrumentGroup>().Select(g => new InstrumentGroupChoice(g)).ToList();
    public IReadOnlyList<ColorOption> ColorOptions { get; } = InstrumentBrushes.Palette.Select(h => new ColorOption(h)).ToList();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string _name = "";

    [ObservableProperty]
    private string _abbreviation = "";

    /// <summary>Group of the new instrument; "Other" to start with (the last group).</summary>
    [ObservableProperty]
    private InstrumentGroupChoice _group;

    [ObservableProperty]
    private ColorOption _color;

    [ObservableProperty]
    private string _statusMessage;

    private bool CanAdd() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAsync()
    {
        var name = Name.Trim();
        if (_catalog.All.Any(i => string.Equals(i.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            StatusMessage = L.Format("ManageInstruments_Exists", name);
            return;
        }

        var abbreviation = Abbreviation.Trim();
        var instrument = new Instrument
        {
            Id = StandardInstruments.CustomIdPrefix + Guid.NewGuid().ToString("N")[..12],
            Name = name,
            Abbreviation = abbreviation.Length > 0 ? abbreviation : name[..Math.Min(4, name.Length)],
            Group = Group.Value,
            Color = Color.Hex,
        };

        _catalog.Add(instrument);
        RefreshRows();
        Name = "";
        Abbreviation = "";
        Color = ColorOptions[(ColorOptions.ToList().IndexOf(Color) + 1) % ColorOptions.Count];

        StatusMessage = await SaveAsync()
            ? L.Format("ManageInstruments_Added", instrument.Name)
            : StatusMessage;
    }

    private async Task RemoveAsync(InstrumentRow row)
    {
        if (_isInUse(row.Instrument))
        {
            StatusMessage = L.Format("ManageInstruments_InUse", row.Name);
            return;
        }

        _catalog.Remove(row.Instrument);
        RefreshRows();
        StatusMessage = await SaveAsync()
            ? L.Format("ManageInstruments_Removed", row.Name)
            : StatusMessage;
    }

    private async Task<bool> SaveAsync()
    {
        try
        {
            await _store.SaveCustomInstrumentsAsync(_catalog.Custom);
            return true;
        }
        catch (Exception ex)
        {
            StatusMessage = L.Format("ManageInstruments_SaveFailed", ex.Message);
            return false;
        }
    }

    private void RefreshRows()
    {
        Rows.Clear();
        foreach (var instrument in _catalog.All)
        {
            Rows.Add(new InstrumentRow(instrument, RemoveAsync));
        }
    }
}
