using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace OrchestraSeating.Shared.Models;

/// <summary>Instrument groups, in the order they appear in pickers.</summary>
public enum InstrumentGroup
{
    Strings,
    Woodwinds,
    Saxophones,
    Brass,
    Percussion,
    RhythmSection,
    Other,
}

/// <summary>
/// An instrument that chairs and musicians belong to. The standard instruments are in
/// <see cref="StandardInstruments"/>; users can add custom instruments. Name and abbreviation
/// report changes, so screens follow when the app translates a standard instrument.
/// </summary>
public sealed class Instrument : INotifyPropertyChanged
{
    private string _name = "";
    private string _abbreviation = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Fixed key that chairs and musicians use to refer to the instrument.</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name
    {
        get => _name;
        set => Set(ref _name, value);
    }

    /// <summary>Short label that fits on a chair in the plan, e.g. "Cl" or "A.sax".</summary>
    [JsonPropertyName("abbreviation")]
    public string Abbreviation
    {
        get => _abbreviation;
        set => Set(ref _abbreviation, value);
    }

    [JsonPropertyName("group")]
    public InstrumentGroup Group { get; set; } = InstrumentGroup.Other;

    /// <summary>Chair background colour as a hex code; light enough for black text.</summary>
    [JsonPropertyName("color")]
    public string Color { get; set; } = "#DDDDDD";

    public override string ToString() => Name;

    private void Set(ref string field, string value, [CallerMemberName] string property = "")
    {
        if (field != value)
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
    }
}
