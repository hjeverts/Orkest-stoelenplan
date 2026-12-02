using OrchestraSeating.Desktop.Localization;
using OrchestraSeating.Desktop.ViewModels;
using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Tests;

/// <summary>A filled-in symphony orchestra with invented names, for screenshots and layout checks.</summary>
internal static class DemoArrangement
{
    private static readonly (string Name, string Instrument)[] Musicians =
    [
        ("Anna de Wit", StandardInstruments.Violin), ("Bram Kuipers", StandardInstruments.Violin),
        ("Chloé Martin", StandardInstruments.Violin), ("Daan Visser", StandardInstruments.Violin),
        ("Eva Jansen", StandardInstruments.Violin), ("Femke Bos", StandardInstruments.Violin),
        ("Greta Hofmann", StandardInstruments.Viola), ("Hugo Smit", StandardInstruments.Viola),
        ("Iris Mulder", StandardInstruments.Cello), ("Jonas Weber", StandardInstruments.Cello),
        ("Karin Peters", StandardInstruments.DoubleBass), ("Lars Dekker", StandardInstruments.Flute),
        ("Mila Brouwer", StandardInstruments.Oboe), ("Noah Schulz", StandardInstruments.Clarinet),
        ("Olivia Meijer", StandardInstruments.Bassoon), ("Pieter Vos", StandardInstruments.Horn),
        ("Quinten Bakker", StandardInstruments.Horn), ("Rosa Klein", StandardInstruments.Trumpet),
        ("Sem de Jong", StandardInstruments.Trombone), ("Tess Hendriks", StandardInstruments.Timpani),
    ];

    public static MainWindowViewModel Create(string name)
    {
        var viewModel = new MainWindowViewModel(new MemoryStore())
        {
            ArrangementName = name,
            SelectedOrchestraType = OrchestraType.SymphonyOrchestra,
        };
        foreach (var (musician, instrument) in Musicians)
        {
            viewModel.NewMusicianName = musician;
            viewModel.NewMusicianInstrument = viewModel.Catalog.Find(instrument);
            viewModel.AddMusicianCommand.Execute(null);
        }
        viewModel.AutoSeatCommand.Execute(null);
        viewModel.NewMusicianName = "Uma Fischer";
        viewModel.NewMusicianInstrument = viewModel.Catalog.Find(StandardInstruments.AltoSaxophone);
        viewModel.AddMusicianCommand.Execute(null);
        viewModel.StatusMessage = L.Get("Main_Welcome");
        return viewModel;
    }
}
