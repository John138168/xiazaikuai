// Chitu — 种子 / 磁力（BitTorrent）下载服务
// 通过 MonoTorrent 提供磁力链接与 .torrent 文件的下载能力。
// 与网盘直链下载引擎完全独立，互不影响。
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using MonoTorrent;
using MonoTorrent.Client;

namespace Chitu
{
    /// <summary>
    /// 单个种子任务的视图模型。属性全部为只读，由窗口用定时器调用 <see cref="Refresh"/> 统一刷新。
    /// </summary>
    public sealed class TorrentTaskViewModel : INotifyPropertyChanged
    {
        private readonly string _fallbackTitle;

        public TorrentTaskViewModel(TorrentManager manager, string saveDir, string fallbackTitle)
        {
            Manager = manager;
            SaveDir = saveDir;
            _fallbackTitle = fallbackTitle ?? "";
        }

        public TorrentManager Manager { get; }
        public string SaveDir { get; }
        /// <summary>该任务的 BT infoHash（十六进制），用于判重与“重名重下”。</summary>
        public string InfoHash { get; internal set; }

        public string Title
        {
            get
            {
                string n = Manager == null ? null : (Manager.Torrent == null ? null : Manager.Torrent.Name);
                return string.IsNullOrEmpty(n) ? _fallbackTitle : n;
            }
        }

        public string SizeText
        {
            get { return (Manager == null || Manager.Torrent == null) ? "—" : FormatSize(Manager.Torrent.Size); }
        }

        public double ProgressValue
        {
            get
            {
                if (Manager == null) return 0;
                double p = Manager.Progress;
                if (p < 0) p = 0;
                if (p > 100) p = 100;
                return p;
            }
        }

        public string ProgressText { get { return ProgressValue.ToString("0.0") + "%"; } }

        public string SpeedText
        {
            get { return FormatSpeed(Manager == null || Manager.Monitor == null ? 0 : Manager.Monitor.DownloadSpeed); }
        }

        public string PeersText
        {
            get { return (Manager == null || Manager.Peers == null ? 0 : Manager.Peers.Available) + " 个节点"; }
        }

        public string StateText { get { return Manager == null ? "" : DescribeState(Manager.State); } }

        public bool IsPaused { get { return Manager != null && Manager.State == TorrentState.Paused; } }

        private static string DescribeState(TorrentState s)
        {
            switch (s)
            {
                case TorrentState.Metadata: return "获取元数据";
                case TorrentState.Hashing: return "校验中";
                case TorrentState.Downloading: return "下载中";
                case TorrentState.Seeding: return "做种中";
                case TorrentState.Paused: return "已暂停";
                case TorrentState.Stopped: return "已停止";
                case TorrentState.Starting: return "启动中";
                case TorrentState.Stopping: return "停止中";
                case TorrentState.Error: return "错误";
                default: return s.ToString();
            }
        }

        internal static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            double v = bytes;
            string[] units = { "KB", "MB", "GB", "TB", "PB" };
            int i = -1;
            do { v /= 1024.0; i++; } while (v >= 1024.0 && i < units.Length - 1);
            return v.ToString(v >= 100 ? "0" : "0.0") + " " + units[i];
        }

