using System.Globalization;
using System.Text;

namespace Strongthium.PasteFile;

/// <summary>The files that copied text makes: a web page's part as a page, cells as a table, and anything else as it reads.</summary>
internal static class ClipText
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false), Utf8Marked = new(encoderShouldEmitUTF8Identifier: true);

    /// <summary>Text from the clipboard, up to the zero that ends it.</summary>
    public static string Of(byte[] utf16)
    {
        var text = Encoding.Unicode.GetString(utf16);
        var end = text.IndexOf('\0');
        return end >= 0 ? text[..end] : text;
    }

    public static byte[] Plain(string text) => Utf8.GetBytes(text);

    /// <summary>An RTF document, which ends at the first zero: the clipboard's memory can be longer.</summary>
    public static byte[] UntilZero(byte[] bytes)
    {
        var end = Array.IndexOf(bytes, (byte)0);
        return end >= 0 ? bytes[..end] : bytes;
    }

    /// <summary>
    /// Cells copied as text (a tab between cells, a line for each row, and quotes round a cell that has either in it) as
    /// a CSV, with the separator that spreadsheets here expect. It's marked as UTF-8, or Excel misreads its accents.
    /// </summary>
    public static byte[] Csv(string text, string? separator = null)
    {
        separator ??= CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        var csv = new StringBuilder(text.Length + 16);
        for (var at = 0; at < text.Length;)
        {
            var cell = Cell(text, ref at);
            csv.Append(cell.Contains('"') || cell.Contains(separator, StringComparison.Ordinal) || cell.AsSpan().IndexOfAny('\r', '\n') >= 0
                ? $"\"{cell.Replace("\"", "\"\"")}\"" : cell);
            if (at >= text.Length) break;
            if (text[at] == '\t')
            {
                csv.Append(separator);
                at++;
                continue;
            }
            if (text[at] == '\r' && at + 1 < text.Length && text[at + 1] == '\n') at++;
            at++;
            csv.Append("\r\n");
        }
        return [.. Utf8Marked.GetPreamble(), .. Utf8.GetBytes(csv.ToString())];
    }

    private static string Cell(string text, ref int at)
    {
        if (text[at] == '"')
        {
            var cell = new StringBuilder();
            for (var i = at + 1; i < text.Length; i++)
            {
                if (text[i] != '"') cell.Append(text[i]);
                else if (i + 1 < text.Length && text[i + 1] == '"') cell.Append(text[i++]);
                // Its closing quote, if the cell ends here; otherwise the quotes are just part of the text.
                else if (i + 1 == text.Length || text[i + 1] is '\t' or '\r' or '\n')
                {
                    at = i + 1;
                    return cell.ToString();
                }
                else break;
            }
        }
        var start = at;
        while (at < text.Length && text[at] is not ('\t' or '\r' or '\n')) at++;
        return text[start..at];
    }

    /// <summary>
    /// What a browser copied, as a page: the part that was selected, without the notes the clipboard puts before it.
    /// Null if it isn't from a web page: editors copy coloured code as HTML too, and that's better as plain text.
    /// </summary>
    public static byte[]? Page(byte[] html)
    {
        var from = Note(html, "SourceURL:");
        if (from is null || !Uri.TryCreate(from, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https" or "file")) return null;
        // The notes count in bytes, so it's cut as bytes.
        if (!int.TryParse(Note(html, "StartFragment:"), out var start) || !int.TryParse(Note(html, "EndFragment:"), out var end)
            || start <= 0 || end <= start || end > html.Length) return null;
        var head = $"""
            <!DOCTYPE html>
            <html>
            <head>
            <meta charset="utf-8">
            <base href="{System.Net.WebUtility.HtmlEncode(address.AbsoluteUri)}">
            <title>{System.Net.WebUtility.HtmlEncode(address.Host)}</title>
            </head>
            <body>

            """.ReplaceLineEndings("\r\n");
        return [.. Utf8.GetBytes(head), .. html.AsSpan(start, end - start), .. "\r\n</body>\r\n</html>\r\n"u8];
    }

    /// <summary>Whether the HTML says that it's cells of Google Sheets, which don't come in any spreadsheet's format.</summary>
    public static bool IsSheet(byte[] html) => html.AsSpan().IndexOf("google-sheets-html-origin"u8) >= 0;

    private static string? Note(byte[] html, string name)
    {
        var notes = html.AsSpan(0, Math.Min(html.Length, 8192));
        // They come before the first tag.
        if (notes.IndexOf((byte)'<') is >= 0 and var tag) notes = notes[..tag];
        var at = notes.IndexOf(Encoding.ASCII.GetBytes(name));
        if (at < 0) return null;
        var value = notes[(at + name.Length)..];
        if (value.IndexOfAny((byte)'\r', (byte)'\n') is >= 0 and var end) value = value[..end];
        return Encoding.UTF8.GetString(value).Trim();
    }
}
