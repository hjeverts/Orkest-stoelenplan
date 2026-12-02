using OrchestraSeating.Shared.Models;
using OrchestraSeating.Shared.Storage;

// For now a simple API that keeps arrangements as JSON files on the server.
// Note: there is no authentication yet — only run it on a trusted network.
var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o => ArrangementJson.Configure(o.SerializerOptions));

// "Opslag:Map" is the setting's name before version 1.3; still read so old configurations keep working.
var storageFolder = Path.Combine(builder.Environment.ContentRootPath,
    builder.Configuration["Storage:Folder"] ?? builder.Configuration["Opslag:Map"] ?? "data");
builder.Services.AddSingleton<IArrangementStore>(new JsonFileStore(storageFolder));

var app = builder.Build();

var arrangements = app.MapGroup("/opstellingen");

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
app.MapGet("/instrumenten", (IArrangementStore store, CancellationToken ct) => store.GetCustomInstrumentsAsync(ct));

app.MapPut("/instrumenten", async (List<Instrument> instruments, IArrangementStore store, CancellationToken ct) =>
{
    if (instruments.Any(i => string.IsNullOrWhiteSpace(i.Id) || string.IsNullOrWhiteSpace(i.Name)))
    {
        return Results.BadRequest("Every instrument needs an id and a name.");
    }

    await store.SaveCustomInstrumentsAsync(instruments, ct);
    return Results.NoContent();
});

app.Run();
