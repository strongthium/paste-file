using System.Text;

namespace Strongthium.PasteFile.Tests;

/// <summary>Reading what a program drags. The dragging itself needs a pointer, so it isn't tested here.</summary>
public sealed class DragTests
{
    private static readonly uint Html = Native.RegisterClipboardFormat("HTML Format"), Rich = Native.RegisterClipboardFormat("Rich Text Format"),
        Csv = Native.RegisterClipboardFormat("Csv"), Png = Native.RegisterClipboardFormat("PNG");

    [Fact]
    public void ReadsTheFormatsByNameAndContent()
    {
        var data = new ClipData([new ClipFormat(Png, "PNG", Clips.Png)], null, () => "");
        Assert.Contains((Png, "PNG"), DragWatcher.Names(data));
        Assert.Equal(Clips.Png, DragWatcher.Read(data, Png)![..Clips.Png.Length]);
        Assert.Null(DragWatcher.Read(data, Html));
    }

    [Fact]
    public void AsksOnlyForWhatTheFileNeeds()
    {
        List<(uint, string)> names = [(Csv, "Csv"), (Rich, "Rich Text Format"), (ClipFormat.EnhancedMetafile, ""), (ClipFormat.UnicodeText, ""), (0xC999, "Something Else")];
        var asked = new List<uint>();
        var formats = ClipboardReader.ReadAll(names, id =>
        {
            asked.Add(id);
            return Encoding.Unicode.GetBytes("a\tb");
        }, everything: false)!;
        Assert.Equal(".csv", ClipFile.From(formats)!.Extension);
        // Excel takes seconds to make this one.
        Assert.DoesNotContain(Rich, asked);
        Assert.DoesNotContain(0xC999u, asked);
    }

    [Fact]
    public void APictureDraggedWithItsAddressIsAPicture()
    {
        List<(uint, string)> names = [(ClipFormat.UnicodeText, ""), (Png, "PNG")];
        var formats = ClipboardReader.ReadAll(names, id => id == Png ? Clips.Png : Encoding.Unicode.GetBytes("https://example.com/cat.png"), everything: false)!;
        Assert.Equal(".png", ClipFile.From(formats)!.Extension);
    }
}
