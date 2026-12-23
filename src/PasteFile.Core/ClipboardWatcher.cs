using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Strongthium.PasteFile;

/// <summary>
/// Makes Explorer's Paste work for what isn't a file. When a folder or the desktop comes to the front with a picture (or another
/// file's content) on the clipboard, it's put back as a file as well as what it was; when another program comes to the
/// front, the file is taken away again, so that no other program ever sees a file where there was a picture.
/// In a folder that needs an administrator's permission, it's put back as a file saved for Explorer to copy, so that
/// Explorer asks for the permission as it does for any file.
/// Text and cells are left as the program that copied them made them until a paste is about to happen: the right button,
/// Ctrl or the menu key goes down in a folder.
/// It lives on the thread that made it, which must have a dispatcher and be single-threaded for COM.
/// </summary>
public sealed class ClipboardWatcher : IDisposable
{
    private static readonly TimeSpan PasteTakes = TimeSpan.FromSeconds(5), RenameWithin = TimeSpan.FromSeconds(15),
        PermissionTakes = TimeSpan.FromMinutes(10);

    private readonly HwndSource window;
    private readonly Native.WinEventProc foregroundChanged, titleChanged;
    private readonly nint hook;
    private readonly DispatcherTimer retry, leave, settle, front, keys;
    private int tries;
    private nint looked;

    // What was last read from the clipboard, and the object of this program's that is on it now, if any.
    private List<ClipFormat>? formats;
    private ClipFile? file;
    private ClipData? placed;
    private bool asFile, asSaved;

