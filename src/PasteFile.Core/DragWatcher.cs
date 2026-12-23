using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Strongthium.PasteFile;

/// <summary>
/// Lets a picture, cells or text be dragged from a program to a folder or the desktop, where it becomes a file. Explorer
/// refuses these, so while one is dragged over a folder, a window of this program's that can't be seen lies on the part
/// that shows the files, and takes the drop. Files being dragged are Explorer's: for those it steps aside at once.
/// It lives on the thread that made it, which must have a dispatcher and be single-threaded for COM.
/// </summary>
public sealed class DragWatcher : IDropTarget, IDisposable
{
    private const int None = 0, Copy = 1;
    private const uint Root = 2;

    private readonly HwndSource window;
    private readonly Native.WinEventProc captured;
    private readonly nint hook;
    private readonly DispatcherTimer follow;

    // The part of the folder that it lies on, and the window that it's in.
    private nint covered, folder;
    // This drag is of files, or of nothing that makes one.
    private bool notOurs;

    public DragWatcher()
    {
        Marshal.ThrowExceptionForHR(Math.Min(Native.OleInitialize(0), 0));
        const int Popup = unchecked((int)0x80000000), Layered = 0x80000, ToolWindow = 0x80, NoActivate = 0x08000000;
        window = new HwndSource(new HwndSourceParameters("paste-file drop") { WindowStyle = Popup, ExtendedWindowStyle = Layered | ToolWindow | NoActivate, Width = 1, Height = 1 });
        // As good as clear. Quite clear, it wouldn't be there for the pointer either.
        const uint ByAlpha = 2;
        Native.SetLayeredWindowAttributes(window.Handle, 0, 1, ByAlpha);
        // WPF has made it take drops already, in its own way.
        Native.RevokeDragDrop(window.Handle);
        Marshal.ThrowExceptionForHR(Native.RegisterDragDrop(window.Handle, this));
        follow = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(15) };
        follow.Tick += (_, _) => Follow();
        // Every drag between programs is run by a window of COM's own that takes the mouse.
        captured = (_, _, by, _, _, _, _) =>
        {
            if (!Enabled || Native.ClassOf(by) != "CLIPBRDWNDCLASS" || ExplorerView.IsExplorers(by)) return;
            notOurs = false;
            follow.Start();
        };
        hook = Native.SetWinEventHook(Native.EventCapture, Native.EventCapture, 0, captured, 0, 0, 0);
    }

    /// <summary>A file was made where something was dropped: its full path.</summary>
    public event Action<string>? Dropped;

    public bool Enabled { get; set; } = true;

    private static bool IsDragging()
    {
        const int LeftButton = 1, RightButton = 2;
        return Native.GetAsyncKeyState(LeftButton) < 0 || Native.GetAsyncKeyState(RightButton) < 0;
    }

    private void Follow()
    {
        if (!IsDragging())
        {
            follow.Stop();
            // The drop comes from the program that's dragging, just after the button is let go of.
            window.Dispatcher.BeginInvoke(async () =>
            {
                await Task.Delay(500);
                if (!follow.IsEnabled) Uncover();
            });
            return;
        }
        if (notOurs || !Native.GetCursorPos(out var point)) return;
        var under = Native.WindowFromPoint(point);
        if (under == window.Handle)
        {
            // Still over the same folder, unless the folder has moved or gone from under it.
            if (!Native.GetWindowRect(covered, out var now) || point.X < now.Left || point.X >= now.Right || point.Y < now.Top || point.Y >= now.Bottom) Uncover();
            return;
        }
        if (FilesAt(under) is not { } files) Uncover();
        else Cover(files);
    }

    /// <summary>The part of a folder's window that shows the files, if that's what a window is or is in.</summary>
    private static nint? FilesAt(nint under)
    {
        const uint Parent = 1;
        for (var at = under; at != 0; at = Native.GetAncestor(at, Parent))
            if (Native.ClassOf(at) == "SHELLDLL_DefView") return ExplorerView.IsFolder(Native.GetAncestor(at, Root)) ? at : null;
        return null;
    }

    private void Cover(nint files)
    {
        const uint NoActivate = 0x10, Show = 0x40, Before = 3;
        const int ExtendedStyle = -20, Topmost = 8;
        if (!Native.GetWindowRect(files, out var place)) return;
        (covered, folder) = (files, Native.GetAncestor(files, Root));
        // Just above the folder's window, and so below whatever lies over it.
        var above = Native.GetWindow(folder, Before);
        if (above == window.Handle) above = Native.GetWindow(above, Before);
        if (above != 0 && (Native.GetWindowLongPtr(above, ExtendedStyle) & Topmost) != 0) above = 0;
        Native.SetWindowPos(window.Handle, above, place.Left, place.Top, place.Right - place.Left, place.Bottom - place.Top, NoActivate | Show);
    }

    private void Uncover()
    {
        const int Hide = 0;
        if (covered == 0) return;
        covered = 0;
        Native.ShowWindow(window.Handle, Hide);
    }

    int IDropTarget.DragEnter(IDataObject data, int keys, long point, ref int effect)
    {
        var names = Names(data);
        notOurs = (effect & Copy) == 0 || names.Any(format => ClipFile.IsFiles(format.Id, format.Name)) || !names.Any(format => ClipFile.Makes(format.Id, format.Name));
        effect = notOurs ? None : Copy;
        if (notOurs) window.Dispatcher.BeginInvoke(Uncover);
        return 0;
    }

    // Only ever a copy: told that it was a move, the program would delete what was dragged.
    int IDropTarget.DragOver(int keys, long point, ref int effect)
    {
        effect = notOurs ? None : Copy;
        return 0;
    }

    int IDropTarget.DragLeave() => 0;

    int IDropTarget.Drop(IDataObject data, int keys, long point, ref int effect)
    {
        effect = None;
        var into = folder;
        window.Dispatcher.BeginInvoke(Uncover);
        if (notOurs) return 0;
        // The data is only there until this returns; the rest doesn't keep the other program waiting.
        if (ClipboardReader.ReadAll(Names(data), id => Read(data, id), everything: false) is not { } formats || ClipFile.From(formats) is not { } file) return 0;
        effect = Copy;
        window.Dispatcher.BeginInvoke(() => Deliver(file, into));
        return 0;
    }

    internal static List<(uint Id, string Name)> Names(IDataObject data)
    {
        var names = new List<(uint Id, string Name)>();
        IEnumFORMATETC? formats;
        try
        {
            formats = data.EnumFormatEtc(DATADIR.DATADIR_GET);
        }
        catch (Exception exception) when (exception is COMException or NotImplementedException)
        {
            return names;
        }
        var one = new FORMATETC[1];
        var got = new int[1];
        while (formats?.Next(1, one, got) == 0 && got[0] == 1)
        {
            var id = (uint)(ushort)one[0].cfFormat;
            if (names.All(format => format.Id != id)) names.Add((id, ClipboardReader.NameOf(id)));
        }
        return names;
    }

    internal static byte[]? Read(IDataObject data, uint id)
    {
        var format = new FORMATETC
        {
            cfFormat = unchecked((short)id), dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1,
            tymed = id == ClipFormat.EnhancedMetafile ? TYMED.TYMED_ENHMF : TYMED.TYMED_HGLOBAL | TYMED.TYMED_ISTREAM,
        };
        STGMEDIUM medium;
        try
        {
            data.GetData(ref format, out medium);
        }
        catch (Exception exception) when (exception is COMException or NotImplementedException or ArgumentException or InvalidOperationException or OutOfMemoryException)
        {
            return null;
        }
        try
        {
            switch (medium.tymed)
            {
                case TYMED.TYMED_HGLOBAL: return Native.FromGlobal(medium.unionmember);
                case TYMED.TYMED_ISTREAM: return FromStream((IStream)Marshal.GetObjectForIUnknown(medium.unionmember));
                case TYMED.TYMED_ENHMF:
                    var bytes = new byte[Native.GetEnhMetaFileBits(medium.unionmember, 0, null)];
                    return bytes.Length > 0 && Native.GetEnhMetaFileBits(medium.unionmember, (uint)bytes.Length, bytes) == bytes.Length ? bytes : null;
                default: return null;
            }
        }
        finally
        {
            Native.ReleaseStgMedium(ref medium);
        }
    }

    private static byte[]? FromStream(IStream stream)
    {
        const int FromStart = 0, WithoutName = 1;
        stream.Stat(out var about, WithoutName);
        if (about.cbSize is <= 0 or > 1 << 30) return null;
        stream.Seek(0, FromStart, 0);
        var bytes = new byte[about.cbSize];
        stream.Read(bytes, bytes.Length, 0);
        return bytes;
    }

    /// <summary>Has Explorer's own code put the file in the folder, so that it asks for permission where that's needed.</summary>
    private void Deliver(ClipFile file, nint into)
    {
        if (ExplorerView.In(into) is not { Folder: var place }) return;
        var name = FileNames.Next(file.Extension, place);
        var saved = SavedFile.NeedsPermission(place) ? SavedFile.TryCreate(file, name, [place]) : null;
        var thread = new Thread(() =>
        {
            var path = Path.Combine(place, name);
            var written = false;
            try
            {
                Marshal.ThrowExceptionForHR(Math.Min(Native.OleInitialize(0), 0));
                Give(new ClipData([], file, () => name, saved is null ? null : () => saved.FullPath), place);
                // Explorer's code may write it on another thread, which needs this one to answer.
                for (var until = DateTime.UtcNow.AddSeconds(15); !(written = ClipboardWatcher.IsWritten(path, file.Bytes.Length)) && DateTime.UtcNow < until;)
                {
                    Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                    Thread.Sleep(20);
                }
            }
            catch (COMException)
            {
                // Explorer's code has said what's wrong, or it was cancelled.
            }
            finally
            {
                saved?.Delete();
            }
            if (written) window.Dispatcher.BeginInvoke(() => Dropped?.Invoke(path));
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    /// <summary>Gives it to a folder as a drop. For a file that's copied, this returns once it has been.</summary>
    internal static void Give(IDataObject data, string folder)
    {
        const int LeftButton = 1;
        var itemId = typeof(IShellItem).GUID;
        Marshal.ThrowExceptionForHR(Native.SHCreateItemFromParsingName(folder, 0, ref itemId, out var item));
        var uiObject = new Guid("3981E225-F559-11D3-8E3A-00C04F6837D5");
        var targetId = typeof(IDropTarget).GUID;
        Marshal.ThrowExceptionForHR(item.BindToHandler(0, ref uiObject, ref targetId, out var found));
        var target = (IDropTarget)found;
        var effect = Copy;
        Marshal.ThrowExceptionForHR(target.DragEnter(data, LeftButton, 0, ref effect));
        if (effect == None) target.DragLeave();
        else Marshal.ThrowExceptionForHR(target.Drop(data, 0, 0, ref effect));
    }

    public void Dispose()
    {
        follow.Stop();
        Native.UnhookWinEvent(hook);
        Native.RevokeDragDrop(window.Handle);
        window.Dispose();
    }
}
