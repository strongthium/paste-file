namespace Strongthium.PasteFile;

/// <summary>What a pasted file is called: clip, then clip1, clip2...</summary>
public static class FileNames
{
    public const string Stem = "clip";

    /// <summary>The first name that's free in every one of these folders. A name is taken by a file or folder of it with
    /// any extension: with clip.jpg there, a PNG is clip1.png.</summary>
    public static string Next(string extension, params IEnumerable<string> folders)
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders)
        {
            try
            {
                foreach (var path in Directory.EnumerateFileSystemEntries(folder, Stem + "*")) taken.Add(StemOf(Path.GetFileName(path)));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // A folder that can't be listed: Explorer asks, if the name turns out to be taken.
            }
        }
        var name = Stem;
        for (var number = 1; taken.Contains(name); number++) name = Stem + number;
        return name + extension;
    }

    // Up to the first dot, so that clip.tar.gz takes "clip".
    private static string StemOf(string name) => name.IndexOf('.') is > 0 and var dot ? name[..dot] : name;
}
