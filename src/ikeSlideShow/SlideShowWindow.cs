using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace IkeSlideShow;

/// <summary>全画面のスライドショー窓。再生そのものは SlideShowView(IkeSlideShow.Core)が行う</summary>
public sealed class SlideShowWindow : Window
{
    private readonly SlideShowView _view;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);
    private const uint EsContinuous = 0x80000000, EsSystemRequired = 0x1, EsDisplayRequired = 0x2;

    public SlideShowWindow(AppSettings settings, List<MediaItem> items)
    {
        Title = "ikeSlideShow";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        WindowState = WindowState.Maximized;
        Topmost = true;
        Background = Brushes.Black;
        Cursor = Cursors.None;

        _view = new SlideShowView(settings.ToOptions(), items);
        // 1 周したらフォルダを読み直す（再生中に追加・削除した写真を次の周から反映）
        string folder = settings.Folder;
        bool sub = settings.IncludeSubfolders;
        _view.Rescan = () => MediaScanner.Scan(folder, sub);
        _view.Finished += Close;
        Content = _view;

        Loaded += OnLoaded;
        KeyDown += OnKeyDown;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetThreadExecutionState(EsContinuous | EsSystemRequired | EsDisplayRequired);
        _view.Start();
        Activate();
        Focus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _view.Stop();
        SetThreadExecutionState(EsContinuous);
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space: _view.TogglePause(); break;
            case Key.Right: _view.Navigate(+1); break;
            case Key.Left: _view.Navigate(-1); break;
            case Key.Escape: Close(); break;
            default: return;
        }
        e.Handled = true;
    }
}
