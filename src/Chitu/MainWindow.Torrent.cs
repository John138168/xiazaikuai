// Chitu — 主窗口与「种子/磁力下载」的接线
using System.Windows;

namespace Chitu
{
    public partial class MainWindow
    {
        private void OnTorrentClick(object sender, RoutedEventArgs e)
        {
            var win = new TorrentWindow { Owner = this };
            win.Show();
        }
    }
}
