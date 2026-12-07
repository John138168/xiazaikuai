// Chitu — 种子 / 磁力下载窗口
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Chitu
{
    public partial class TorrentWindow : Window
    {
        private readonly DispatcherTimer _timer;

        public TorrentWindow()
        {
            InitializeComponent();

            TaskList.ItemsSource = TorrentService.Shared.Tasks;

            string dir = "";
            try
            {
                AppSettings s = SettingsStore.Load();
                dir = (s == null ? "" : (s.OutDir ?? "")).Trim();
            }
            catch
            {
                // 读取设置失败时用默认下载目录
            }
            if (dir.Length == 0)
            {
                dir = Path.Combine(Util.GetDownloadsFolder(), "赤兔下载");
            }
            DirBox.Text = dir;

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            _timer.Tick += (o, e) =>
            {
                foreach (TorrentTaskViewModel t in TorrentService.Shared.Tasks)
                {
                    t.Refresh();
                }
            };
            _timer.Start();

            Closed += (o, e) => _timer.Stop();
        }

        private string EnsureDir()
        {
            string dir = (DirBox.Text ?? "").Trim();
            if (dir.Length == 0)
            {
                StatusText.Text = "请先选择保存目录。";
                return null;
            }
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                StatusText.Text = "目录不可用：" + ex.Message;
                return null;
            }
            return dir;
        }

        private async void OnStartMagnetClick(object sender, RoutedEventArgs e)
        {
            string text = (MagnetBox.Text ?? "").Trim();
            if (!text.StartsWith("magnet:", StringComparison.OrdinalIgnoreCase))
            {
                StatusText.Text = "请粘贴以 magnet:?xt= 开头的磁力链接。";
                return;
            }
            string dir = EnsureDir();
            if (dir == null) return;
            try
            {
                StatusText.Text = "正在添加任务…";
                TorrentTaskViewModel vm = await TorrentService.Shared.AddMagnetAsync(text, dir);
                MagnetBox.Clear();
                StatusText.Text = SameTaskExists(vm, dir)
                    ? ("已作为新副本重新下载：" + vm.Title + "（保存到 " + vm.SaveDir + "）")
                    : ("已添加：" + vm.Title);
            }
            catch (Exception ex)
            {
                StatusText.Text = DescribeAddError(ex, "添加失败");
            }
        }

        private async void OnPickTorrentClick(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择种子文件",
                Filter = "种子文件 (*.torrent)|*.torrent|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                await AddTorrentFileAsync(dlg.FileName);
            }
        }

        private async System.Threading.Tasks.Task AddTorrentFileAsync(string path)
        {
            string dir = EnsureDir();
            if (dir == null) return;
            try
            {
                StatusText.Text = "正在读取种子…";
                TorrentTaskViewModel vm = await TorrentService.Shared.AddTorrentFileAsync(path, dir);
                StatusText.Text = SameTaskExists(vm, dir)
                    ? ("已作为新副本重新下载：" + vm.Title + "（保存到 " + vm.SaveDir + "）")
                    : ("已添加：" + vm.Title);
            }
            catch (Exception ex)
            {
                StatusText.Text = DescribeAddError(ex, "添加失败");
            }
        }

        private static bool SameTaskExists(TorrentTaskViewModel vm, string requestedDir)
        {
            if (vm == null) return false;
            string a = (vm.SaveDir ?? "").TrimEnd('\\');
            string b = (requestedDir ?? "").TrimEnd('\\');
            return !string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static string DescribeAddError(Exception ex, string prefix)
        {
            string m = ex == null ? "" : (ex.Message ?? "");
            if (m.IndexOf("already", StringComparison.OrdinalIgnoreCase) >= 0
                || m.IndexOf("exists", StringComparison.OrdinalIgnoreCase) >= 0
                || m.IndexOf("已有", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "该任务已在列表中，无需重复添加。";
            }
            if (ex is System.IO.IOException)
            {
                return "读取失败：文件可能被占用或损坏（" + m + "）。";
            }
            return prefix + "：" + m;
        }

        private void OnBrowseDir(object sender, RoutedEventArgs e)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                try
                {
                    string cur = (DirBox.Text ?? "").Trim();
                    if (cur.Length > 0) dlg.SelectedPath = cur;
                }
                catch
                {
                    // 目录不存在时忽略
                }
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    DirBox.Text = dlg.SelectedPath;
                }
            }
        }

        private void OnOpenDir(object sender, RoutedEventArgs e)
        {
            OpenPath((DirBox.Text ?? "").Trim());
        }

        private static void OpenPath(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return;
            try
            {
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
            }
            catch
            {
                // 打开失败静默
            }
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            bool ok = e.Data.GetDataPresent(DataFormats.FileDrop)
                      || e.Data.GetDataPresent(DataFormats.Text)
                      || e.Data.GetDataPresent("UniformResourceLocator")
                      || e.Data.GetDataPresent("FileGroupDescriptorW")
                      || e.Data.GetDataPresent("FileGroupDescriptor");
            e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private async void OnDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            try
            {
                // 1) 资源管理器 / 桌面拖来的真实文件
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null)
                    {
                        int added = 0;
                        int skipped = 0;
                        foreach (string f in files)
                        {
                            if (string.IsNullOrEmpty(f)) continue;
                            if (f.EndsWith(".torrent", StringComparison.OrdinalIgnoreCase))
                            {
                                await AddTorrentFileAsync(f);
                                added++;
                            }
                            else
                            {
                                skipped++;
                            }
                        }
                        if (skipped > 0 && added == 0)
                        {
                            StatusText.Text = "只支持 .torrent 种子文件或 magnet: 磁力链接（已忽略 " + skipped + " 个非种子文件）。";
                        }
                        return;
                    }
                }

                // 2) 从浏览器拖来的磁力链接（不同浏览器给 Text 或 UniformResourceLocator）
                string text = null;
                if (e.Data.GetDataPresent(DataFormats.Text))
                {
                    text = e.Data.GetData(DataFormats.Text) as string;
                }
                if (string.IsNullOrEmpty(text) && e.Data.GetDataPresent("UniformResourceLocator"))
                {
                    text = e.Data.GetData("UniformResourceLocator") as string;
                }
                if (!string.IsNullOrEmpty(text) && text.Trim().StartsWith("magnet:", StringComparison.OrdinalIgnoreCase))
                {
                    MagnetBox.Text = text.Trim();
                    StatusText.Text = "已捕获磁力链接，点「开始下载」即可。";
                    return;
                }

                // 3) 其它形式（如邮件/下载栏拖出的虚拟文件，拿不到真实路径）
                StatusText.Text = "无法识别的拖入内容：请拖入 .torrent 文件或 magnet: 磁力链接，也可用「选择种子文件」。";
            }
            catch (Exception ex)
            {
                StatusText.Text = "拖入处理失败：" + ex.Message;
            }
        }

        private async void OnTogglePause(object sender, RoutedEventArgs e)
        {
            var vm = (sender as FrameworkElement) == null ? null : ((FrameworkElement)sender).DataContext as TorrentTaskViewModel;
            if (vm == null) return;
            try
            {
                await TorrentService.Shared.TogglePauseAsync(vm);
                vm.Refresh();
            }
            catch (Exception ex)
            {
                StatusText.Text = "操作失败：" + ex.Message;
            }
        }

        private void OnOpenItemDir(object sender, RoutedEventArgs e)
        {
            var vm = (sender as FrameworkElement) == null ? null : ((FrameworkElement)sender).DataContext as TorrentTaskViewModel;
            if (vm != null) OpenPath(vm.SaveDir);
        }

        private async void OnRemoveItem(object sender, RoutedEventArgs e)
        {
            var vm = (sender as FrameworkElement) == null ? null : ((FrameworkElement)sender).DataContext as TorrentTaskViewModel;
            if (vm == null) return;
            try
            {
                await TorrentService.Shared.RemoveAsync(vm);
                StatusText.Text = "已移除任务（已下载的文件保留在保存目录）。";
            }
            catch (Exception ex)
            {
                StatusText.Text = "移除失败：" + ex.Message;
            }
        }
    }
}
