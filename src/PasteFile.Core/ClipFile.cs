using System.Buffers.Binary;
using System.Text;
using System.Windows.Media.Imaging;

namespace Strongthium.PasteFile;

/// <summary>
/// The file that the clipboard's content makes: its extension and its bytes. Content that is already a file's (a PNG, a
/// JPEG, a GIF, an SVG, a WAV, a workbook...) is written as it is, byte for byte. A plain bitmap, which has no file format
/// of its own on the clipboard, becomes a PNG, which loses nothing. Text becomes the file that keeps most of it.
/// </summary>
public sealed class ClipFile
{
    private readonly Lazy<byte[]> bytes;

    private ClipFile(string extension, string kind, Func<byte[]> make)
    {
        Extension = extension;
        Kind = kind;
        bytes = new Lazy<byte[]>(make);
    }

    /// <summary>With its dot: <c>.png</c>.</summary>
    public string Extension { get; }

    /// <summary>What it is, for people: "PNG image".</summary>
    public string Kind { get; }

    /// <summary>The file's content. A bitmap is made a PNG the first time it's asked for.</summary>
    public byte[] Bytes => bytes.Value;

    /// <summary>Formats that hold a file as it is, by the names programs give them on the clipboard. What the bytes
    /// themselves say decides the extension.</summary>
    private static readonly HashSet<string> FileFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "PNG", "image/png", "JFIF", "JPG", "JPEG", "image/jpeg", "image/jpg", "GIF", "image/gif", "image/webp", "WebP",
        "image/avif", "image/heic", "image/bmp", "image/tiff", "TIFF", "image/svg+xml", "Portable Document Format",
        "application/pdf", "MP3", "MP4", "FLAC", "OGG", "WebM",
    };

    private static bool HoldsAFile(string name) => FileFormats.Contains(name)
        || name.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("video/", StringComparison.OrdinalIgnoreCase);

    private const string Workbook = "Biff12", OldWorkbook = "Biff8", RichText = "Rich Text Format", Html = "HTML Format";

    /// <summary>Whether a format is one that spreadsheets put beside their cells.</summary>
    public static bool IsCells(uint id, string name) =>
        id is ClipFormat.Sylk or ClipFormat.Dif || name is Workbook or OldWorkbook or "Biff5" or "XML Spreadsheet" or "Csv";

    /// <summary>Whether a format describes a copied part of a document: "Object Descriptor", or LibreOffice's own of it.</summary>
    public static bool IsDescription(string name) => name.Contains("Object Descriptor", StringComparison.Ordinal);

    /// <summary>The format that marks a copy as put back by this program, which may have been restarted since.</summary>
    public const string OursMark = "paste-file";

    /// <summary>Whether a program asks others to leave its copy alone, as password managers do.</summary>
    public static bool IsPrivate(string name) => name is "ExcludeClipboardContentFromMonitorProcessing" or "Clipboard Viewer Ignore";

    /// <summary>The names that say the clipboard already holds files, which Explorer pastes without help.</summary>
    private static readonly HashSet<string> AlreadyFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "FileGroupDescriptorW", "FileGroupDescriptor", "Shell IDList Array",
    };

    /// <summary>Whether a format could make a file, before any content is read.</summary>
    public static bool Makes(uint id, string name) =>
        id is ClipFormat.Dib or ClipFormat.DibV5 or ClipFormat.Tiff or ClipFormat.Riff or ClipFormat.Wave or ClipFormat.EnhancedMetafile
        || id == ClipFormat.UnicodeText || HoldsAFile(name);

    /// <summary>Whether a format says that the clipboard holds files already.</summary>
    public static bool IsFiles(uint id, string name) => id == ClipFormat.Files || AlreadyFiles.Contains(name);

    /// <summary>
    /// Whether the program that copied this may still have a use for its own copy: Excel's cells go back into Excel with
    /// their formulas only while they're its own. Such a copy is replaced only when it's about to be pasted as a file.
    /// </summary>
    public bool IsText { get; private init; }

    /// <summary>
    /// The file the clipboard's formats make, or null if they make none. A copy with text in it (a paragraph, cells of
    /// a spreadsheet) is text, whatever pictures of itself come with it; a picture copied in a browser with only its
    /// address as text is still a picture.
    /// </summary>
    public static ClipFile? From(IReadOnlyList<ClipFormat> formats)
    {
        if (formats.Any(format => IsFiles(format.Id, format.Name))) return null;
        var text = formats.FirstOrDefault(format => format.Id == ClipFormat.UnicodeText);
        if (text is null || IsOnlyAnAddress(text.Bytes)) return FromPicture(formats) ?? (text is null ? null : FromText(formats, ClipText.Of(text.Bytes)));
        return FromText(formats, ClipText.Of(text.Bytes));
    }

    private static ClipFile? FromText(IReadOnlyList<ClipFormat> formats, string text)
    {
        byte[]? Named(string name) => formats.FirstOrDefault(format => format.Name == name)?.Bytes;
        ClipFile Text(string extension, string kind, Func<byte[]> make) => new(extension, kind, make) { IsText = true };

        if (Named(Workbook) is { } workbook && workbook.AsSpan().StartsWith("PK\x3\x4"u8)) return Text(".xlsb", "Excel workbook", () => workbook);
        if (Named(OldWorkbook) is { } old && old.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xD0, 0xCF, 0x11, 0xE0])) return Text(".xls", "Excel workbook", () => old);
        if (string.IsNullOrWhiteSpace(text)) return null;
        var html = Named(Html);
        if (formats.Any(format => IsCells(format.Id, format.Name)) || html is not null && ClipText.IsSheet(html)) return Text(".csv", "CSV table", () => ClipText.Csv(text));
        // Word processors describe what they copied as a document. Code editors copy coloured text as RTF without that.
        if (formats.Any(format => IsDescription(format.Name))
            && Named(RichText) is { } rich && rich.AsSpan().StartsWith(@"{\rtf"u8)) return Text(".rtf", "RTF document", () => ClipText.UntilZero(rich));
        if (html is not null && ClipText.Page(html) is { } page) return Text(".html", "web page", () => page);
        var trimmed = text.AsSpan().Trim();
        if (trimmed.StartsWith("<svg", StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith("</svg>", StringComparison.OrdinalIgnoreCase))
            return Text(".svg", "SVG drawing", () => ClipText.Plain(text));
        return Text(".txt", "text", () => ClipText.Plain(text));
    }

    private static ClipFile? FromPicture(IReadOnlyList<ClipFormat> formats)
    {
        // The first file, in the order the program that copied it put them: its best one comes first.
        foreach (var format in formats)
        {
            if (!HoldsAFile(format.Name) && format.Id is not (ClipFormat.Tiff or ClipFormat.Riff or ClipFormat.Wave)) continue;
            if (Recognize(format.Bytes) is { } known) return new ClipFile(known.Extension, known.Kind, () => format.Bytes);
        }
        foreach (var format in formats)
            if (format.Id is ClipFormat.Dib or ClipFormat.DibV5 && BitmapFile(format.Bytes) is { } bitmap)
                return new ClipFile(".png", "PNG image", () => ToPng(bitmap));
        foreach (var format in formats)
            if (format.Id == ClipFormat.EnhancedMetafile && format.Bytes.Length > 0) return new ClipFile(".emf", "EMF drawing", () => format.Bytes);
        return null;
    }

    /// <summary>What kind of file some bytes are, from how they begin.</summary>
    internal static (string Extension, string Kind)? Recognize(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return (".png", "PNG image");
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return (".jpg", "JPEG image");
        if (bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8)) return (".gif", "GIF image");
        if (bytes.StartsWith("II*\0"u8) || bytes.StartsWith("MM\0*"u8)) return (".tif", "TIFF image");
        if (bytes.StartsWith("%PDF-"u8)) return (".pdf", "PDF document");
        if (bytes.StartsWith("BM"u8) && bytes.Length > 54) return (".bmp", "BMP image");
        if (bytes.Length >= 12 && bytes.StartsWith("RIFF"u8))
        {
            if (bytes[8..].StartsWith("WEBP"u8)) return (".webp", "WebP image");
            if (bytes[8..].StartsWith("WAVE"u8)) return (".wav", "WAV sound");
            if (bytes[8..].StartsWith("AVI "u8)) return (".avi", "AVI video");
        }
        if (bytes.Length >= 12 && bytes[4..].StartsWith("ftyp"u8))
        {
            if (bytes[8..].StartsWith("avif"u8)) return (".avif", "AVIF image");
            if (bytes[8..].StartsWith("heic"u8) || bytes[8..].StartsWith("mif1"u8)) return (".heic", "HEIC image");
        }
        if (bytes.Length >= 12 && bytes[4..].StartsWith("ftyp"u8))
        {
            if (bytes[8..].StartsWith("M4A"u8)) return (".m4a", "M4A sound");
            if (bytes[8..].StartsWith("qt  "u8)) return (".mov", "QuickTime video");
            return (".mp4", "MP4 video");
        }
        if (bytes.StartsWith("fLaC"u8)) return (".flac", "FLAC sound");
        if (bytes.StartsWith("OggS"u8)) return (".ogg", "Ogg sound");
        if (bytes.StartsWith("MThd"u8)) return (".mid", "MIDI music");
        if (bytes.StartsWith("ID3"u8) || bytes.Length > 4 && bytes[0] == 0xFF && (bytes[1] & 0xE6) == 0xE2) return (".mp3", "MP3 sound");
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x1A, 0x45, 0xDF, 0xA3]))
            return bytes[..Math.Min(bytes.Length, 64)].IndexOf("webm"u8) >= 0 ? (".webm", "WebM video") : (".mkv", "Matroska video");
        var start = bytes[..Math.Min(bytes.Length, 4096)];
        if (start.IndexOf("<svg"u8) >= 0 || start.IndexOf(Encoding.Unicode.GetBytes("<svg")) >= 0) return (".svg", "SVG drawing");
        return null;
    }

    internal static bool IsOnlyAnAddress(byte[] utf16)
    {
        var text = ClipText.Of(utf16).Trim();
        return text.Length == 0 || (!text.Any(char.IsWhiteSpace) && Uri.TryCreate(text, UriKind.Absolute, out var address)
            && (address.Scheme is "http" or "https" or "data" or "blob"));
    }

    /// <summary>A bitmap from the clipboard (a header, colours and pixels) as a .bmp file, which has another header
    /// before those that says where the pixels are. Null if it isn't one.</summary>
    internal static byte[]? BitmapFile(byte[] dib)
    {
        const int FileHeader = 14, Rgb = 0, Bitfields = 3, AlphaBitfields = 6;
        if (dib.Length < 40) return null;
        var header = BinaryPrimitives.ReadInt32LittleEndian(dib);
        if (header < 40 || header > dib.Length) return null;
        var width = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(4));
        var height = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(8));
        var bits = BinaryPrimitives.ReadUInt16LittleEndian(dib.AsSpan(14));
        var compression = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(16));
        var used = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(32));
        if (width <= 0 || height is 0 or int.MinValue || bits is not (1 or 4 or 8 or 16 or 24 or 32) || used is < 0 or > 1 << 20) return null;

        long pixels = header + 4L * (used > 0 ? used : bits <= 8 ? 1 << bits : 0);
        // The colours' masks come after the oldest header; the later ones have them inside.
        if (header == 40) pixels += compression switch { Bitfields => 12, AlphaBitfields => 16, _ => 0 };
        if (pixels >= dib.Length) return null;
        if (compression is Rgb or Bitfields or AlphaBitfields
            && pixels + (((long)width * bits + 31) / 32 * 4 * Math.Abs((long)height)) > dib.Length) return null;

        var file = new byte[FileHeader + dib.Length];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(2), file.Length);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(10), (int)(FileHeader + pixels));
        dib.CopyTo(file, FileHeader);
        return file;
    }

    internal static byte[] ToPng(byte[] bitmapFile)
    {
        using var source = new MemoryStream(bitmapFile);
        var frame = BitmapFrame.Create(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        using var png = new MemoryStream();
        encoder.Save(png);
        return png.ToArray();
    }
}
