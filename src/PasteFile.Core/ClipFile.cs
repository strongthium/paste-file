using System.Buffers.Binary;
using System.Text;
using System.Windows.Media.Imaging;

namespace Strongthium.PasteFile;

/// <summary>
/// The file that the clipboard's content makes: its extension and its bytes. Content that is already a file's (a PNG, a
/// JPEG, a GIF, an SVG, a WAV...) is written as it is, byte for byte. A plain bitmap, which has no file format of its
/// own on the clipboard, becomes a PNG, which loses nothing.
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
        "application/pdf",
    };

    /// <summary>The names that say the clipboard already holds files, which Explorer pastes without help.</summary>
    private static readonly HashSet<string> AlreadyFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "FileGroupDescriptorW", "FileGroupDescriptor", "Shell IDList Array",
    };

    /// <summary>Whether a format could make a file, before any content is read.</summary>
    public static bool Makes(uint id, string name) =>
        id is ClipFormat.Dib or ClipFormat.DibV5 or ClipFormat.Tiff or ClipFormat.Riff or ClipFormat.Wave or ClipFormat.EnhancedMetafile
        || FileFormats.Contains(name);

    /// <summary>Whether a format says that the clipboard holds files already.</summary>
    public static bool IsFiles(uint id, string name) => id == ClipFormat.Files || AlreadyFiles.Contains(name);

    /// <summary>
    /// The file the clipboard's formats make, or null if they make none. A copy with text in it (a paragraph, cells of
    /// a spreadsheet) is text, whatever pictures of itself come with it, and is left alone; a picture copied in a
    /// browser with only its address as text is still a picture.
    /// </summary>
    public static ClipFile? From(IReadOnlyList<ClipFormat> formats)
    {
        if (formats.Any(format => IsFiles(format.Id, format.Name))) return null;
        if (formats.FirstOrDefault(format => format.Id == ClipFormat.UnicodeText) is { } text && !IsOnlyAnAddress(text.Bytes)) return null;

        // The first file, in the order the program that copied it put them: its best one comes first.
        foreach (var format in formats)
        {
            if (!FileFormats.Contains(format.Name) && format.Id is not (ClipFormat.Tiff or ClipFormat.Riff or ClipFormat.Wave)) continue;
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
        var start = bytes[..Math.Min(bytes.Length, 4096)];
        if (start.IndexOf("<svg"u8) >= 0 || start.IndexOf(Encoding.Unicode.GetBytes("<svg")) >= 0) return (".svg", "SVG drawing");
        return null;
    }

    internal static bool IsOnlyAnAddress(byte[] utf16)
    {
        var text = Encoding.Unicode.GetString(utf16);
        var end = text.IndexOf('\0');
        if (end >= 0) text = text[..end];
        text = text.Trim();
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
