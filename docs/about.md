<p align="center">
  <a href="https://strongthium.com" title="Strongthium Labs"><img src="https://raw.githubusercontent.com/strongthium/.github/main/profile/banner-2200x440.png" alt="Strongthium Labs: Take back control of your internet."></a>
</p>

[paste-file](../README.md) › [Manual](README.md) › About and updates

# About and updates

Getting `paste-file`, keeping it up to date, and removing it.

## Installing

There's nothing to install. Download the zip of the latest release from
[Releases](https://github.com/strongthium/paste-file/releases/latest), or take `paste-file.exe` straight from the
repository's [`public/`](../public) folder, which always holds the latest build. Put it somewhere it can stay, and run it.

| | |
|---|---|
| Windows | 10 or 11, on an x64 PC |
| .NET | the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) or a later one, which Microsoft Update keeps patched |
| The zip | `paste-file-<version>-win-x64-needs-dotnet.zip`, with `paste-file.exe` in it. Each release also has `SHA256SUMS`, the checksum of the zip |

To remove it, untick **Start with Windows**, choose **Quit** in the tray icon's menu, and delete `paste-file.exe`. It
keeps nothing else.

## The About window

<img src="about.png" width="100%" alt="About Paste File">

From the top: the banner, which opens strongthium.com; the program's version; whether there's a newer one; **What we
do**; **More from Strongthium**, its other software; and links to the source code, the license, reporting a
vulnerability, and Strongthium elsewhere. Every link opens in your web browser.

## The update check

When About is opened, it asks GitHub for the latest release of `paste-file`, and says:

| | |
|---|---|
| *You have the latest version.* | nothing to do |
| *Version 1.0.0.1 is out. You have 1.0.0.0.* | with **Update to 1.0.0.1 and restart** and **What's new** |
| *This is newer than the latest release, 1.0.0.0.* | a build newer than any release |
| *Couldn't ask GitHub for the latest version* | with the reason under it: see [Messages](messages.md) |

**Check again** asks again. Updating downloads the release's zip, checks it against the release's `SHA256SUMS`, replaces
the program and starts it again. Nothing is downloaded until you press it, and nothing is asked unless About is opened.

← [The window and the tray](window.md) · [Contents](README.md) · [The command line](command-line.md) →

<!-- strongthium-links -->

---

<p align="center"><sub>
<b>Strongthium open-source tools:</b> <a href="https://github.com/strongthium/cd-keeper">CD Keeper</a> · <a href="https://github.com/strongthium/emudhra-security-patch">eMudhra Security Patch</a> · <a href="https://github.com/strongthium/folder-size">Folder Size</a> · <a href="https://github.com/strongthium/health-reminder">Health Reminder</a> · <a href="https://github.com/strongthium/host-dossier">Host Dossier</a> · <a href="https://github.com/strongthium/music-id">Music ID</a> · <a href="https://github.com/strongthium/outbound-watch">Outbound Watch</a> · <b>Paste File</b> · <a href="https://github.com/strongthium/raw-convert">RAW Convert</a> · <a href="https://github.com/strongthium/video-dispatch">Video Dispatch</a> · <a href="https://github.com/strongthium/webdav-server">WebDAV Server</a> · <a href="https://github.com/strongthium/which-windows">Which Windows</a> · <a href="https://github.com/strongthium/word-link">Word Link</a><br>
<b>More from Strongthium:</b> <a href="https://strongthium.com/linux-server-firewall">Guard</a> · <a href="https://strongthium.com/self-hosted-mail-server">Mail</a> · <a href="https://strongthium.com/self-hosted-live-chat">Chat</a> · <a href="https://strongthium.com/windows-ssh-client">Remote</a> · <a href="https://strongthium.com/twilio-sms-desktop-app">SMS</a> · <a href="https://strongthium.com/time-tracking-invoicing-software">Work</a> · <a href="https://strongthium.com/windows-registry-editor">Registry</a> · <a href="https://strongthium.com/cfml-server">DotCF</a> · <a href="https://strongthium.com/self-hosted-music-server">Music</a> · <a href="https://strongthium.com/video-conferencing-dial-up-modem">Convey</a><br>
<a href="https://strongthium.com">Strongthium Labs</a> · Take back control of your internet.
</sub></p>
