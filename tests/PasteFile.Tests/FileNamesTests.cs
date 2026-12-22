namespace Strongthium.PasteFile.Tests;

public sealed class FileNamesTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("paste-file-names-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private void Make(params string[] names)
    {
        foreach (var name in names) File.WriteAllText(Path.Combine(folder, name), "");
    }

    [Fact]
    public void TheFirstIsClip() => Assert.Equal("clip.png", FileNames.Next(".png", folder));

    [Fact]
    public void ThenTheyAreNumbered()
    {
        Make("clip.png");
        Assert.Equal("clip1.png", FileNames.Next(".png", folder));
        Make("clip1.png", "clip2.png");
        Assert.Equal("clip3.png", FileNames.Next(".png", folder));
    }

    [Fact]
    public void AnyExtensionTakesTheName()
    {
        Make("CLIP.jpg");
        Assert.Equal("clip1.png", FileNames.Next(".png", folder));
    }

    [Fact]
    public void AGapIsFilledAndLongerNamesDoNotCount()
    {
        Make("clip.png", "clip2.png", "clipboard.txt", "clip 1.png");
        Assert.Equal("clip1.png", FileNames.Next(".png", folder));
    }

    [Fact]
    public void ItIsFreeInEveryFolder()
    {
        var inside = Directory.CreateDirectory(Path.Combine(folder, "inside")).FullName;
        Make("clip.png");
        File.WriteAllText(Path.Combine(inside, "clip1.png"), "");
        Assert.Equal("clip2.png", FileNames.Next(".png", folder, inside));
    }

    [Fact]
    public void AFolderThatIsNotThereTakesNothing() => Assert.Equal("clip.png", FileNames.Next(".png", Path.Combine(folder, "gone")));
}
