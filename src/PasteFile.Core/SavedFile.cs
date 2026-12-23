using System.Runtime.InteropServices;

namespace Strongthium.PasteFile;

/// <summary>
/// The clipboard's content saved in a folder of this program's in %TEMP%, for Explorer to copy to a folder that needs an
/// administrator's permission. It's deleted once it has been copied.
/// </summary>
internal sealed class SavedFile
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "paste-file");

    private readonly ClipFile content;

    private SavedFile(ClipFile content, string fullPath, string[] folders)
    {
        this.content = content;
        FullPath = fullPath;
        Folders = folders;
    }

    public string FullPath { get; }

    public string Name => Path.GetFileName(FullPath);

    public int Length => content.Bytes.Length;

    /// <summary>Where it may be copied to.</summary>
    public string[] Folders { get; }

    /// <summary>When to stop waiting for that.</summary>
    public DateTime Until { get; set; }

    public bool IsFor(ClipFile other, string name, string[] folders) =>
        ReferenceEquals(content, other) && Name == name && Folders.SequenceEqual(folders) && File.Exists(FullPath);

    /// <summary>Saves it, or null if it can't be.</summary>
    public static SavedFile? TryCreate(ClipFile content, string name, string[] folders)
    {
        try
        {
            // Explorer shows the name of the folder that it copies from.
            var folder = Path.Combine(Root, Guid.NewGuid().ToString("N"), "Clipboard");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, name);
            File.WriteAllBytes(path, content.Bytes);
            return new SavedFile(content, path, folders);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Deletes it, now or as soon as Windows has let go of it.</summary>
    public void Delete()
    {
        var folder = Path.GetDirectoryName(Path.GetDirectoryName(FullPath))!;
        if (Delete(folder)) return;
        Task.Run(async () =>
        {
            for (var tries = 0; tries < 60 && !Delete(folder); tries++) await Task.Delay(500);
        });
    }

    /// <summary>Deletes everything saved, by this run or one that didn't end as it should.</summary>
    public static void DeleteAll() => Delete(Root);

    private static bool Delete(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Not there, or still being read.
            return !Directory.Exists(folder);
        }
    }

    /// <summary>Whether Windows refuses this user a new file in the folder. Nothing is written to find out.</summary>
    public static bool NeedsPermission(string folder)
    {
        const uint AddFile = 0x2, ShareAll = 0x7, OpenExisting = 3, BackupSemantics = 0x02000000;
        const int AccessDenied = 5;
        using var handle = Native.CreateFile(folder, AddFile, ShareAll, 0, OpenExisting, BackupSemantics, 0);
        return handle.IsInvalid && Marshal.GetLastPInvokeError() == AccessDenied;
    }
}