    // It was read and makes a file, and waits for a paste; and whether the folder in front needs permission.
    private bool waiting, waitingSaved;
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
        // A folder window's title changes with the folder or the tab, a moment before or after it shows it.
        settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        settle.Tick += (_, _) => { settle.Stop(); Look(); };
        titleChanged = (_, _, changed, objectId, _, _, _) =>
        {
            if (objectId != 0 || changed != Native.GetForegroundWindow() || !ExplorerView.IsFolder(changed)) return;
            settle.Stop();
            settle.Start();
        };
        foregroundChanged = (_, _, _, _, _, _, _) => { tries = 0; Look(); };
        // Windows can announce a window seconds before it's in front, and say nothing when it gets there.
        front = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        front.Tick += (_, _) =>
        {
            if (Native.GetForegroundWindow() == looked) return;
            tries = 0;
            Look();
        };
        front.Start();
        keys = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(10) };
        keys.Tick += (_, _) => PlaceIfPasting();
        SavedFile.DeleteAll();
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
        var window = looked = Native.GetForegroundWindow();
        if (ExplorerView.IsFolder(window))
        {
            Follow(window);
            Offer();
            return;
        }
        keys.Stop();
        // Explorer's menus, the taskbar and its progress window change nothing: a paste may be going on behind them.
        if (window != 0 && !ExplorerView.IsExplorers(window))
        {
            retry.Stop();
            if (DateTime.UtcNow - pasting < PasteTakes) leave.Start();
            else TakeFileAway();
        }
    }

    private nint titleHook;
    private uint followed;

    /// <summary>Watches the titles of one process's windows: the Explorer that was last in front.</summary>
    private void Follow(nint front)
    {
        Native.GetWindowThreadProcessId(front, out var process);
        if (process == followed) return;
        if (titleHook != 0) Native.UnhookWinEvent(titleHook);
        followed = process;
        titleHook = process == 0 ? 0 : Native.SetWinEventHook(Native.EventNameChange, Native.EventNameChange, 0, titleChanged, process, 0, 0);
    }

    private static bool NeedsPermission(nint front) => ExplorerView.In(front) is { } view && SavedFile.NeedsPermission(view.Folder);

    private bool IsOurs => placed is not null && Native.OleIsCurrentClipboard(placed) == 0;

    private void Offer()
    {
        if (!enabled) return;
        if (IsOurs)
        {
            waiting = false;
            if (!asFile || asSaved != NeedsPermission(Native.GetForegroundWindow())) Place(true);
            return;
        }
        placed = null;
        var number = Native.GetClipboardSequenceNumber();
        // Looked at already: it made no file, or one that's waiting.
        if (number == seen)
        {
            if (waiting) Wait();
            return;
        }
        waiting = false;
        if (!ClipboardReader.TryRead(window.Handle, out formats))
        {
            if (tries++ < 25) retry.Start();
            return;
        }
        // Having a format made can count as a change.
        seen = Native.GetClipboardSequenceNumber();
        file = formats is null ? null : ClipFile.From(formats);
        // It describes an object that only the program that copied it can give.
        formats?.RemoveAll(format => ClipFile.IsDescription(format.Name));
        if (file is { IsText: true }) Wait();
        else if (file is not null) Place(true);
        else formats = null;
    }

    /// <summary>Has everything ready, so that there's nothing left to ask Explorer or the other program when it's time.</summary>
    private void Wait()
    {
        waiting = true;
        waitingSaved = NeedsPermission(Native.GetForegroundWindow());
        keys.Start();
    }

    private void PlaceIfPasting()
    {
        const int LeftButton = 1, RightButton = 2, Control = 0x11, MenuKey = 0x5D, F10 = 0x79, SwappedButtons = 23;
        static bool IsDown(int key) => Native.GetAsyncKeyState(key) < 0;
        if (!waiting || !enabled || !ExplorerView.IsFolder(Native.GetForegroundWindow()))
        {
            keys.Stop();
            return;
        }
        if (!IsDown(Native.GetSystemMetrics(SwappedButtons) != 0 ? LeftButton : RightButton) && !IsDown(Control) && !IsDown(MenuKey) && !IsDown(F10)) return;
        keys.Stop();
        // Something else has been copied since: that has its own turn.
        if (Native.GetClipboardSequenceNumber() != seen) Look();
        else Place(true, waitingSaved);
    }

    private void Place(bool withFile) => Place(withFile, withFile && NeedsPermission(Native.GetForegroundWindow()));

    private void Place(bool withFile, bool asSaving)
    {
        var target = Native.GetForegroundWindow();
        var content = file;
        var data = new ClipData(formats!, withFile ? content : null, () => OnThisThread(() => Name(target)) ?? FileNames.Stem + content!.Extension,
            asSaving ? () => OnThisThread(() => Save(content!, target)) : null);
        data.NameTaken += _ => window.Dispatcher.BeginInvoke(() => pasting = DateTime.UtcNow);
        data.ContentTaken += name => window.Dispatcher.BeginInvoke(() => RenameWhenWritten(name, file!.Bytes.Length));
        if (Native.OleSetClipboard(data) != 0)
        {
            seen = 0;
            if (tries++ < 25) retry.Start();
            return;
        }
        placed = data;
        waiting = false;
        asFile = withFile;
        asSaved = asSaving;
    }

    /// <summary>Explorer asks for data on threads of COM's own; its windows, and everything here, belong to this one. If it's
    /// busy for too long, null: the paste goes on without.</summary>
    private T? OnThisThread<T>(Func<T?> ask) where T : class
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
        keys.Stop();
        if (asFile && IsOurs) Place(false);
        // Still the other program's own, and ready for when a folder comes back.
        else if (!IsOurs && !(waiting && Native.GetClipboardSequenceNumber() == seen))
        {
            waiting = false;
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

    private SavedFile? saved;

    /// <summary>The content as a real file, for Explorer to copy with an administrator's permission. Explorer asks for it
    /// several times in one paste, and is given the same one.</summary>
    private string? Save(ClipFile content, nint placedFor)
    {
        pasting = DateTime.UtcNow;
        var name = Name(placedFor);
        if (saved is { } last && last.IsFor(content, name, folders))
        {
            last.Until = DateTime.UtcNow + PermissionTakes;
            return last.FullPath;
        }
        if (SavedFile.TryCreate(content, name, folders) is not { } made) return null;
        made.Until = DateTime.UtcNow + PermissionTakes;
        saved = made;
        if (target is { } view) RenameWhenCopied(made, view);
        return made.FullPath;
    }

    /// <summary>Waits for the permission to be given and the copy made, or for neither to happen for long enough.</summary>
    private void RenameWhenCopied(SavedFile file, ExplorerView view)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        string? path = null;
        timer.Tick += (_, _) =>
        {
            if (path is null)
            {
                path = file.Folders.Select(folder => Path.Combine(folder, file.Name)).FirstOrDefault(path => IsWritten(path, file.Length));
                if (path is null && DateTime.UtcNow <= file.Until) return;
                var isLast = saved == file;
                if (isLast) saved = null;
                file.Delete();
                if (path is null || !isLast)
                {
                    timer.Stop();
                    return;
                }
                file.Until = DateTime.UtcNow + RenameWithin;
            }
            // Windows' question has only just closed: the folder takes a moment to come back to the front.
            if (path == Path.Combine(view.Folder, file.Name) && DateTime.UtcNow <= file.Until
                && !(ExplorerView.IsFolder(Native.GetForegroundWindow()) && view.TryRename(file.Name))) return;
            timer.Stop();
            Pasted?.Invoke(path);
        };
        timer.Start();
    }

    private void RenameWhenWritten(string name, int length)
    {
        pasting = DateTime.UtcNow;
        var (view, places, until) = (target, folders, DateTime.UtcNow + RenameWithin);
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

    internal static bool IsWritten(string path, long length)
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
        settle.Stop();
        front.Stop();
        keys.Stop();
        Native.UnhookWinEvent(hook);
        if (titleHook != 0) Native.UnhookWinEvent(titleHook);
        Native.RemoveClipboardFormatListener(window.Handle);
        TakeFileAway();
        if (IsOurs) Native.OleFlushClipboard();
        window.Dispose();
        SavedFile.DeleteAll();
    }
}
