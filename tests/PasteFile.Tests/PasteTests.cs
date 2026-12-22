using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Threading;

namespace Strongthium.PasteFile.Tests;

/// <summary>
/// A paste by Windows' own shell. Explorer's Paste gives what's on the clipboard to the folder's drop target: here, the
/// same object is given to the same drop target, without the clipboard.
/// </summary>
public sealed class PasteTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("paste-file-paste-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void AFolderTakesThePictureAsAFile()
    {
        ClipFormat[] formats = [Clips.Named("PNG", Clips.Png)];
        Assert.Equal(1, Paste(new ClipData(formats, ClipFile.From(formats), () => FileNames.Next(".png", folder)), "clip.png"));
        Assert.Equal(Clips.Png, File.ReadAllBytes(Path.Combine(folder, "clip.png")));

        // And again, which is numbered.
        Paste(new ClipData(formats, ClipFile.From(formats), () => FileNames.Next(".png", folder)), "clip1.png");
        Assert.Equal(2, Directory.GetFiles(folder).Length);
    }

    [Fact]
    public void ABitmapArrivesAsAPng()
    {
        ClipFormat[] formats = [Clips.Bitmap()];
        Paste(new ClipData(formats, ClipFile.From(formats), () => "clip.png"), "clip.png");
        Assert.Equal(".png", ClipFile.Recognize(File.ReadAllBytes(Path.Combine(folder, "clip.png")))?.Extension);
    }

    [Fact]
    public void ASavedFileIsCopiedAndStaysWhereItWas()
    {
        // As it's offered where an administrator's permission is needed; the asking is Windows' own.
        ClipFormat[] formats = [Clips.Named("PNG", Clips.Png)];
        var content = ClipFile.From(formats)!;
        var saved = SavedFile.TryCreate(content, "clip.png", [folder])!;
        try
        {
            Assert.Equal(1, Paste(new ClipData(formats, content, () => "wrong.png", () => saved.FullPath), "clip.png"));
            Assert.Equal(Clips.Png, File.ReadAllBytes(Path.Combine(folder, "clip.png")));
            Assert.Single(Directory.GetFiles(folder));
            Assert.True(File.Exists(saved.FullPath));
        }
        finally
        {
            saved.Delete();
        }
    }
    [Fact]
    public void WithoutTheFileAFolderRefusesIt()
    {
        // As the clipboard is without this program.
        Assert.Equal(0, Paste(new ClipData([Clips.Named("PNG", Clips.Png)], null, () => ""), null));
        Assert.Empty(Directory.GetFiles(folder));
    }

    /// <summary>Drops it into the folder if the folder takes it, and says what the folder would do: 0, nothing; 1, copy.</summary>
    private int Paste(ClipData data, string? expected)
    {
        var effect = 0;
        Exception? problem = null;
        var thread = new Thread(() =>
        {
            try
            {
                Marshal.ThrowExceptionForHR(Math.Min(Native.OleInitialize(0), 0));
                var itemId = typeof(IShellItem).GUID;
                Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(folder, 0, ref itemId, out var item));
                var uiObject = new Guid("3981E225-F559-11D3-8E3A-00C04F6837D5");
                var targetId = typeof(IDropTarget).GUID;
                Marshal.ThrowExceptionForHR(item.BindToHandler(0, ref uiObject, ref targetId, out var found));
                var target = (IDropTarget)found;
                const int LeftButton = 1, AnyEffect = 7;
                effect = AnyEffect;
                // It refuses with no effect or, when it comes to the drop, with an error.
                Marshal.ThrowExceptionForHR(target.DragEnter(data, LeftButton, 0, ref effect));
                if (effect == 0)
                {
                    target.DragLeave();
                    return;
                }
                var done = effect;
                var answer = target.Drop(data, 0, 0, ref done);
                if (answer < 0 && expected is null)
                {
                    effect = 0;
                    return;
                }
                Marshal.ThrowExceptionForHR(answer);
                // The shell may write it on a thread of its own, which needs this one to answer.
                for (var until = DateTime.UtcNow.AddSeconds(15); DateTime.UtcNow < until && !IsThere(Path.Combine(folder, expected!));)
                {
                    Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                    Thread.Sleep(20);
                }
            }
            catch (Exception exception)
            {
                problem = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)));
        Assert.Null(problem);
        if (expected is not null) Assert.True(File.Exists(Path.Combine(folder, expected)));
        return effect;
    }

    private static bool IsThere(string path)
    {
        try
        {
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return file.Length > 0;
        }
        catch (IOException)
        {
            return false;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, nint context, ref Guid id, out IShellItem item);

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig] int BindToHandler(nint context, ref Guid handler, ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object found);
    }

    [ComImport, Guid("00000122-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDropTarget
    {
        [PreserveSig] int DragEnter(IDataObject data, int keys, long point, ref int effect);
        [PreserveSig] int DragOver(int keys, long point, ref int effect);
        [PreserveSig] int DragLeave();
        [PreserveSig] int Drop(IDataObject data, int keys, long point, ref int effect);
    }
}
