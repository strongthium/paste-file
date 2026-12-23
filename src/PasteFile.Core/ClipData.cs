using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace Strongthium.PasteFile;

/// <summary>
/// What this program puts on the clipboard: everything that was there, and, for Explorer, the same content as a file, in
/// the way that Outlook offers an attachment. That is what makes Explorer's own Paste work: it asks for the file's name,
/// then its content, and writes the file itself. Without <paramref name="file"/>, it's just what was there.
/// </summary>
/// <remarks>
/// With <paramref name="saveFile"/>, which saves the content and gives the path, Explorer is offered that file to copy
/// instead. Folders that need an administrator's permission take only this: Explorer asks for the permission when it
/// copies a file, but with content from another program it just says that access is denied. It's one or the other,
/// because Explorer settles on the first kind it finds and doesn't go on to the next.
/// </remarks>
internal sealed class ClipData(IReadOnlyList<ClipFormat> formats, ClipFile? file, Func<string> nameFile, Func<string?>? saveFile = null) : IDataObject
{
    private const int NoFormat = unchecked((int)0x80040064), NoMedium = unchecked((int)0x80040069), NotImplemented = unchecked((int)0x80004001),
        NoAdvise = unchecked((int)0x80040003), OutOfMemory = unchecked((int)0x8007000E);

    private static readonly uint
        Descriptor = Native.RegisterClipboardFormat("FileGroupDescriptorW"),
        Contents = Native.RegisterClipboardFormat("FileContents"),
        DropEffect = Native.RegisterClipboardFormat("Preferred DropEffect"),
        // Clipboard histories have the original already, and shouldn't list it again.
        NotForMonitors = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"),
        NotForHistory = Native.RegisterClipboardFormat("CanIncludeInClipboardHistory"),
        NotForCloud = Native.RegisterClipboardFormat("CanUploadToCloudClipboard"),
        // Says that those are this program's doing, not the wish of the program that copied.
        Mark = Native.RegisterClipboardFormat(ClipFile.OursMark);

    private static readonly byte[] Zero = new byte[4], One = [1, 0, 0, 0];

    /// <summary>Explorer has asked for the file's name, so a paste is on its way.</summary>
    public event Action<string>? NameTaken;

    /// <summary>Explorer has been given the file's content, and is writing it.</summary>
    public event Action<string>? ContentTaken;

    private string? name;

    public void GetData(ref FORMATETC format, out STGMEDIUM medium)
    {
        medium = default;
        var id = (uint)(ushort)format.cfFormat;
        if (file is not null && saveFile is null && id == Contents)
        {
            if (format.lindex is not (0 or -1)) Marshal.ThrowExceptionForHR(NoFormat);
            var bytes = file.Bytes;
            if ((format.tymed & TYMED.TYMED_ISTREAM) != 0)
            {
                medium.tymed = TYMED.TYMED_ISTREAM;
                medium.unionmember = Native.SHCreateMemStream(bytes, (uint)bytes.Length);
                if (medium.unionmember == 0) Marshal.ThrowExceptionForHR(OutOfMemory);
            }
            else if ((format.tymed & TYMED.TYMED_HGLOBAL) != 0) Global(ref medium, bytes);
            else Marshal.ThrowExceptionForHR(NoMedium);
            if (name is { } taken) ContentTaken?.Invoke(taken);
            return;
        }
        if (Find(id) is not { } found)
        {
            Marshal.ThrowExceptionForHR(NoFormat);
            return;
        }
        if (id == ClipFormat.EnhancedMetafile)
        {
            if ((format.tymed & TYMED.TYMED_ENHMF) == 0) Marshal.ThrowExceptionForHR(NoMedium);
            medium.tymed = TYMED.TYMED_ENHMF;
            medium.unionmember = Native.SetEnhMetaFileBits((uint)found.Length, found);
            return;
        }
        if ((format.tymed & TYMED.TYMED_HGLOBAL) == 0) Marshal.ThrowExceptionForHR(NoMedium);
        Global(ref medium, found);
    }

    private static void Global(ref STGMEDIUM medium, byte[] bytes)
    {
        medium.tymed = TYMED.TYMED_HGLOBAL;
        medium.unionmember = Native.ToGlobal(bytes);
    }

    private byte[]? Find(uint id)
    {
        if (file is not null && saveFile is not null && id == ClipFormat.Files) return saveFile() is { } path ? DropFiles(path) : null;
        if (file is not null && saveFile is null && id == Descriptor)
        {
            name = nameFile();
            NameTaken?.Invoke(name);
            return Describe(name, DateTime.UtcNow);
        }
        if (file is not null && id == DropEffect) return One;
        if (id == NotForMonitors || id == NotForHistory || id == NotForCloud || id == Mark) return Zero;
        return formats.FirstOrDefault(format => format.Id == id)?.Bytes;
    }

