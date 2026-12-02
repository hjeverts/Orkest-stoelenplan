using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using OrchestraSeating.Desktop.Services;
using OrchestraSeating.Desktop.ViewModels;
using OrchestraSeating.Desktop.Views;
using OrchestraSeating.Shared.Storage;

namespace OrchestraSeating.Desktop;

public partial class App : Application
{
    /// <summary>
    /// When this environment variable is set (e.g. <c>http://localhost:5731/</c>) the app talks
    /// to the API instead of storing locally.
    /// </summary>
    private const string ApiUrlVariable = "ORKEST_STOELENPLAN_API_URL";

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var store = CreateStore();
            var viewModel = new MainWindowViewModel(store);
            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
            };

            // Local data of version 1.2 and earlier is converted to the current format first.
            Func<Task<MigrationReport>>? migrate = store is JsonFileStore files ? () => files.MigrateAsync() : null;
            desktop.MainWindow.Opened += async (_, _) => await viewModel.InitializeAsync(migrate);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static IArrangementStore CreateStore()
    {
        var apiUrl = Environment.GetEnvironmentVariable(ApiUrlVariable);
        if (!string.IsNullOrWhiteSpace(apiUrl))
        {
            // BaseAddress must end with a '/', otherwise the last path segment is dropped.
            return new ApiStore(new HttpClient { BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/") });
        }

        // The data folder keeps the product name, so existing data is found after the rename.
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Orkest.Stoelenplan");
        return new JsonFileStore(folder);
    }
}
