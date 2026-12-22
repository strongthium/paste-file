namespace Strongthium.PasteFile;

/// <summary>One format on the clipboard: its number, its name, and its bytes (an enhanced metafile's are the file's).</summary>
public sealed record ClipFormat(uint Id, string Name, byte[] Bytes)
{
    public const uint Text = 1, Sylk = 4, Dif = 5, Tiff = 6, Dib = 8, Riff = 11, Wave = 12, UnicodeText = 13, EnhancedMetafile = 14, Files = 15, DibV5 = 17;
}
