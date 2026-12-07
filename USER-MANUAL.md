# Chitu Downloader — User Manual

> Chitu Download (project name **xiazaikuai**) is a Windows desktop downloader that unifies
> **cloud-drive** (Quark / UC / Aliyun / Xunlei) and **BitTorrent** (magnet / .torrent) downloading in one UI.

## 1. Requirements

- Windows 10 version 1903 (build 18362) or later / Windows 11, **64-bit**.
- .NET Framework 4.8 (preinstalled on most Windows 10/11 systems).
- WebView2 Runtime for embedded sign-in (usually present; a manual-cookie channel is available when it is missing).

## 2. Install and run

1. Download `xiazaikuai-win-x64.zip` from the **Releases** page.
2. Unzip it to any folder (green/portable — no installer).
3. Double-click `Chitu-download.exe`.
4. Optional: right-click the exe → *Send to → Desktop (create shortcut)* for a desktop shortcut.

Settings, accounts and history are stored in `Chitu.config.xml` next to the exe (portable). Keep that file when upgrading
to preserve your configuration.

## 3. Cloud-drive download

### 3.1 Sign in (only needed for your own-drive browsing / no-transfer)
- Open **Sign in** in the left sidebar and scan the QR code, or use the embedded WebView2 login page.
- Multiple accounts per drive are supported; switch them from the account list.

### 3.2 Download from a share link
1. Copy a share link (Quark / UC / Aliyun / Xunlei). If the link has an access code, keep it.
2. Paste it into the **Paste share link** box on the Download page and click **Parse**.
3. Pick the files you want and click **Download selected** (or **Download all**).
4. Choose a save folder if you want; otherwise the default folder is used.

- **Download without transfer**: right-click a file → *Download without transfer* to fetch it via a direct link
  without saving it to your own drive (only supported for Quark / UC; does not consume your drive quota).
- **QR-only share pages**: if a share page shows only a QR code, use the QR recognition entry (Ctrl+V / pick file / drag in).

## 4. BitTorrent (magnet / .torrent)

1. On the Download page, open the **Magnet / Torrent** window (button on the same row as *Share link / My drive*).
2. Paste a magnet link, or click **Choose .torrent file**, or simply **drag** a .torrent file / magnet text into the window.
3. Choose a save folder and click **Start download**.
4. Each task shows progress, speed, peer count and state; you can **Pause / Resume**, **Open folder**, or **Remove**.

Notes:
- A magnet link first needs to fetch metadata ("Fetching metadata"); on a slow or restricted network this may take a while
  before the download speed appears. A .torrent file already contains metadata and starts immediately.
- Downloading the **same** torrent again is arranged automatically as `name-1`, `name-2`, without overwriting.
- Closing the torrent window does not stop downloads; they continue in the background.

## 5. Performance settings

- **Performance mode**: Standard / Boost / Overdrive — controls the per-file connection cap (512 / 1024 / 3000).
- **Concurrent downloads**: how many files download at the same time.
- **Default download folder**: where files are saved.
- Cloud-drive connection budgets: Quark 512 / UC 256 / Aliyun 64 / Xunlei 16 (auto).

## 6. FAQ

**Q: Cloud-drive link download and BitTorrent download differ in speed — why?**
Cloud-drive direct links are HTTP client-server transfers (many Range connections can saturate your own bandwidth).
BitTorrent is peer-to-peer: speed depends on the number of seeders, their upload bandwidth and connectivity, so on the
same connection the two are naturally different.

**Q: A magnet link seems to do nothing.**
Make sure you pasted it into the **Magnet / Torrent** window (not the cloud-drive "parse share link" box). A magnet must
first fetch metadata before data starts; if the same torrent was already added (via a .torrent file) it is recognized as a
duplicate. Use **Remove** then add again, or check the task state "Fetching metadata".

**Q: Where are my settings stored?**
In `Chitu.config.xml` next to the exe (portable). Back it up before moving the folder.

## 7. License

Released under the **GNU Affero General Public License v3.0**. See [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
