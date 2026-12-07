# Xiazaikuai (Chitu Downloader)

> **Fast as the Red Hare.** A Windows desktop **multi-cloud-drive + BitTorrent (magnet / .torrent) downloader**.
> Quark / UC / Aliyun Drive / Xunlei Drive in one UI: share-link parsing, no-transfer direct links,
> high-concurrency multi-connection downloads, download-while-playing, multi-account management,
> dark mode — plus built-in **BitTorrent** support.
> Built with **.NET Framework 4.8 + WPF**.

<p align="center">
  <img src="src/Chitu/Resources/app-logo.png" width="120" alt="Xiazaikuai">
</p>
<p align="center">
  <img src="https://img.shields.io/github/repo-size/John138168/xiazaikuai?style=social" alt="Repo Size">
  <img src="https://img.shields.io/github/license/John138168/xiazaikuai?style=social" alt="License">
  <img src="https://img.shields.io/github/stars/John138168/xiazaikuai?style=social" alt="Stars">
</p>

---

## Features

### Cloud-drive download
- **Shared-write disk cache**: every connection writes into the same file; adapts automatically to HDD / SSD (HDD uses batched write-merge, gentle on the disk head).
- **High-concurrency multi-connection**: up to 4096 connections per file, auto-tuned to file size.
- **Per-drive connection budgets**: Quark 512 / UC 256 / Aliyun 64 / Xunlei 16.
- **Three performance modes**: Standard / Boost / Overdrive — one-click switch of the per-file concurrency cap (512 / 1024 / 3000).
- **Resume support**: pause, resume, and recovery from link expiry — never restart from zero (also works for no-transfer tasks).
- **No-transfer direct links**: right-click "Download without transfer", saves without consuming cloud-drive quota.
- **Multi-account**: one-click account switching, keyed by the drive's real user ID, avatars and nicknames in the list.
- **Rate-limit auto-adapt / instant cleanup on cancel / disk protection / pre-download free-space check / auto-retry on failure**.

### BitTorrent (magnet / .torrent)
- **Magnet link or .torrent file**: paste a magnet or drag in a torrent file; drag-and-drop supported.
- **P2P engine**: powered by the open-source **MonoTorrent** library, with DHT and multi-tracker support.
- **Task management**: progress, speed, peer count, pause / resume / remove; keeps downloading after the window is closed.
- **Duplicate-torrent handling**: downloading the same torrent again is auto-arranged as `xxx-1`, `xxx-2`, without overwriting.

### Parsing & sign-in
- **Share-link parsing**: share links (with access code) for the four drives; the drive is detected from the domain automatically.
- **QR-code recognition**: when a share page only shows a QR code, scan it (Ctrl+V / pick file / drag in).
- **QR sign-in**: the WebView2 channel handles QR sign-in and account-information retrieval.
- **Four-drive concurrent login-state check / re-login prompt**.

### Supported drives

| Drive | No-transfer | Status |
|---|---|---|
| Quark Drive | Yes | Online |
| UC Drive | Yes | Online |
| Aliyun Drive | No | Online |
| Xunlei Drive | No | Online |

**How to use**: on the main window, paste a share link and click Parse; for BitTorrent, open the **Magnet / Torrent** window from the download page.

---

## Requirements
- Windows 10 1903 (build 18362)+ / Windows 11, **64-bit**
- .NET Framework 4.8 (usually preinstalled on Win10 1809+)
- WebView2 Runtime for embedded browser sign-in (bundled with Win11; often present on Win10; a manual Cookie paste channel still works when missing)

## Build & Run
```powershell
# requires the .NET SDK (6.0+ is fine; the repo targets net48)
dotnet build src/Chitu/Chitu.csproj -c Release
# output:
# src/Chitu/bin/Release/net48/Chitu-download.exe
```
You can also download the packaged `xiazaikuai-win-x64.zip` from the Releases page, unzip it and double-click `Chitu-download.exe`.

The assembly/process name is `Chitu-download` (kept for single-instance compatibility);
the product name shown in the window title and file properties is **Chitu Download**.

## Project layout
```
src/                    # source (.NET Framework 4.8 / WPF)
  Chitu/                # main app (UI, torrent window, theme resources)
  Chitu.Application/    # application layer (update check, etc.)
  Chitu.Core/           # core
  Chitu.DownloadEngine/ # download engine (multi-connection / resume / rate-limit)
  Chitu.Providers/      # per-drive providers
docs/                   # documentation
```

---

## Third-party libraries
- [MonoTorrent](https://github.com/alanmcgovern/monotorrent) — BitTorrent engine (MIT).
- [Microsoft.Web.WebView2](https://learn.microsoft.com/microsoft-edge/webview2/) — sign-in channel.
- See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for the full list and licenses.

## License
Released under the **GNU Affero General Public License v3.0** — see [LICENSE](LICENSE).

---

<p align="center"><em>Chitu Downloader — Fast as the Red Hare.</em></p>
