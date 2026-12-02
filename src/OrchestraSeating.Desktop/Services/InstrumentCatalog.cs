using System.Collections.ObjectModel;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Services;

/// <summary>
/// All instruments that can be chosen in the app: the standard instruments plus the custom
/// instruments, sorted by group. Pickers bind directly to <see cref="All"/>.
/// </summary>
public sealed class InstrumentCatalog
{
    // Instruments that occur in an arrangement but are not known anywhere; one fixed object
    // per id, so chairs and musicians with the same unknown instrument belong together.
    private readonly Dictionary<string, Instrument> _unknown = [];

    public ObservableCollection<Instrument> All { get; } = new(StandardInstruments.All);

    public IReadOnlyList<Instrument> Custom => All.Where(IsCustom).ToList();

    public static bool IsCustom(Instrument instrument) => !StandardInstruments.IsStandard(instrument.Id);

    public Instrument Find(string id)
    {
        if (All.FirstOrDefault(i => i.Id == id) is { } instrument)
        {
            return instrument;
        }

        if (!_unknown.TryGetValue(id, out var unknown))
        {
            unknown = new Instrument { Id = id, Name = L.Format("Instrument_Unknown", id), Abbreviation = "?" };
            _unknown[id] = unknown;
        }
        return unknown;
    }

    public bool Exists(string id) => All.Any(i => i.Id == id);

    /// <summary>After a language switch: names that the catalog made up itself follow the new language.</summary>
    public void RefreshTexts()
    {
        foreach (var (id, unknown) in _unknown)
        {
            unknown.Name = L.Format("Instrument_Unknown", id);
        }
    }

    /// <summary>Position in the catalog, to sort musicians in instrument order.</summary>
    public int SortOrder(Instrument instrument)
    {
        var index = All.IndexOf(instrument);
        return index < 0 ? int.MaxValue : index;
    }

    /// <summary>Adds a custom instrument at the end of its group.</summary>
    public void Add(Instrument instrument)
    {
        if (Exists(instrument.Id))
        {
            return;
        }

        var index = All.Count;
        for (var i = All.Count - 1; i >= 0; i--)
        {
            if (All[i].Group <= instrument.Group)
            {
                index = i + 1;
                break;
            }
            index = i;
        }
        All.Insert(index, instrument);
    }

    public void Remove(Instrument instrument)
    {
        if (IsCustom(instrument))
        {
            All.Remove(instrument);
        }
    }
}
