using CommunityToolkit.Mvvm.ComponentModel;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Desktop.ViewModels;

/// <summary>An item in a picker that shows a translated name; <see cref="Refresh"/> after a language switch.</summary>
public abstract class TranslatedChoice : ObservableObject
{
    public abstract string Name { get; }

    public void Refresh() => OnPropertyChanged(nameof(Name));

    public override string ToString() => Name;
}

public sealed class OrchestraTypeChoice(OrchestraType value) : TranslatedChoice
{
    public OrchestraType Value => value;
    public override string Name => DisplayNames.Of(value);
}

public sealed class InstrumentGroupChoice(InstrumentGroup value) : TranslatedChoice
{
    public InstrumentGroup Value => value;
    public override string Name => DisplayNames.Of(value);
}
