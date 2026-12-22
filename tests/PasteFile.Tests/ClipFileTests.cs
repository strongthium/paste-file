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
    [InlineData("ID3.....", ".mp3")]
    [InlineData("\u00FF\u00FB\u0090d.", ".mp3")]
    [InlineData("fLaC....", ".flac")]
    [InlineData("OggS....", ".ogg")]
    [InlineData("....ftypM4A ....", ".m4a")]
    [InlineData("....ftypisom....", ".mp4")]
    [InlineData("\u001A\u0045\u00DF\u00A3....webm", ".webm")]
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
    public void TextIsTextEvenWithAPictureOfIt()
    {
        var file = ClipFile.From([Clips.Text("word é"), Clips.Named("PNG", Clips.Png)])!;
        Assert.Equal((".txt", true), (file.Extension, file.IsText));
        Assert.Equal("word é"u8.ToArray(), file.Bytes);
        Assert.False(ClipFile.From([Clips.Named("PNG", Clips.Png)])!.IsText);
    }

    [Fact]
    public void CellsOfExcelAreAWorkbook()
    {
        byte[] workbook = [(byte)'P', (byte)'K', 3, 4, 5], old = [0xD0, 0xCF, 0x11, 0xE0, 1];
        var text = Clips.Text("a\tb\r\n");
        Assert.Same(workbook, ClipFile.From([Clips.Bitmap(), Clips.Named("Biff12", workbook), Clips.Named("Biff8", old), text])!.Bytes);
        Assert.Equal(".xls", ClipFile.From([Clips.Named("Biff8", old), text])!.Extension);
        Assert.Equal(".csv", ClipFile.From([Clips.Named("Csv", [1]), text])!.Extension);
        Assert.Equal(".csv", ClipFile.From([Clips.Named("HTML Format", "<google-sheets-html-origin>"u8.ToArray()), text])!.Extension);
    }

    [Theory]
    [InlineData("a\tb\r\nc\td\r\n", "a,b\r\nc,d\r\n")]
    [InlineData("1,5\t\"say \"\"hi\"\"\"", "\"1,5\",\"say \"\"hi\"\"\"")]
    [InlineData("\"two\nlines\"\tx", "\"two\nlines\",x")]
    [InlineData("\t\t\n", ",,\r\n")]
    [InlineData("5\" pipe\t\"odd\" one", "\"5\"\" pipe\",\"\"\"odd\"\" one\"")]
    public void CellsAsTextBecomeACsv(string text, string csv) =>
        Assert.Equal("\uFEFF" + csv, Encoding.UTF8.GetString(ClipText.Csv(text, ",")));

    [Fact]
    public void AWordProcessorsTextIsADocumentAndAnEditorsIsText()
    {
        var rich = Clips.Named("Rich Text Format", [.. @"{\rtf1 x}"u8, 0, 7]);
        var document = ClipFile.From([Clips.Text("x"), rich, Clips.Named("Object Descriptor", [1])])!;
        Assert.Equal(".rtf", document.Extension);
        Assert.Equal(@"{\rtf1 x}"u8.ToArray(), document.Bytes);
        Assert.Equal(".txt", ClipFile.From([Clips.Text("x"), rich])!.Extension);
    }

    [Theory]
    [InlineData("https://example.com/a?b=1&c=2", ".html")]
    [InlineData("vscode-file://vscode-app/x.html", ".txt")]
    [InlineData("about:blank", ".txt")]
    public void APartOfAWebPageIsAPage(string source, string extension)
    {
        const string Part = "<b>caf\u00E9</b>";
        var notes = $"Version:0.9\r\nStartHTML:0000000200\r\nStartFragment:AAAAAAAAAA\r\nEndFragment:BBBBBBBBBB\r\nSourceURL:{source}\r\n";
        var start = notes.Length + "<html><body><!--StartFragment-->".Length;
        var all = notes.Replace("AAAAAAAAAA", $"{start:D10}").Replace("BBBBBBBBBB", $"{start + Encoding.UTF8.GetByteCount(Part):D10}")
            + "<html><body><!--StartFragment-->" + Part + "<!--EndFragment--></body></html>";
        var file = ClipFile.From([Clips.Text("caf\u00E9"), Clips.Named("HTML Format", Encoding.UTF8.GetBytes(all))])!;
        Assert.Equal(extension, file.Extension);
        if (extension != ".html") return;
        var page = Encoding.UTF8.GetString(file.Bytes);
        Assert.Contains("<body>\r\n" + Part + "\r\n</body>", page);
        Assert.Contains("href=\"https://example.com/a?b=1&amp;c=2\"", page);
    }

    [Fact]
    public void BlankTextMakesNothing() => Assert.Null(ClipFile.From([Clips.Text(" \r\n")]));

    [Fact]
    public void AnAddressAloneIsText() => Assert.Equal(".txt", ClipFile.From([Clips.Text("https://example.com/")])!.Extension);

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
