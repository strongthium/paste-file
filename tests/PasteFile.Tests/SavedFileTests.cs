using System.Security.AccessControl;
using System.Security.Principal;

namespace Strongthium.PasteFile.Tests;

public sealed class SavedFileTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("paste-file-saved-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void AFolderOfOnesOwnNeedsNoPermission()
    {
        Assert.False(SavedFile.NeedsPermission(folder));
        Assert.Empty(Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public void AFolderThatRefusesNewFilesNeedsPermission()
    {
        var info = new DirectoryInfo(folder);
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        var access = info.GetAccessControl();
        access.AddAccessRule(rule);
        info.SetAccessControl(access);
        try
        {
            Assert.True(SavedFile.NeedsPermission(folder));
        }
        finally
        {
            access.RemoveAccessRule(rule);
            info.SetAccessControl(access);
        }
    }

    [Fact]
    public void AFolderThatIsntThereIsNotAMatterOfPermission() => Assert.False(SavedFile.NeedsPermission(Path.Combine(folder, "none")));

    [Fact]
    public async Task ItIsDeletedOnceItsNoLongerRead()
    {
        var saved = SavedFile.TryCreate(ClipFile.From([Clips.Named("PNG", Clips.Png)])!, "clip.png", [folder])!;
        using (File.Open(saved.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            saved.Delete();
            Assert.True(File.Exists(saved.FullPath));
        }
        for (var tries = 0; tries < 50 && File.Exists(saved.FullPath); tries++) await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.False(File.Exists(saved.FullPath));
    }

    [Fact]
    public void ItIsSavedUnderItsNameAndDeleted()
    {
        var content = ClipFile.From([Clips.Named("PNG", Clips.Png)])!;
        var saved = SavedFile.TryCreate(content, "clip3.png", [folder])!;
        Assert.Equal("clip3.png", Path.GetFileName(saved.FullPath));
        Assert.Equal(Clips.Png, File.ReadAllBytes(saved.FullPath));
        Assert.True(saved.IsFor(content, "clip3.png", [folder]));
        Assert.False(saved.IsFor(content, "clip4.png", [folder]));
        Assert.False(saved.IsFor(content, "clip3.png", [folder, folder]));

        saved.Delete();
        Assert.False(File.Exists(saved.FullPath));
        Assert.False(saved.IsFor(content, "clip3.png", [folder]));
    }
}
