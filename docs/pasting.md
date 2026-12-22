<p align="center">
  <a href="https://strongthium.com" title="Strongthium Labs"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/banner-2200x440.png" alt="Strongthium Labs: Take back control of your internet."></a>
</p>

[paste-file](../README.md) › [Manual](README.md) › Pasting

# Pasting

With `paste-file` running, a picture on the clipboard can be pasted into a folder.

## How to

1. Copy a picture: **Copy image** in a browser, Print Screen, the Snipping Tool, or Copy in an image editor.
2. Go to a folder in Explorer, or to the desktop.
3. Right-click and choose **Paste**, or press Ctrl+V, or press Paste on Explorer's toolbar.
4. The new file is there with its name selected. Type another and press Enter, or press Esc to keep the one it has.

Pasting again makes another file. Ctrl+Z undoes a paste, as with any file.

Right-clicking a folder and choosing **Paste** puts the file inside that folder. It isn't shown there, so there's
nothing to rename.

## What the file is

| On the clipboard | The file |
|---|---|
| A PNG, JPEG, GIF, WebP, TIFF, AVIF, HEIC or BMP image | the same file, byte for byte, with its own extension |
| An SVG drawing, or a PDF | the same, `.svg` or `.pdf` |
| A plain bitmap: Print Screen, and most editors | `.png`. A bitmap on the clipboard isn't in any file's format, and PNG keeps every pixel |
| An enhanced metafile: a drawing | `.emf` |
| A sound | `.wav` |

The extension comes from the content itself, not from what the program that copied it called it. With several of these
on the clipboard, the first that is a file already is used, in the order the program put them; then a bitmap; then a
metafile.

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
| Text | Paste stays grey |
| Text with a picture of itself, like cells of a spreadsheet | it's text, so Paste stays grey. A picture whose only text is its web address is still a picture |
| Anything else | Paste stays grey |

## In other programs

The file is offered only while Explorer or the desktop is in front. In any other program the clipboard holds the picture
as it was copied, and pastes as a picture. In Open and Save windows, Paste isn't helped.

[Contents](README.md) · [The window and the tray](window.md) →

<!-- strongthium-links -->

---

<p align="center"><sub>
<b>Strongthium open-source tools:</b> <a href="https://github.com/strongthium/cd-keeper">CD Keeper</a> · <a href="https://github.com/strongthium/emudhra-security-patch">eMudhra Security Patch</a> · <a href="https://github.com/strongthium/folder-size">Folder Size</a> · <a href="https://github.com/strongthium/health-reminder">Health Reminder</a> · <a href="https://github.com/strongthium/host-dossier">Host Dossier</a> · <a href="https://github.com/strongthium/music-id">Music ID</a> · <a href="https://github.com/strongthium/outbound-watch">Outbound Watch</a> · <b>Paste File</b> · <a href="https://github.com/strongthium/raw-convert">RAW Convert</a> · <a href="https://github.com/strongthium/video-dispatch">Video Dispatch</a> · <a href="https://github.com/strongthium/webdav-server">WebDAV Server</a> · <a href="https://github.com/strongthium/which-windows">Which Windows</a> · <a href="https://github.com/strongthium/word-link">Word Link</a><br>
<b>More from Strongthium:</b> <a href="https://strongthium.com/linux-server-firewall">Guard</a> · <a href="https://strongthium.com/self-hosted-mail-server">Mail</a> · <a href="https://strongthium.com/self-hosted-live-chat">Chat</a> · <a href="https://strongthium.com/windows-ssh-client">Remote</a> · <a href="https://strongthium.com/twilio-sms-desktop-app">SMS</a> · <a href="https://strongthium.com/time-tracking-invoicing-software">Work</a> · <a href="https://strongthium.com/windows-registry-editor">Registry</a> · <a href="https://strongthium.com/cfml-server">DotCF</a> · <a href="https://strongthium.com/self-hosted-music-server">Music</a> · <a href="https://strongthium.com/video-conferencing-dial-up-modem">Convey</a><br>
<a href="https://strongthium.com">Strongthium Labs</a> · Take back control of your internet.
</sub></p>
