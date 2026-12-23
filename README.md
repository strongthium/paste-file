<p align="center">
  <a href="https://strongthium.com" title="Strongthium Labs"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/banner-2200x440.png" alt="Strongthium Labs: Take back control of your internet."></a>
</p>

# paste-file

[![Build and release](https://github.com/strongthium/paste-file/actions/workflows/release.yml/badge.svg?branch=deploy)](https://github.com/strongthium/paste-file/actions/workflows/release.yml)
[![Latest release](https://img.shields.io/github/v/release/strongthium/paste-file?label=release)](https://github.com/strongthium/paste-file/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

`paste-file` pastes the clipboard as a file in Windows Explorer: an image, a screenshot, cells from Excel, text. Copy
something, then right-click in a folder or on the desktop: **Paste**, which Windows leaves greyed out, works. What you
copied is saved there as a new file, with its name ready to be typed over. It brings back what Windows' scrap files did
until Windows Vista, with ordinary files that any program opens.

Or drag it: a selection dragged out of a program onto a folder or the desktop becomes a file there too.

It's Explorer's own Paste, so Ctrl+V and the button on the toolbar work too, and Ctrl+Z takes it back. It runs in the
tray on Windows 10 and 11, is one file of about 390 KB with nothing to install, and adds nothing to Explorer.

![Paste File's window: on, starting with Windows, and the last file pasted](docs/window.png)

**[The manual](docs/README.md)** goes through every window, with what each part does and how to use it.

## What it makes

| On the clipboard | The file |
|---|---|
| A PNG, JPEG, GIF, WebP, TIFF, AVIF, HEIC or BMP image, an SVG drawing, a PDF | the same, byte for byte |
| A plain bitmap, as Print Screen and most editors copy | `.png`, which loses nothing |
| A drawing (an enhanced metafile) | `.emf` |
| A sound | `.wav` |
| Audio or video, from the few programs that copy the content itself | its own type: `.mp3`, `.flac`, `.mp4`... |
| Cells from Excel | `.xlsb`, a workbook with their formats |
| Cells from another spreadsheet | `.csv` |
| Text from Word and other word processors | `.rtf`, which keeps its look |
| Part of a web page | `.html` |
| Any other text | `.txt` |

The first is called `clip`, then `clip1`, `clip2` and so on. A name counts as taken whatever its extension, so with
`clip.jpg` in the folder a PNG is `clip1.png`.

Files copied in Explorer are pasted as ever. What a password manager copies is marked as private, and is left alone.

Browsers put a copied picture on the clipboard as a PNG, whatever it was on the page, so a JPEG copied from a page is
usually pasted as a PNG. To keep the original, use the browser's **Save image as…**.

## How it works

When a folder or the desktop comes to the front with a picture on the clipboard, `paste-file` puts the picture back
as it was with a file beside it, in the way that Outlook offers an attachment, and Explorer's Paste does the rest. When
another program comes to the front, the file is taken away again, so the picture still pastes into it as a picture.

Text and cells stay as the program that copied them made them until you're about to paste: until the right button, Ctrl
or the menu key goes down in a folder. Excel, for one, pastes its own cells best while the copy is still its own.

While something other than a file is dragged over a folder, a window of `paste-file`'s that can't be seen lies over the
folder's files and takes the drop. Nothing is added to Explorer or to the program it's dragged from.

In a folder that only an administrator can write to, like `C:\`, Explorer can't take a file from another program that
way. There it's given a temporary file to copy instead, so Windows asks for permission as it does when you copy any
file, and **Continue** goes on with the paste. `paste-file` itself never runs as administrator.

## Using it

Download a zip from [Releases](../../releases/latest), or take the `.exe` straight from [`public/`](public), which
always holds the latest build: `paste-file.exe`, about 390 KB, for Windows 10 and 11 on x64 PCs. It runs on the
[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) or a later one installed on the PC, which
Microsoft Update keeps patched. Without it, Windows offers to download it.

Put it where it can stay, run it, and tick **Start with Windows**. Closing the window leaves it working in the tray;
**Quit** is in its icon's menu.

![The same window in the dark](docs/window-dark.png)

From the command line:

```
paste-file                      # opens the window, or the running copy's
paste-file --tray               # starts with the tray icon alone, as it does with Windows
paste-file --about              # opens About
paste-file --theme dark         # light or dark, rather than following Windows
paste-file --sample             # the made-up window of the pictures; the clipboard isn't touched
```

## About and updates

**About** says who makes `paste-file`, with links to Strongthium, and asks GitHub whether there's a newer version. If
there is, **Update** downloads the release, checks it against the release's `SHA256SUMS`, replaces the program and
starts it again. The checksums come with the release, so they catch a damaged download, not a tampered release.

GitHub is asked when About is opened, and when **Check again** is pressed. `api.github.com` sees that the question came
from your address, and which program and version asked.

## Your data

What you copy never leaves the PC and isn't kept: it's in memory while it's on the clipboard, and becomes a file only
when you paste. That includes text, which is read when a folder comes to the front, unless the program that copied it
marked it as private, as password managers do. In a folder, `paste-file` checks whether the right button, Ctrl, the menu
key or F10 is down, while text is waiting to be pasted; it doesn't look at any other key.

For a folder that needs an administrator's permission it saves a temporary copy in `%TEMP%\paste-file`, and deletes it
once the paste is done, or within about ten minutes if it wasn't used. The only thing it keeps is one value in the registry,
if you tick **Start with Windows**; unticking it removes it.

## Building

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download) or a later one.

```
.\build.ps1                 # tests, then the program into public\  (or double-click build.cmd)
.\build.ps1 -Bump revision  # the same as a new version: 1.0.0.0 -> 1.0.0.1
```

`build.ps1` runs the tests (`-SkipTests` skips them), publishes the program, and replaces what's in
[`public/`](public) with it, its `SHA256SUMS` and the `VERSION` it was built as.

The version is in [`VERSION`](VERSION), `major.minor.patch.revision`, and every build reads it.
`-Bump major|minor|patch|revision` or `-Version 2.0.0.0` builds a new one, and `VERSION` is changed once that build
has succeeded, so the version in the repository is always the one in `public/`.

For working on it:

```
dotnet build
dotnet test
dotnet run --project src/PasteFile -- --sample
```

| Folder | What's in it |
|---|---|
| [`src/PasteFile.Core`](src/PasteFile.Core) | which of the clipboard's formats make a file, the names, the object put on the clipboard for Explorer, watching the clipboard and the window in front, taking what's dragged, finding Explorer's folder and starting the rename, and the temporary copy for folders that need permission |
| [`src/PasteFile`](src/PasteFile) | the tray icon and the windows (WPF, with its Fluent theme), starting with Windows |
| [`tests/PasteFile.Tests`](tests/PasteFile.Tests) | the formats, bitmaps made byte by byte, the names, the updater with GitHub's answers made up, and a paste into a folder by Windows' own shell, without the clipboard |
| [`public`](public) | the latest build, made by `build.ps1` |
| [`build.ps1`](build.ps1), [`build.cmd`](build.cmd), [`VERSION`](VERSION) | the builder, and the version it builds |

`master` holds the source. A push to `deploy` (a merge into it counts) runs
[`.github/workflows/release.yml`](.github/workflows/release.yml), which:

1. runs the tests on Windows;
2. builds the x64 program, one `.exe`;
3. publishes release `v<VERSION>` with its zip and `SHA256SUMS`. A version is released once: to release
   again, raise it first (`build.ps1 -Bump revision`).

## Strongthium open-source tools

The other free, MIT-licensed tools from Strongthium Labs, each built by GitHub Actions from its source at [github.com/strongthium](https://github.com/strongthium):

<table>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/cd-keeper"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/cd.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/cd.svg" width="48" height="48" alt="Strongthium CD Keeper icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/cd-keeper"><b>Strongthium CD Keeper</b></a><br>
      <sub><b>CD ripper for Windows.</b> Audio CDs backed up to FLAC one after another, checked against CTDB and tagged from your own Music ID.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/emudhra-security-patch"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/certificate.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/certificate.svg" width="48" height="48" alt="Strongthium eMudhra Security Patch icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/emudhra-security-patch"><b>Strongthium eMudhra Security Patch</b></a><br>
      <sub><b>Certificate trust-store patch for Windows and Linux.</b> Finds eMudhra's G3B and G3C intermediate CAs, and the roots above them, and distrusts them.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/folder-size"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/treemap.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/treemap.svg" width="48" height="48" alt="Strongthium Folder Size icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/folder-size"><b>Strongthium Folder Size</b></a><br>
      <sub><b>Fast disk space analyzer for Windows.</b> Every folder added up, largest first, as a tree, a treemap, the largest files and the space by type.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/health-reminder"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/pill.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/pill.svg" width="48" height="48" alt="Strongthium Health Reminder icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/health-reminder"><b>Strongthium Health Reminder</b></a><br>
      <sub><b>Medication reminder, pill identifier and meal planner for Windows.</b> Insistent reminders of pills, meals and water, with a picture of the very pill to take.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/host-dossier"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/dossier.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/dossier.svg" width="48" height="48" alt="Strongthium Host Dossier icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/host-dossier"><b>Strongthium Host Dossier</b></a><br>
      <sub><b>Domain and IP lookup tool for Windows and Linux.</b> WHOIS, DNS, TLS, open ports and every mail record of a domain or an address, in one report.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/music-id"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/music.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/music.svg" width="48" height="48" alt="Strongthium Music ID icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/music-id"><b>Strongthium Music ID</b></a><br>
      <sub><b>Song identification server for Linux and Windows.</b> A song found by its fingerprint or its names, from MusicBrainz and AcoustID data kept on your own machine.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/outbound-watch"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/outbound.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/outbound.svg" width="48" height="48" alt="Strongthium Outbound Watch icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/outbound-watch"><b>Strongthium Outbound Watch</b></a><br>
      <sub><b>Outbound connection monitor for Windows.</b> Where every program on your PC connects to, live and as history, and a warning when one goes somewhere new.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/raw-convert"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/camera.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/camera.svg" width="48" height="48" alt="Strongthium RAW Convert icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/raw-convert"><b>Strongthium RAW Convert</b></a><br>
      <sub><b>Batch CR2 to PNG and TIFF converter for Windows.</b> Folders of Canon RAW photos made lossless PNG or TIFF at full size, with the date, camera and GPS kept.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/video-dispatch"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/video.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/video.svg" width="48" height="48" alt="Strongthium Video Dispatch icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/video-dispatch"><b>Strongthium Video Dispatch</b></a><br>
      <sub><b>TikTok and YouTube uploader and video editor for Windows.</b> One video queued to TikTok, YouTube and Shorts, cut and trimmed with Windows' own tools.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/webdav-server"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/webdav.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/webdav.svg" width="48" height="48" alt="Strongthium WebDAV Server icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/webdav-server"><b>Strongthium WebDAV Server</b></a><br>
      <sub><b>Self-hosted WebDAV server for Linux and Windows.</b> Files by user or by path, Nextcloud-compatible, with bans and IP, ASN and country whitelists.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/which-windows"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/usb.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/usb.svg" width="48" height="48" alt="Strongthium Which Windows icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/which-windows"><b>Strongthium Which Windows</b></a><br>
      <sub><b>Windows installer USB and ISO version checker, for Windows.</b> Which Windows a setup USB drive or ISO installs: every edition, with its version, build and date.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://github.com/strongthium/word-link"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/link.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/link.svg" width="48" height="48" alt="Strongthium Word Link icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://github.com/strongthium/word-link"><b>Strongthium Word Link</b></a><br>
      <sub><b>Clue finder for word-association party games, for Windows.</b> The board by colour in, a one-word clue out: the word that links the most of yours and keeps clear of the rest.</sub>
    </td>
  </tr>
</table>

## More from Strongthium

Strongthium Labs also makes software for running your own servers and Windows PCs, for talking to your customers, for billing your hours, and for playing the music you own, at [strongthium.com](https://strongthium.com):

<table>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/linux-server-firewall"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/guard.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/guard.svg" width="48" height="48" alt="Strongthium Guard icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/linux-server-firewall"><b>Strongthium Guard</b></a><br>
      <sub><b>Linux server firewall.</b> Locks down your Linux servers, reads their logs and shuts out whoever attacks them, within seconds.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/self-hosted-mail-server"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/mail.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/mail.svg" width="48" height="48" alt="Strongthium Mail icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/self-hosted-mail-server"><b>Strongthium Mail</b></a><br>
      <sub><b>Self-hosted mail server for Linux and Windows.</b> Receives, checks and sends your mail, and tells you exactly why it refused what it refused.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/self-hosted-live-chat"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/chat.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/chat.svg" width="48" height="48" alt="Strongthium Chat icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/self-hosted-live-chat"><b>Strongthium Chat</b></a><br>
      <sub><b>Self-hosted live chat for Linux and Windows.</b> A chat on your websites and text messages in one inbox, answered from Windows or a browser.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/windows-ssh-client"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/remote.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/remote.svg" width="48" height="48" alt="Strongthium Remote icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/windows-ssh-client"><b>Strongthium Remote</b></a><br>
      <sub><b>Windows SSH client.</b> SSH terminal, file manager, editor, server task manager, database client and remote desktop in tabs, in one program.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/twilio-sms-desktop-app"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/sms.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/sms.svg" width="48" height="48" alt="Strongthium SMS icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/twilio-sms-desktop-app"><b>Strongthium SMS</b></a><br>
      <sub><b>Twilio text messages for Windows.</b> Sends and receives your own Twilio account's texts from Windows, and blocks senders by number or by country.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/time-tracking-invoicing-software"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/work.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/work.svg" width="48" height="48" alt="Strongthium Work icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/time-tracking-invoicing-software"><b>Strongthium Work</b></a><br>
      <sub><b>Time tracking and invoicing for Windows.</b> Logs the hours you work for each client, and turns them into invoices e-mailed as PDF, alone or with a team.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/windows-registry-editor"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/registry.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/registry.svg" width="48" height="48" alt="Strongthium Registry icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/windows-registry-editor"><b>Strongthium Registry</b></a><br>
      <sub><b>Windows registry editor.</b> Shows what each key and value means, finds any key in seconds, and backs up every change before it's made.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/cfml-server"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/dotcf.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/dotcf.svg" width="48" height="48" alt="Strongthium DotCF icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/cfml-server"><b>Strongthium DotCF</b></a><br>
      <sub><b>CFML server for Windows and Linux.</b> Runs applications written for Adobe ColdFusion and Lucee on .NET, web server and all, in one program.</sub>
    </td>
  </tr>
  <tr>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/self-hosted-music-server"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/music-server.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/music-server.svg" width="48" height="48" alt="Strongthium Music icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/self-hosted-music-server"><b>Strongthium Music</b></a><br>
      <sub><b>Self-hosted music server for Windows and Linux.</b> Streams the songs you own to any browser, with karaoke, radios, podcasts and a studio to make your own.</sub>
    </td>
    <td width="64" align="center" valign="top">
      <a href="https://strongthium.com/video-conferencing-dial-up-modem"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/dark/convey.svg"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/icons/light/convey.svg" width="48" height="48" alt="Strongthium Convey icon"></picture></a>
    </td>
    <td valign="top">
      <a href="https://strongthium.com/video-conferencing-dial-up-modem"><b>Strongthium Convey</b></a><br>
      <sub><b>Video conferencing for Windows.</b> Video, sound and text chat between Windows PCs, over the Internet, a dial-up modem or a cable.</sub>
    </td>
  </tr>
</table>

## License

MIT, see [LICENSE](LICENSE).
