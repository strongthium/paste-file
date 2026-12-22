using System.Windows;

namespace Strongthium.PasteFile.App;

/// <summary>
/// The command line: <c>paste-file</c> opens its window; <c>--tray</c> starts it with the tray icon alone;
/// <c>--about</c> opens About. <c>--sample</c> shows the windows with made-up data and touches neither the clipboard nor
/// anything else, and <c>--theme light|dark</c> sets the look rather than following Windows (for the README's
/// pictures). <c>--wait-for pid</c> is how an update starts the new program.
/// </summary>
internal static class Program
{
    public static bool Sample { get; private set; }
    public static bool InTray { get; private set; }
    public static bool ShowAbout { get; private set; }

    private const string Running = @"Local\Strongthium.paste-file";
    private static EventWaitHandle? startedAgain;

    [STAThread]
    private static int Main(string[] args)
    {
        string? theme = null;
        int? waitFor = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--sample": Sample = true; break;
                case "--tray": InTray = true; break;
                case "--about": ShowAbout = true; break;
                case "--theme" when i + 1 < args.Length: theme = args[++i]; break;
                case "--wait-for" when i + 1 < args.Length && int.TryParse(args[i + 1], out var pid):
                    waitFor = pid;
                    i++;
                    break;
            }
        }

        // Updated: the copy that started this one is quitting, and its file can go once it has.
        Updater.Tidy(waitFor);

        // One copy at a time: a second one opens the first one's window and quits.
        if (!Sample)
        {
            startedAgain = new EventWaitHandle(false, EventResetMode.AutoReset, Running, out var first);
            if (!first)
            {
                if (!InTray) startedAgain.Set();
                return 0;
            }
        }

        var app = new App();
        app.InitializeComponent();
        app.ThemeMode = theme switch
        {
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            _ => ThemeMode.System,
        };
        return app.Run();
    }

    public static void WhenStartedAgain(Action open) =>
        ThreadPool.RegisterWaitForSingleObject(startedAgain!, (_, _) => open(), null, Timeout.Infinite, executeOnlyOnce: false);
}
