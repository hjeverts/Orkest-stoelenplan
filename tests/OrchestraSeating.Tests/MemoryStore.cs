using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Tests;

/// <summary>A store that keeps everything in memory.</summary>
internal sealed class MemoryStore : IArrangementStore
{
    private readonly Dictionary<string, Arrangement> _arrangements = new(StringComparer.OrdinalIgnoreCase);
    private List<Instrument> _instruments = [];

    public Task<IReadOnlyList<string>> GetNamesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>(_arrangements.Keys.Order().ToList());

    public Task<Arrangement?> LoadAsync(string name, CancellationToken cancellationToken = default)
        => Task.FromResult(_arrangements.GetValueOrDefault(name));

    public Task SaveAsync(Arrangement arrangement, CancellationToken cancellationToken = default)
    {
        _arrangements[arrangement.Name] = arrangement;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Instrument>> GetCustomInstrumentsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Instrument>>(_instruments);

    public Task SaveCustomInstrumentsAsync(IReadOnlyList<Instrument> instruments, CancellationToken cancellationToken = default)
    {
        _instruments = instruments.ToList();
        return Task.CompletedTask;
    }
}