    /// <summary>A FILEGROUPDESCRIPTORW of one file: how many there are, then its FILEDESCRIPTORW, with the time and the name.</summary>
    internal static byte[] Describe(string name, DateTime written)
    {
        const uint HasWriteTime = 0x20, IsUnicode = 0x80000000;
        const int File = 4, WriteTime = File + 56, Name = File + 72, NameLength = 260;
        var group = new byte[File + 592];
        BinaryPrimitives.WriteInt32LittleEndian(group, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(group.AsSpan(File), HasWriteTime | IsUnicode);
        BinaryPrimitives.WriteInt64LittleEndian(group.AsSpan(WriteTime), written.ToFileTimeUtc());
        Encoding.Unicode.GetBytes(name.AsSpan(0, Math.Min(name.Length, NameLength - 1)), group.AsSpan(Name));
        return group;
    }

    /// <summary>A DROPFILES of one file: where the names start, that they're Unicode, then the path, and an empty one to end.</summary>
    internal static byte[] DropFiles(string path)
    {
        const int Header = 20, IsUnicode = 16;
        var files = new byte[Header + (path.Length + 2) * sizeof(char)];
        BinaryPrimitives.WriteInt32LittleEndian(files, Header);
        BinaryPrimitives.WriteInt32LittleEndian(files.AsSpan(IsUnicode), 1);
        Encoding.Unicode.GetBytes(path, files.AsSpan(Header));
        return files;
    }

    private IEnumerable<FORMATETC> Offered()
    {
        if (file is not null)
        {
            if (saveFile is not null) yield return Format(ClipFormat.Files, TYMED.TYMED_HGLOBAL);
            else
            {
                yield return Format(Descriptor, TYMED.TYMED_HGLOBAL);
                yield return Format(Contents, TYMED.TYMED_ISTREAM | TYMED.TYMED_HGLOBAL, 0);
            }
            yield return Format(DropEffect, TYMED.TYMED_HGLOBAL);
        }
        foreach (var format in formats)
            if (format.Id != NotForMonitors && format.Id != NotForHistory && format.Id != NotForCloud && format.Id != Mark && format.Id != DropEffect)
                yield return Format(format.Id, format.Id == ClipFormat.EnhancedMetafile ? TYMED.TYMED_ENHMF : TYMED.TYMED_HGLOBAL);
        yield return Format(NotForMonitors, TYMED.TYMED_HGLOBAL);
        yield return Format(NotForHistory, TYMED.TYMED_HGLOBAL);
        yield return Format(NotForCloud, TYMED.TYMED_HGLOBAL);
        yield return Format(Mark, TYMED.TYMED_HGLOBAL);
    }

    private static FORMATETC Format(uint id, TYMED medium, int index = -1) =>
        new() { cfFormat = unchecked((short)id), dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = index, tymed = medium };

    public int QueryGetData(ref FORMATETC format)
    {
        var (id, medium) = (format.cfFormat, format.tymed);
        return Offered().Any(offered => offered.cfFormat == id && (offered.tymed & medium) != 0) ? 0 : NoFormat;
    }

    public IEnumFORMATETC EnumFormatEtc(DATADIR direction)
    {
        if (direction != DATADIR.DATADIR_GET) Marshal.ThrowExceptionForHR(NotImplemented);
        var offered = Offered().ToArray();
        Marshal.ThrowExceptionForHR(Native.SHCreateStdEnumFmtEtc((uint)offered.Length, offered, out var enumerator));
        return enumerator;
    }

    /// <summary>Explorer leaves notes on the object (a description of the drop, how a paste went). Nothing here needs them,
    /// so they are taken and let go of.</summary>
    public void SetData(ref FORMATETC format, ref STGMEDIUM medium, bool release)
    {
        if (release) Native.ReleaseStgMedium(ref medium);
    }

    public void GetDataHere(ref FORMATETC format, ref STGMEDIUM medium) => Marshal.ThrowExceptionForHR(NotImplemented);

    public int GetCanonicalFormatEtc(ref FORMATETC formatIn, out FORMATETC formatOut)
    {
        formatOut = formatIn;
        return NotImplemented;
    }

    public int DAdvise(ref FORMATETC format, ADVF advf, IAdviseSink sink, out int connection)
    {
        connection = 0;
        return NoAdvise;
    }

    public void DUnadvise(int connection) => Marshal.ThrowExceptionForHR(NoAdvise);

    public int EnumDAdvise(out IEnumSTATDATA? enumerator)
    {
        enumerator = null;
        return NoAdvise;
    }
}
