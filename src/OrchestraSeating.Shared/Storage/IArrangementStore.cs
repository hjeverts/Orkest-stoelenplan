using OrchestraSeating.Shared.Models;

namespace OrchestraSeating.Shared.Storage;

/// <summary>
/// Place where arrangements (by name) and custom instruments are kept. The desktop app uses
/// <see cref="JsonFileStore"/> locally or, with a backend, an HTTP variant that talks to the API.
/// </summary>
public interface IArrangementStore
{
    Task<IReadOnlyList<string>> GetNamesAsync(CancellationToken cancellationToken = default);
    Task<Arrangement?> LoadAsync(string name, CancellationToken cancellationToken = default);
    Task SaveAsync(Arrangement arrangement, CancellationToken cancellationToken = default);

    /// <summary>The instruments users added themselves (not the standard instruments).</summary>
    Task<IReadOnlyList<Instrument>> GetCustomInstrumentsAsync(CancellationToken cancellationToken = default);
    Task SaveCustomInstrumentsAsync(IReadOnlyList<Instrument> instruments, CancellationToken cancellationToken = default);
}
