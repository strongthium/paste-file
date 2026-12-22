using System.Buffers.Binary;
using System.Text;

namespace Strongthium.PasteFile.Tests;

/// <summary>What programs put on the clipboard, made up here.</summary>
internal static class Clips
{
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0];

    public static ClipFormat Named(string name, byte[] bytes) => new(0xC123, name, bytes);

    public static ClipFormat Text(string text) => new(ClipFormat.UnicodeText, "", Encoding.Unicode.GetBytes(text + "\0"));

    /// <summary>A bitmap of 2 x 2: red and green over blue and white, stored from the bottom up.</summary>
    public static ClipFormat Bitmap(int bits = 32, int compression = 0)
    {
        var masks = compression == 3 ? 12 : 0;
        var row = (2 * bits + 31) / 32 * 4;
        var dib = new byte[40 + masks + 2 * row];
        BinaryPrimitives.WriteInt32LittleEndian(dib, 40);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(4), 2);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(8), 2);
        BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(12), 1);
        BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(14), (short)bits);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(16), compression);
        if (masks > 0)
        {
            BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(40), 0xFF0000);
            BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(44), 0x00FF00);
            BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(48), 0x0000FF);
        }
        byte[][] pixels = [[255, 0, 0], [255, 255, 255], [0, 0, 255], [0, 255, 0]]; // blue, white; red, green
        for (var i = 0; i < 4; i++) pixels[i].CopyTo(dib, 40 + masks + i / 2 * row + i % 2 * (bits / 8));
        return new ClipFormat(ClipFormat.Dib, "", dib);
    }
}
