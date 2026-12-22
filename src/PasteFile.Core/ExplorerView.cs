using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;

namespace Strongthium.PasteFile;

/// <summary>A folder shown by Explorer, in a window's tab or as the desktop.</summary>
internal sealed class ExplorerView
{
    // SelectItem's flags: select it, let go of the others, scroll to it, focus it, and start renaming.
    private const int Rename = 0x3 | 0x4 | 0x8 | 0x10;

    private readonly dynamic view;

    private ExplorerView(dynamic view, string folder)
    {
        this.view = view;
        Folder = folder;
    }

    public string Folder { get; }

    /// <summary>Whether a window is one that Explorer shows a folder in, or the desktop.</summary>
    public static bool IsFolder(nint window)
    {
        switch (Native.ClassOf(window))
        {
            case "CabinetWClass": return true;
            case "Progman" or "WorkerW": return IsExplorers(window);
            default: return false;
        }
    }

    /// <summary>Whether a window is Explorer's: a folder, but also the taskbar, a menu or the progress of a copy.</summary>
    public static bool IsExplorers(nint window)
    {
        Native.GetWindowThreadProcessId(window, out var process);
        Native.GetWindowThreadProcessId(Native.GetShellWindow(), out var shell);
        if (process != 0 && process == shell) return true;
        try
        {
            using var owner = Process.GetProcessById((int)process);
            return owner.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>The folder in a window (the tab in front, where it has tabs), or null if it shows none that's on a disk.</summary>
    public static ExplorerView? In(nint window)
    {
        try
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", throwOnError: true)!)!;
            var browser = Native.ClassOf(window) == "CabinetWClass" ? Tab(shell.Windows(), window) : Desktop(shell.Windows());
            if (browser is null) return null;
            var view = browser.Document;
            string path = view.Folder.Self.Path;
            return Path.IsPathFullyQualified(path) ? new ExplorerView(view, path) : null;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return null;
        }
    }

    private static dynamic? Tab(dynamic windows, nint window)
    {
        // The tab in front is the first of its kind among the window's children.
        var front = Native.FindWindowEx(window, 0, "ShellTabWindowClass", null);
        dynamic? any = null;
        for (var i = 0; i < (int)windows.Count; i++)
        {
            var browser = windows.Item(i);
            if (browser is null || (nint)(long)browser.HWND != window) continue;
            any = browser;
            if (front == 0 || WindowOf((object)browser) == front) return browser;
        }
        return any;
    }

    private static dynamic? Desktop(dynamic windows)
    {
        const int DesktopFolder = 0, IsDesktop = 8, NeedObject = 1;
        var found = 0;
        return windows.FindWindowSW(DesktopFolder, null, IsDesktop, ref found, NeedObject);
    }

    private static nint WindowOf(object browser)
    {
        var topLevelBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
        var oleWindow = typeof(IOleWindow).GUID;
        if (browser is not IServiceProvider services || services.QueryService(ref topLevelBrowser, ref oleWindow, out var found) != 0) return 0;
        return found is IOleWindow window && window.GetWindow(out var handle) == 0 ? handle : 0;
    }

    /// <summary>The one folder that's selected, which is where Paste in its own menu puts things.</summary>
    public string? SelectedFolder()
    {
        try
        {
            var items = view.SelectedItems();
            if ((int)items.Count != 1) return null;
            var item = items.Item(0);
            string path = item.Path;
            return Directory.Exists(path) ? path : null;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return null;
        }
    }

    /// <summary>Selects a file and starts renaming it, as Explorer does with a new one. False if the view doesn't have it (yet).</summary>
    public bool TryRename(string name)
    {
        try
        {
            var item = view.Folder.ParseName(name);
            if (item is null) return false;
            view.SelectItem(item, Rename);
            return true;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return false;
        }
    }

    private static bool IsExpected(Exception exception) =>
        exception is COMException or RuntimeBinderException or InvalidCastException or ArgumentException or FileNotFoundException
            or UnauthorizedAccessException or NotImplementedException or NullReferenceException or System.Reflection.TargetInvocationException;

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object? found);
    }

    [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IOleWindow
    {
        [PreserveSig] int GetWindow(out nint window);
        [PreserveSig] int ContextSensitiveHelp(bool enter);
    }
}
