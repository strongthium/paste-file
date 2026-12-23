<p align="center">
  <a href="https://strongthium.com" title="Strongthium Labs"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/banner-2200x440.png" alt="Strongthium Labs: Take back control of your internet."></a>
</p>

[paste-file](../README.md) › [Manual](README.md) › Pasting

# Pasting

With `paste-file` running, a picture, cells or text on the clipboard can be pasted into a folder.

## How to

1. Copy something: **Copy image** in a browser, Print Screen, the Snipping Tool, or Copy in any program.
2. Go to a folder in Explorer, or to the desktop.
3. Right-click and choose **Paste**, or press Ctrl+V. For a picture, Paste on Explorer's toolbar
   works too; for text and cells it stays grey until you right-click or press Ctrl.
4. The new file is there with its name selected. Type another and press Enter, or press Esc to keep the one it has.

Pasting again makes another file. Ctrl+Z undoes a paste, as with any file.

Right-clicking a folder and choosing **Paste** puts the file inside that folder. It isn't shown there, so there's
nothing to rename.

## Dragging

A selection can be dragged instead: cells from Excel (by the edge of the selection), text from Word or a browser, a
picture. Drop it among a folder's files, or on the desktop, and it becomes a file there, of the same kind and with the
same names as a paste.

- It's always a copy: what you dragged stays where it was, even in programs whose drags move things.
- The new file isn't put into rename, and the program you dragged from stays in front, so you can drag the next piece.
- It goes into the folder that's shown, also when it's dropped on a folder's icon in it.
- The clipboard isn't touched, so after dragging cells you can still paste with their formulas in Excel.
- The program has to let its content be dragged out, and not every one does.

Dropping the file into a document again is up to the program you drop it on: some put its content there, some open it
or attach it.

## Folders that need permission

Some folders only take new files from an administrator: `C:\` itself, `C:\Windows`, `C:\Program Files`. Pasting or dropping there,
Windows says that you'll need to provide administrator permission, as it does when you copy any file there:

1. Press **Continue**, and answer Windows' question if it asks one.
2. The file is there with its name selected, as in any folder. Windows may ask again when you change the name, because
   that needs permission too. Esc keeps the name it has.

**Skip** or **Cancel** makes no file, and the picture is still on the clipboard.

`paste-file` never runs as administrator: the permission is given to Explorer, for that one copy. Explorer needs a real
file to copy, so one is saved in `%TEMP%\paste-file` and deleted once it's copied, or within about ten minutes if it isn't.

If the folder shown takes new files but one inside it doesn't, right-clicking that one and choosing **Paste** says that
access is denied. Open it first, and paste there.

## What the file is

| On the clipboard | The file |
|---|---|
| A PNG, JPEG, GIF, WebP, TIFF, AVIF, HEIC or BMP image | the same file, byte for byte, with its own extension |
| An SVG drawing, or a PDF | the same, `.svg` or `.pdf` |
| A plain bitmap: Print Screen, and most editors | `.png`. A bitmap on the clipboard isn't in any file's format, and PNG keeps every pixel |
| An enhanced metafile: a drawing | `.emf` |
| A sound | `.wav` |
| MP3, FLAC, Ogg, M4A, MP4, WebM, MOV or MKV | the same, byte for byte. Few programs copy these: most copy a link, or the file, which Explorer pastes itself |
| Cells from Excel | `.xlsb`: the workbook that Excel makes of the cells, with their formats. Without one, `.xls` |
| Cells from another spreadsheet | `.csv`, with the list separator of your Windows settings |
| Text from a word processor | `.rtf`, with its fonts and pictures |
| Part of a web page | `.html`: the part you selected. Its pictures stay on the web and are shown from there |
| An SVG drawing copied as text | `.svg` |
| Any other text, code from an editor too | `.txt`, in UTF-8 |

The extension comes from the content itself, not from what the program that copied it called it. With several of these
on the clipboard, the first that is a file already is used, in the order the program put them; then a bitmap; then a
metafile. Where there's text, the text decides, whatever pictures of itself come with it, unless it's only the
picture's web address.

Browsers copy a picture as a PNG whatever it was on the page. To have the original JPEG, use **Save image as…**.

## What it's called

`clip`, and if that's taken, `clip1`, `clip2` and so on: the first that's free. A name is taken by a file or a folder of
that name with any extension: with `clip.jpg` there, a PNG is `clip1.png`.

With one folder selected in the window, the name is one that's free in both that folder and the one shown, since Paste
could be going to either.

## What it leaves alone

| | |
|---|---|
| Files copied in Explorer | pasted by Explorer, as ever |
| Anything marked as private, as password managers mark what they copy | it isn't read, and Paste stays grey |
| Anything else | Paste stays grey |

## In other programs

The file is offered only while Explorer or the desktop is in front. In any other program the clipboard holds the picture
as it was copied, and pastes as a picture.

Text and cells aren't touched until the right button, Ctrl, the menu key or F10 goes down in a folder. From then on the
copy is `paste-file`'s: it still pastes everywhere, but Excel no longer sees it as its own, and may paste values
rather than formulas. If that matters, copy the cells again.

While you type a file's name, or in Explorer's address bar, Ctrl+V pastes text as text.

In Open and Save windows, Paste isn't helped.

[Contents](README.md) · [The window and the tray](window.md) →

<!-- strongthium-links -->

---

<p align="center"><sub>
<b>Strongthium open-source tools:</b> <a href="https://github.com/strongthium/cd-keeper">CD Keeper</a> · <a href="https://github.com/strongthium/emudhra-security-patch">eMudhra Security Patch</a> · <a href="https://github.com/strongthium/folder-size">Folder Size</a> · <a href="https://github.com/strongthium/health-reminder">Health Reminder</a> · <a href="https://github.com/strongthium/host-dossier">Host Dossier</a> · <a href="https://github.com/strongthium/music-id">Music ID</a> · <a href="https://github.com/strongthium/outbound-watch">Outbound Watch</a> · <b>Paste File</b> · <a href="https://github.com/strongthium/raw-convert">RAW Convert</a> · <a href="https://github.com/strongthium/video-dispatch">Video Dispatch</a> · <a href="https://github.com/strongthium/webdav-server">WebDAV Server</a> · <a href="https://github.com/strongthium/which-windows">Which Windows</a> · <a href="https://github.com/strongthium/word-link">Word Link</a><br>
<b>More from Strongthium:</b> <a href="https://strongthium.com/linux-server-firewall">Guard</a> · <a href="https://strongthium.com/self-hosted-mail-server">Mail</a> · <a href="https://strongthium.com/self-hosted-live-chat">Chat</a> · <a href="https://strongthium.com/windows-ssh-client">Remote</a> · <a href="https://strongthium.com/twilio-sms-desktop-app">SMS</a> · <a href="https://strongthium.com/time-tracking-invoicing-software">Work</a> · <a href="https://strongthium.com/windows-registry-editor">Registry</a> · <a href="https://strongthium.com/cfml-server">DotCF</a> · <a href="https://strongthium.com/self-hosted-music-server">Music</a> · <a href="https://strongthium.com/video-conferencing-dial-up-modem">Convey</a><br>
<a href="https://strongthium.com">Strongthium Labs</a> · Take back control of your internet.
</sub></p>
