using System.Runtime.InteropServices;
using System.Text;

namespace Strongthium.PasteFile;

/// <summary>Reads what's on the clipboard, when it makes a file.</summary>
internal static class ClipboardReader
{
    private const long Most = 1L << 30;

    /// <summary>
    /// Every format on the clipboard, copied, if it makes a file; null if it makes none. Names are looked at first, so
    /// that text, files and everything else this program has nothing to do with is never read. Returns false if another
    /// program has the clipboard open: it's worth another try in a moment.
    /// </summary>
    public static bool TryRead(nint window, out List<ClipFormat>? formats)
    {
        formats = null;
        if (!Native.OpenClipboard(window)) return false;
        try
        {
            var names = new List<(uint Id, string Name)>();
            for (var id = Native.EnumClipboardFormats(0); id != 0; id = Native.EnumClipboardFormats(id)) names.Add((id, NameOf(id)));
            if (names.Any(format => ClipFile.IsFiles(format.Id, format.Name)) || !names.Any(format => ClipFile.Makes(format.Id, format.Name))) return true;

            var read = new List<ClipFormat>();
            // Text decides whether it's a picture at all, so it's read before anything big.
            if (names.Any(format => format.Id == ClipFormat.UnicodeText) && Read(ClipFormat.UnicodeText) is { } text)
            {
                var onlyText = new ClipFormat(ClipFormat.UnicodeText, "", text);
                if (!ClipFile.IsOnlyAnAddress(text)) return true;
                read.Add(onlyText);
            }
            var bitmap = false;
            long total = 0;
            foreach (var (id, name) in names)
            {
                if (!Copies(id, name)) continue;
                // Windows makes each kind of bitmap from the other: the first is the one that was copied.
                if (id is ClipFormat.Dib or ClipFormat.DibV5)
                {
                    if (bitmap) continue;
                    bitmap = true;
                }
                if (Read(id) is not { } bytes) continue;
                if ((total += bytes.Length) > Most) return true;
                read.Add(new ClipFormat(id, name, bytes));
            }
            formats = read;
            return true;
        }
        finally
        {
            Native.CloseClipboard();
        }
    }

    /// <summary>The formats worth keeping: those held in memory, and not the ones Windows makes from another, nor OLE's
    /// notes to itself about the program that copied.</summary>
    private static bool Copies(uint id, string name) => id switch
    {
        ClipFormat.Dib or ClipFormat.DibV5 or ClipFormat.Tiff or ClipFormat.Riff or ClipFormat.Wave or ClipFormat.EnhancedMetafile => true,
        < 0xC000 => false,
        _ => name is not ("DataObject" or "Ole Private Data" or "OlePrivateData" or "Embed Source" or "Object Descriptor" or "Link Source" or "Link Source Descriptor" or "ObjectLink" or "OwnerLink" or "Native"),
    };

    private static string NameOf(uint id)
    {
        if (id < 0xC000) return "";
        var name = new StringBuilder(256);
        return Native.GetClipboardFormatName(id, name, name.Capacity) > 0 ? name.ToString() : "";
    }

    private static byte[]? Read(uint id)
    {
        var data = Native.GetClipboardData(id);
        if (data == 0) return null;
        if (id == ClipFormat.EnhancedMetafile)
        {
            var size = Native.GetEnhMetaFileBits(data, 0, null);
            var file = new byte[size];
            return size > 0 && Native.GetEnhMetaFileBits(data, size, file) == size ? file : null;
        }
        var length = Native.GlobalSize(data);
        if (length == 0 || length > (nuint)Most) return null;
        var start = Native.GlobalLock(data);
        if (start == 0) return null;
        try
        {
            var bytes = new byte[(int)length];
            Marshal.Copy(start, bytes, 0, bytes.Length);
            return bytes;
        }
        finally
        {
            Native.GlobalUnlock(data);
        }
    }
}
