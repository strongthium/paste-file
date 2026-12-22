using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Strongthium.PasteFile;

/// <summary>
/// Makes Explorer's Paste work for pictures. When a folder or the desktop comes to the front with a picture (or another
/// file's content) on the clipboard, it's put back as a file as well as what it was; when another program comes to the
/// front, the file is taken away again, so that no other program ever sees a file where there was a picture.
/// It lives on the thread that made it, which must have a dispatcher and be single-threaded for COM.
/// </summary>
public sealed class ClipboardWatcher : IDisposable
{
    private static readonly TimeSpan PasteTakes = TimeSpan.FromSeconds(5), RenameWithin = TimeSpan.FromSeconds(15);

    private readonly HwndSource window;
    private readonly Native.WinEventProc foregroundChanged;
    private readonly nint hook;
    private readonly DispatcherTimer retry, leave;
    private int tries;

    // What was last read from the clipboard, and the object of this program's that is on it now, if any.
    private List<ClipFormat>? formats;
    private ClipFile? file;
    private ClipData? placed;
    private bool asFile;
    private uint seen;
    private DateTime pasting;

    private bool enabled = true;

    public ClipboardWatcher()
    {
        Marshal.ThrowExceptionForHR(Math.Min(Native.OleInitialize(0), 0));
        window = new HwndSource(new HwndSourceParameters("paste-file") { ParentWindow = -3, WindowStyle = 0 }); // HWND_MESSAGE
        window.AddHook(WindowMessage);
        if (!Native.AddClipboardFormatListener(window.Handle)) throw new System.ComponentModel.Win32Exception();
        retry = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        retry.Tick += (_, _) =>
        {
            retry.Stop();
            if (enabled) Look();
            else TakeFileAway();
        };
        leave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        leave.Tick += (_, _) => { leave.Stop(); Look(); };
        foregroundChanged = (_, _, _, _, _, _, _) => { tries = 0; Look(); };
        hook = Native.SetWinEventHook(Native.EventForeground, Native.EventForeground, 0, foregroundChanged, 0, 0, 0);
        Look();
    }

    /// <summary>A file was pasted: its full path.</summary>
    public event Action<string>? Pasted;

    /// <summary>Whether it's working. Turned off, the clipboard is left exactly as other programs make it.</summary>
    public bool Enabled
    {
        get => enabled;
        set
        {
            enabled = value;
            if (value) Look();
            else TakeFileAway();
        }
    }

    private nint WindowMessage(nint handle, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == Native.WmClipboardUpdate)
        {
            tries = 0;
            Look();
        }
        return 0;
    }

    private void Look()
    {
        if (!enabled) return;
        var front = Native.GetForegroundWindow();
        if (ExplorerView.IsFolder(front)) Offer();
        // Explorer's menus, the taskbar and its progress window change nothing: a paste may be going on behind them.
        else if (front != 0 && !ExplorerView.IsExplorers(front))
        {
            retry.Stop();
            if (DateTime.UtcNow - pasting < PasteTakes) leave.Start();
            else TakeFileAway();
        }
    }

    private bool IsOurs => placed is not null && Native.OleIsCurrentClipboard(placed) == 0;

    private void Offer()
    {
        if (!enabled) return;
        if (IsOurs)
        {
            if (!asFile) Place(true);
            return;
        }
        placed = null;
        var number = Native.GetClipboardSequenceNumber();
        // Looked at already, and it made no file.
        if (number == seen) return;
        if (!ClipboardReader.TryRead(window.Handle, out formats))
        {
            if (tries++ < 25) retry.Start();
            return;
        }
        seen = number;
        file = formats is null ? null : ClipFile.From(formats);
        if (file is not null) Place(true);
        else formats = null;
    }

    private void Place(bool withFile)
    {
        var target = Native.GetForegroundWindow();
        var data = new ClipData(formats!, withFile ? file : null, () => OnThisThread(() => Name(target)) ?? FileNames.Stem + file!.Extension);
        data.NameTaken += _ => window.Dispatcher.BeginInvoke(() => pasting = DateTime.UtcNow);
        data.ContentTaken += name => window.Dispatcher.BeginInvoke(() => RenameWhenWritten(name));
        if (Native.OleSetClipboard(data) != 0)
        {
            seen = 0;
            if (tries++ < 25) retry.Start();
            return;
        }
        placed = data;
        asFile = withFile;
    }

    /// <summary>Explorer asks for data on threads of COM's own; its windows, and everything here, belong to this one. If it's
    /// busy for too long, null: the paste goes on without.</summary>
    private T? OnThisThread<T>(Func<T> ask) where T : class
    {
        try
        {
            return window.Dispatcher.Invoke(ask, DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromSeconds(3));
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            return null;
        }
    }

    private void TakeFileAway()
    {
        if (asFile && IsOurs) Place(false);
        else if (!IsOurs)
        {
            // Another program has copied something since: what was read isn't needed any more.
            placed = null;
            formats = null;
            file = null;
        }
    }

    // The view and the folders the last name was made for.
    private ExplorerView? target;
    private string[] folders = [];

    /// <summary>The name for the file, at the moment Explorer asks. Paste goes into the folder that's shown or, from a
    /// folder's own menu, into that folder: a name free in both does for either.</summary>
    private string Name(nint placedFor)
    {
        var front = Native.GetForegroundWindow();
        target = ExplorerView.In(ExplorerView.IsFolder(front) ? front : placedFor);
        folders = target is null ? [] : target.SelectedFolder() is { } selected ? [target.Folder, selected] : [target.Folder];
        return FileNames.Next(file!.Extension, folders);
    }

    private void RenameWhenWritten(string name)
    {
        pasting = DateTime.UtcNow;
        var (view, places, length, until) = (target, folders, file!.Bytes.Length, DateTime.UtcNow + RenameWithin);
        if (view is null) return;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        timer.Tick += (_, _) =>
        {
            var path = places.Select(folder => Path.Combine(folder, name)).FirstOrDefault(path => IsWritten(path, length));
            if (path is null)
            {
                if (DateTime.UtcNow > until) timer.Stop();
                return;
            }
            // In the folder that's shown, it's named there and then; in one inside it, it can't be seen.
            var shown = path == Path.Combine(view.Folder, name);
            if (shown && ExplorerView.IsExplorers(Native.GetForegroundWindow()) && !view.TryRename(name) && DateTime.UtcNow <= until) return;
            timer.Stop();
            Pasted?.Invoke(path);
        };
        timer.Start();
    }

    private static bool IsWritten(string path, long length)
    {
        try
        {
            if (new FileInfo(path) is not { Exists: true } info || info.Length != length) return false;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Leaves the clipboard as it was copied, for after this program has quit.</summary>
    public void Dispose()
    {
        enabled = false;
        retry.Stop();
        leave.Stop();
        Native.UnhookWinEvent(hook);
        Native.RemoveClipboardFormatListener(window.Handle);
        TakeFileAway();
        if (IsOurs) Native.OleFlushClipboard();
        window.Dispose();
    }
}
