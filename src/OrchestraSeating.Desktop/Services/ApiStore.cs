using System.Net;
using System.Net.Http.Json;
using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Desktop.Services;

/// <summary>Stores arrangements through the OrchestraSeating.Api instead of locally.</summary>
public sealed class ApiStore(HttpClient http) : IArrangementStore
{
    private const string ArrangementsRoute = "arrangements";
    private const string InstrumentsRoute = "instruments";

    public async Task<IReadOnlyList<string>> GetNamesAsync(CancellationToken cancellationToken = default)
        => await http.GetFromJsonAsync<List<string>>(ArrangementsRoute, ArrangementJson.Options, cancellationToken) ?? [];

    public async Task<Arrangement?> LoadAsync(string name, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync(PathFor(name), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Arrangement>(ArrangementJson.Options, cancellationToken);
    }

    public async Task SaveAsync(Arrangement arrangement, CancellationToken cancellationToken = default)
    {
        using var response = await http.PutAsJsonAsync(PathFor(arrangement.Name), arrangement, ArrangementJson.Options, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<Instrument>> GetCustomInstrumentsAsync(CancellationToken cancellationToken = default)
        => await http.GetFromJsonAsync<List<Instrument>>(InstrumentsRoute, ArrangementJson.Options, cancellationToken) ?? [];

    public async Task SaveCustomInstrumentsAsync(IReadOnlyList<Instrument> instruments, CancellationToken cancellationToken = default)
    {
        using var response = await http.PutAsJsonAsync(InstrumentsRoute, instruments, ArrangementJson.Options, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string PathFor(string name) => ArrangementsRoute + "/" + Uri.EscapeDataString(name.Trim());
}
