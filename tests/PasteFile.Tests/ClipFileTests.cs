using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Strongthium.PasteFile.Tests;

/// <summary>Which file the clipboard's content makes.</summary>
public sealed class ClipFileTests
{
    [Fact]
    public void AJpegIsWrittenByteForByte()
    {
        var file = ClipFile.From([Clips.Named("JFIF", Clips.Jpeg), Clips.Bitmap()])!;
        Assert.Equal(".jpg", file.Extension);
        Assert.Same(Clips.Jpeg, file.Bytes);
    }

    [Fact]
    public void AFileComesBeforeABitmapWhateverTheOrder() =>
        Assert.Same(Clips.Png, ClipFile.From([Clips.Bitmap(), Clips.Named("PNG", Clips.Png)])!.Bytes);

    [Fact]
    public void TheContentDecidesTheExtensionNotTheName() =>
        Assert.Equal(".jpg", ClipFile.From([Clips.Named("PNG", Clips.Jpeg)])!.Extension);

    [Theory]
    [InlineData("GIF89a......", ".gif")]
    [InlineData("%PDF-1.7", ".pdf")]
    [InlineData("RIFF....WEBPVP8 ", ".webp")]
    [InlineData("RIFF....WAVEfmt ", ".wav")]
    [InlineData("....ftypavif....", ".avif")]
    [InlineData("<?xml version=\"1.0\"?><svg xmlns=\"\"/>", ".svg")]
    [InlineData("II*\0....", ".tif")]
    public void KnowsAFileByHowItBegins(string content, string extension) =>
        Assert.Equal(extension, ClipFile.Recognize(Encoding.Latin1.GetBytes(content))?.Extension);

    [Theory]
    [InlineData(32, 0)]
    [InlineData(32, 3)]
    [InlineData(24, 0)]
    public void APlainBitmapBecomesAPngOfTheSamePixels(int bits, int compression)
    {
        var file = ClipFile.From([Clips.Bitmap(bits, compression)])!;
        Assert.Equal(".png", file.Extension);
        var picture = new FormatConvertedBitmap(BitmapFrame.Create(new MemoryStream(file.Bytes)), PixelFormats.Bgr24, null, 0);
        Assert.Equal((2, 2), (picture.PixelWidth, picture.PixelHeight));
        var pixels = new byte[12];
        picture.CopyPixels(pixels, 6, 0);
        Assert.Equal([0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255], pixels); // red, green; blue, white
    }

    [Fact]
    public void ABitmapCutShortMakesNothing()
    {
        var bitmap = Clips.Bitmap();
        Assert.Null(ClipFile.From([bitmap with { Bytes = bitmap.Bytes[..^4] }]));
    }

    [Fact]
    public void TextIsLeftAloneEvenWithAPictureOfIt()
    {
        Assert.Null(ClipFile.From([Clips.Text("Some cells\tof a sheet"), Clips.Bitmap()]));
        Assert.Null(ClipFile.From([Clips.Text("word"), Clips.Named("PNG", Clips.Png)]));
    }

    [Fact]
    public void APictureWithItsAddressAsTextIsAPicture() =>
        Assert.Equal(".png", ClipFile.From([Clips.Text("https://example.com/cat.png"), Clips.Bitmap()])!.Extension);

    [Fact]
    public void FilesAreLeftToExplorer()
    {
        Assert.Null(ClipFile.From([new ClipFormat(ClipFormat.Files, "", [0]), Clips.Bitmap()]));
        Assert.Null(ClipFile.From([Clips.Named("FileGroupDescriptorW", [0]), Clips.Named("PNG", Clips.Png)]));
    }

    [Fact]
    public void NothingKnownMakesNothing() => Assert.Null(ClipFile.From([Clips.Named("Something Else", Clips.Png)]));
}
