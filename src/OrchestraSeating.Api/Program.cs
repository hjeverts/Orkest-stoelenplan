using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

// For now a simple API that keeps arrangements as JSON files on the server.
// Note: there is no authentication yet — only run it on a trusted network.
var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o => ArrangementJson.Configure(o.SerializerOptions));

// "Opslag:Map" is the setting's name before version 1.3; still read so old configurations keep working.
var storageFolder = Path.Combine(builder.Environment.ContentRootPath,
    builder.Configuration["Storage:Folder"] ?? builder.Configuration["Opslag:Map"] ?? "data");
var store = new JsonFileStore(storageFolder);
builder.Services.AddSingleton<IArrangementStore>(store);

var app = builder.Build();

// Data of version 1.2 and earlier (Dutch file format) is converted once, after a backup.
var migration = await store.MigrateAsync();
if (migration.Migrated)
{
    app.Logger.LogInformation("Converted {Count} arrangements to file format {Version}; backup in {Backup}",
        migration.Converted, SeatingFile.CurrentVersion, migration.BackupFolder);
    foreach (var file in migration.Failed)
    {
        app.Logger.LogWarning("Could not convert {File}; it is only in the backup", file);
    }
}

var arrangements = app.MapGroup("/arrangements");

arrangements.MapGet("/", (IArrangementStore store, CancellationToken ct) => store.GetNamesAsync(ct));

arrangements.MapGet("/{name}", async (string name, IArrangementStore store, CancellationToken ct) =>
{
    try
    {
        return await store.LoadAsync(name, ct) is { } arrangement
            ? Results.Ok(arrangement)
            : Results.NotFound();
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (SeatingFileException ex)
    {
        return Results.Problem($"The stored arrangement \"{name}\" cannot be read: {ex.Message}");
    }
});

arrangements.MapPut("/{name}", async (string name, Arrangement arrangement, IArrangementStore store, CancellationToken ct) =>
{
    arrangement.Name = name;
    try
    {
        await store.SaveAsync(arrangement, ct);
        return Results.NoContent();
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
});

// Custom instruments (the standard instruments are built into the app).
app.MapGet("/instruments", (IArrangementStore store, CancellationToken ct) => store.GetCustomInstrumentsAsync(ct));

app.MapPut("/instruments", async (List<Instrument> instruments, IArrangementStore store, CancellationToken ct) =>
{
    if (instruments.Any(i => string.IsNullOrWhiteSpace(i.Id) || string.IsNullOrWhiteSpace(i.Name)))
    {
        return Results.BadRequest("Every instrument needs an id and a name.");
    }

    await store.SaveCustomInstrumentsAsync(instruments, ct);
    return Results.NoContent();
});

app.Run();
