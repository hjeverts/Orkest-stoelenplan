using Avalonia;
using OrchestraSeating.Desktop.Services;

namespace OrchestraSeating.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == ConvertCommand.Name)
        {
            return ConvertCommand.Run(args[1..]);
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Linux: draw tooltips, drop-down lists and menus inside the window instead of as
            // separate X11 windows. Some compositors (e.g. Hyprland through XWayland) blur such
            // a small transparent window and show the tooltip as a blurred patch without text.
            .With(new X11PlatformOptions { OverlayPopups = true })
            .WithInterFont()
            .LogToTrace();
}
