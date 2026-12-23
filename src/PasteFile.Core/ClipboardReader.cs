using System.Runtime.InteropServices;
using System.Text;

namespace Strongthium.PasteFile;

/// <summary>Reads what's on the clipboard, when it makes a file.</summary>
internal static class ClipboardReader
{
    private const long Most = 1L << 30;
    // A program makes most formats only when they're asked for. These come first; the rest only while it's quick.
    private const int EnoughMilliseconds = 700;

    /// <summary>
    /// Every format on the clipboard, copied, if it makes a file; null if it makes none. Names are looked at first, so
    /// that files, text marked as private and everything else this program has nothing to do with is never read. Returns
    /// false if another program has the clipboard open: it's worth another try in a moment.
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

            var hasText = names.Any(format => format.Id == ClipFormat.UnicodeText);
            if (hasText && !names.Any(format => format.Name == ClipFile.OursMark) && names.Any(format => ClipFile.IsPrivate(format.Name) || format.Name == "CanIncludeInClipboardHistory" && IsZero(format.Id))) return true;

            formats = ReadAll(names, Read, everything: true);
            return true;
        }
        finally
        {
            Native.CloseClipboard();
        }
    }

    /// <summary>The formats' content, in the order they were in; null if it's too much. What a file may be made from is
    /// read first and then, for <paramref name="everything"/>, what is only there for other programs.</summary>
    public static List<ClipFormat>? ReadAll(List<(uint Id, string Name)> names, Func<uint, byte[]?> content, bool everything)
    {
        var hasText = names.Any(format => format.Id == ClipFormat.UnicodeText);
        // Excel takes seconds to make RTF of its cells, and has better.
        var cells = names.Any(format => ClipFile.IsCells(format.Id, format.Name));
        var bitmap = false;
        var wanted = names.Where(format => Copies(format.Id, format.Name) && !(cells && format.Name == "Rich Text Format")).Where(format =>
        {
            // Windows makes each kind of bitmap from the other: the first is the one that was copied.
            if (format.Id is not (ClipFormat.Dib or ClipFormat.DibV5)) return true;
            var first = !bitmap;
            bitmap = true;
            return first;
        }).ToList();

        var read = new Dictionary<uint, ClipFormat>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        long total = 0;
        foreach (var (id, name) in wanted.OrderBy(format => IsNeeded(format.Id, format.Name, hasText) ? 0 : 1))
        {
            // Without a workbook among the cells, which ones there were still says that they are cells.
            if (hasText && !IsNeeded(id, name, hasText) && (!everything && !ClipFile.IsCells(id, name) && !ClipFile.Makes(id, name) || clock.ElapsedMilliseconds > EnoughMilliseconds)) continue;
            if (content(id) is not { } bytes) continue;
            if ((total += bytes.Length) > Most) return null;
            read[id] = new ClipFormat(id, name, bytes);
        }
        return [.. wanted.Where(format => read.ContainsKey(format.Id)).Select(format => read[format.Id])];
    }

    /// <summary>The formats worth keeping: those held in memory, and not the ones Windows makes from another, nor OLE's
    /// notes to itself about the program that copied.</summary>
    private static bool Copies(uint id, string name) => id switch
    {
        ClipFormat.UnicodeText or ClipFormat.Sylk or ClipFormat.Dif or ClipFormat.Dib or ClipFormat.DibV5 or ClipFormat.Tiff or ClipFormat.Riff
            or ClipFormat.Wave or ClipFormat.EnhancedMetafile => true,
        < 0xC000 => false,
        _ => name is not ("DataObject" or "Ole Private Data" or "OlePrivateData" or "Embed Source" or "Link Source" or "Link Source Descriptor" or "ObjectLink" or "OwnerLink" or "Native"),
    };

    private static bool IsNeeded(uint id, string name, bool hasText) =>
        !hasText || id == ClipFormat.UnicodeText || name is "Biff12" or "Biff8" or "Rich Text Format" or "HTML Format" || ClipFile.IsDescription(name);

    private static bool IsZero(uint id) => Read(id) is { } value && value.All(part => part == 0);

    public static string NameOf(uint id)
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
        return Native.FromGlobal(data);
    }
}
