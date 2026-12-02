using System.Collections.ObjectModel;
using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.Services;

/// <summary>
/// All instruments that can be chosen in the app: the standard instruments plus the custom
/// instruments, sorted by group. Pickers bind directly to <see cref="All"/>. The standard
/// instruments are copies with the name and abbreviation in the chosen language; custom
/// instruments keep the name the user gave them.
/// </summary>
public sealed class InstrumentCatalog
{
    // Instruments that occur in an arrangement but are not known anywhere; one fixed object
    // per id, so chairs and musicians with the same unknown instrument belong together.
    private readonly Dictionary<string, Instrument> _unknown = [];

    public ObservableCollection<Instrument> All { get; } = new(StandardInstruments.All.Select(Translated));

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

    /// <summary>After a language switch: standard instruments and unknown ones get their texts in the new language.</summary>
    public void RefreshTexts()
    {
        foreach (var instrument in All.Where(i => !IsCustom(i)))
        {
            Translate(instrument);
        }
        foreach (var (id, unknown) in _unknown)
        {
            unknown.Name = L.Format("Instrument_Unknown", id);
        }
    }

    private static Instrument Translated(Instrument standard)
    {
        var copy = new Instrument { Id = standard.Id, Group = standard.Group, Color = standard.Color };
        Translate(copy);
        return copy;
    }

    private static void Translate(Instrument instrument)
    {
        instrument.Name = L.Get($"Instrument_{instrument.Id}");
        instrument.Abbreviation = L.Get($"Instrument_{instrument.Id}_Abbreviation");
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