        internal static string FormatSpeed(long bytesPerSecond)
        {
            if (bytesPerSecond <= 0) return "0 KB/s";
            return FormatSize(bytesPerSecond) + "/s";
        }

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>通知界面整行刷新（空属性名刷新全部绑定）。</summary>
        public void Refresh()
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(string.Empty));
        }
    }

    /// <summary>
    /// 全局单例。窗口关闭后引擎继续运行，已添加的任务不会中断；重新打开窗口仍可看到任务列表。
    /// </summary>
    public sealed class TorrentService
    {
        public static readonly TorrentService Shared = new TorrentService();

        private readonly object _gate = new object();
        private readonly System.Threading.SemaphoreSlim _opLock = new System.Threading.SemaphoreSlim(1, 1);
        private ClientEngine _engine;

        public ObservableCollection<TorrentTaskViewModel> Tasks { get; } = new ObservableCollection<TorrentTaskViewModel>();

        private async Task EnsureEngineAsync()
        {
            if (_engine != null) return;
            lock (_gate)
            {
                if (_engine == null)
                {
                    _engine = new ClientEngine(new EngineSettings());
                }
            }
            // DHT 让磁力链接能找到节点；创建失败不影响整体（仍可解析 .torrent）。
            try
            {
                if (_engine.DhtEngine != null)
                {
                    await _engine.DhtEngine.StartAsync();
                }
            }
            catch
            {
                // 忽略 DHT 启动失败
            }
        }

        public async Task<TorrentTaskViewModel> AddMagnetAsync(string magnetText, string saveDir)
        {
            await _opLock.WaitAsync();
            try
            {
                await EnsureEngineAsync();
                MagnetLink link = MagnetLink.Parse(magnetText.Trim());
                string ih = link.InfoHash.ToHex();
                string title = string.IsNullOrEmpty(link.Name) ? "磁力任务" : link.Name;
                string dir = await PrepareReAddAsync(ih, title, saveDir);
                TorrentManager manager = await _engine.AddAsync(link, dir);
                await manager.StartAsync();
                var vm = new TorrentTaskViewModel(manager, dir, title) { InfoHash = ih };
                lock (_gate) { Tasks.Add(vm); }
                return vm;
            }
            finally { _opLock.Release(); }
        }

        public async Task<TorrentTaskViewModel> AddTorrentFileAsync(string filePath, string saveDir)
        {
            await _opLock.WaitAsync();
            try
            {
                await EnsureEngineAsync();
                Torrent torrent = await Torrent.LoadAsync(filePath);
                string ih = torrent.InfoHash.ToHex();
                string dir = await PrepareReAddAsync(ih, torrent.Name, saveDir);
                TorrentManager manager = await _engine.AddAsync(torrent, dir);
                await manager.StartAsync();
                var vm = new TorrentTaskViewModel(manager, dir, torrent.Name) { InfoHash = ih };
                lock (_gate) { Tasks.Add(vm); }
                return vm;
            }
            finally { _opLock.Release(); }
        }

        /// <summary>
        /// 判重与“重名重下”：若同一 infoHash 已在列表中（或引擎里仍登记着），
        /// 先把旧登记从引擎移除（保留已下载文件），再把本次下载落到一个带 -1/-2… 后缀的新目录，
        /// 从而支持同一个种子重复下载成多份，而不是直接拒绝。
        /// </summary>
        private async Task<string> PrepareReAddAsync(string infoHash, string title, string saveDir)
        {
            List<TorrentTaskViewModel> dupes = new List<TorrentTaskViewModel>();
            foreach (TorrentTaskViewModel t in Tasks)
            {
                if (t != null && string.Equals(t.InfoHash, infoHash, StringComparison.OrdinalIgnoreCase))
                {
                    dupes.Add(t);
                }
            }
            if (dupes.Count == 0) return saveDir;

            foreach (TorrentTaskViewModel d in dupes)
            {
                try
                {
                    if (d.Manager != null)
                    {
                        try { await d.Manager.StopAsync(); } catch { }
                        await _engine.RemoveAsync(d.Manager, RemoveMode.KeepAllData);
                    }
                }
                catch
                {
                    // 移除旧登记失败也继续尝试重新添加
                }
                Tasks.Remove(d);
            }

            string safe = SafeFileName(title);
            if (string.IsNullOrEmpty(safe))
            {
                safe = infoHash.Length > 8 ? infoHash.Substring(0, 8) : infoHash;
            }
            int n = dupes.Count;
            string dir;
            do
            {
                dir = Path.Combine(saveDir, safe + "-" + n.ToString());
                n++;
            }
            while (Directory.Exists(dir));
            try { Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        private static string SafeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in invalid)
            {
                name = name.Replace(c, '_');
            }
            return name.Trim();
        }

        public async Task TogglePauseAsync(TorrentTaskViewModel vm)
        {
            if (vm == null || vm.Manager == null) return;
            if (vm.Manager.State == TorrentState.Paused)
            {
                await vm.Manager.StartAsync();
            }
            else
            {
                await vm.Manager.PauseAsync();
            }
        }

        public Task RemoveAsync(TorrentTaskViewModel vm)
        {
            if (vm == null) return Task.CompletedTask;
            // 先从界面列表移除，保证“点移除立刻消失”，不被引擎停止/注销的耗时卡住。
            try { Tasks.Remove(vm); } catch { }
            TorrentManager m = vm.Manager;
            if (m != null && _engine != null)
            {
                // 后台异步注销登记（带超时），避免卡住界面。
                var _ = CleanupEngineAsync(m);
            }
            return Task.CompletedTask;
        }

        private async Task CleanupEngineAsync(TorrentManager m)
        {
            try
            {
                await _opLock.WaitAsync();
                try
                {
                    try { await Task.WhenAny(m.StopAsync(), Task.Delay(4000)); } catch { }
                    try { await Task.WhenAny(_engine.RemoveAsync(m, RemoveMode.KeepAllData), Task.Delay(4000)); } catch { }
                }
                finally { _opLock.Release(); }
            }
            catch
            {
                // 后台清理失败不影响列表移除
            }
        }
    }
}
