using Microsoft.Win32;

namespace Strongthium.PasteFile.App;

/// <summary>Starts paste-file, in the tray, when the user signs in to Windows: a value in the Run key of
/// HKEY_CURRENT_USER, the only thing this program keeps on the PC, and only if it's asked to.</summary>
internal static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "Strongthium paste-file";

    private static string Command => $"\"{Environment.ProcessPath}\" --tray";

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(Name) is string;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(Name, Command);
            else key.DeleteValue(Name, throwOnMissingValue: false);
        }
    }

    /// <summary>When the program has been moved since, starts it from where it is now.</summary>
    public static void Refresh()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue(Name) is string old && old != Command) key.SetValue(Name, Command);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // The old one stays.
        }
    }
}
