using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace Strongthium.PasteFile;

/// <summary>The parts of Windows this program calls.</summary>
internal static class Native
{
    public const int WmClipboardUpdate = 0x031D;
    public const uint EventForeground = 3, EventNameChange = 0x800C;
    public const int GmemMoveable = 2;

    public delegate void WinEventProc(nint hook, uint @event, nint window, int objectId, int childId, uint thread, uint time);

    [DllImport("user32.dll", SetLastError = true)] public static extern bool OpenClipboard(nint window);
    [DllImport("user32.dll")] public static extern bool CloseClipboard();
    [DllImport("user32.dll", SetLastError = true)] public static extern uint EnumClipboardFormats(uint format);
    [DllImport("user32.dll", SetLastError = true)] public static extern nint GetClipboardData(uint format);
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClipboardFormatName(uint format, StringBuilder name, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool AddClipboardFormatListener(nint window);
    [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(nint window);
    [DllImport("user32.dll")] public static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventProc proc, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(nint window, StringBuilder name, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern nint FindWindowEx(nint parent, nint after, string? className, string? title);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")] public static extern nint GetShellWindow();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);

    [DllImport("kernel32.dll", SetLastError = true)] public static extern nint GlobalAlloc(int flags, nuint size);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern nint GlobalLock(nint memory);
    [DllImport("kernel32.dll")] public static extern bool GlobalUnlock(nint memory);
    [DllImport("kernel32.dll")] public static extern nuint GlobalSize(nint memory);
    [DllImport("kernel32.dll")] public static extern nint GlobalFree(nint memory);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("gdi32.dll")] public static extern uint GetEnhMetaFileBits(nint metafile, uint size, byte[]? bytes);
    [DllImport("gdi32.dll")] public static extern nint SetEnhMetaFileBits(uint size, byte[] bytes);

    [DllImport("ole32.dll")] public static extern int OleInitialize(nint reserved);
    [DllImport("ole32.dll")] public static extern int OleSetClipboard(IDataObject? data);
    [DllImport("ole32.dll")] public static extern int OleIsCurrentClipboard(IDataObject data);
    [DllImport("ole32.dll")] public static extern int OleFlushClipboard();
    [DllImport("ole32.dll")] public static extern void ReleaseStgMedium(ref STGMEDIUM medium);
    [DllImport("shell32.dll")] public static extern int SHCreateStdEnumFmtEtc(uint count, [MarshalAs(UnmanagedType.LPArray)] FORMATETC[] formats, out IEnumFORMATETC enumerator);
    [DllImport("shlwapi.dll")] public static extern nint SHCreateMemStream(byte[] bytes, uint size);

    public static string ClassOf(nint window)
    {
        var name = new StringBuilder(256);
        return GetClassName(window, name, name.Capacity) > 0 ? name.ToString() : "";
    }

    /// <summary>Bytes as movable global memory, as the clipboard takes them. The caller, or whoever it hands it to, frees it.</summary>
    public static nint ToGlobal(byte[] bytes)
    {
        var memory = GlobalAlloc(GmemMoveable, (nuint)Math.Max(bytes.Length, 1));
        if (memory == 0) throw new OutOfMemoryException();
        Marshal.Copy(bytes, 0, GlobalLock(memory), bytes.Length);
        GlobalUnlock(memory);
        return memory;
    }
}
