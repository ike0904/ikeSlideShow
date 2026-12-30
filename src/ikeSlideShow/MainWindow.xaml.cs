using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace IkeSlideShow;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private int _scanVersion;

    public MainWindow()
    {
        InitializeComponent();
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        Title = $"ikeSlideShow v{v?.Major}.{v?.Minor}.{v?.Build}";

        _settings = AppSettings.Load();
        FolderBox.Text = _settings.Folder;
        SubfolderCheck.IsChecked = _settings.IncludeSubfolders;
        SecondsSlider.Value = _settings.DisplaySeconds;
        MotionSlider.Value = _settings.MotionStrength;
        OrderRadio.IsChecked = !_settings.Shuffle;
        ShuffleRadio.IsChecked = _settings.Shuffle;
        RepeatCheck.IsChecked = _settings.Repeat;
        SoundCheck.IsChecked = _settings.PlayVideoSound;
        AutoRotateCheck.IsChecked = _settings.AutoRotate;
        AutoRotateAiCheck.IsChecked = _settings.AutoRotateAi && OrientationModel.IsAvailable;
        UpdateAiStatus();
        VideoFullRadio.IsChecked = _settings.VideoFullLength;
        VideoSecondsRadio.IsChecked = !_settings.VideoFullLength;
        UpdateLabels();

        SecondsSlider.ValueChanged += (_, _) => UpdateLabels();
        MotionSlider.ValueChanged += (_, _) => UpdateLabels();
        SubfolderCheck.Click += (_, _) => _ = UpdateCountAsync();
        Closing += (_, _) => SaveSettings();
        _ = UpdateCountAsync();
    }

    private bool _downloading;

    private void UpdateAiStatus()
    {
        if (!_downloading)
            AiStatusText.Text = OrientationModel.IsAvailable ? "" : "初回のみ約80MBをダウンロード";
    }

    /// <summary>AI モデルを初めて使うときはダウンロードする。失敗したらチェックを外す</summary>
    private async void AutoRotateAiCheck_Checked(object sender, RoutedEventArgs e)
    {
        if (OrientationModel.IsAvailable || _downloading) return;
        _downloading = true;
        StartButton.IsEnabled = false;
        AutoRotateAiCheck.IsEnabled = false;
        var progress = new Progress<double>(p => AiStatusText.Text = $"モデルをダウンロード中... {p:P0}");
        try
        {
            await OrientationModel.DownloadAsync(progress, CancellationToken.None);
            AppLog.Write("Orientation model downloaded");
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to download orientation model: " + ex.Message);
            AutoRotateAiCheck.IsChecked = false;
            MessageBox.Show(this, "AIモデルをダウンロードできませんでした。\nインターネットにつながっているか確認してください。", "ikeSlideShow");
        }
        finally
        {
            _downloading = false;
            StartButton.IsEnabled = true;
            AutoRotateAiCheck.ClearValue(IsEnabledProperty);
            AutoRotateAiCheck.SetBinding(IsEnabledProperty, new System.Windows.Data.Binding("IsChecked") { Source = AutoRotateCheck });
            UpdateAiStatus();
        }
    }

    private void UpdateLabels()
    {
        SecondsText.Text = $"{SecondsSlider.Value:0} 秒";
        MotionText.Text = MotionSlider.Value == 0 ? "なし" : $"{MotionSlider.Value:0}";
    }

    private void SaveSettings()
    {
        _settings.Folder = FolderBox.Text;
        _settings.IncludeSubfolders = SubfolderCheck.IsChecked == true;
        _settings.DisplaySeconds = SecondsSlider.Value;
        _settings.MotionStrength = (int)MotionSlider.Value;
        _settings.Shuffle = ShuffleRadio.IsChecked == true;
        _settings.Repeat = RepeatCheck.IsChecked == true;
        _settings.PlayVideoSound = SoundCheck.IsChecked == true;
        _settings.AutoRotate = AutoRotateCheck.IsChecked == true;
        _settings.AutoRotateAi = AutoRotateAiCheck.IsChecked == true;
        _settings.VideoFullLength = VideoFullRadio.IsChecked == true;
        _settings.Save();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "写真・動画のフォルダを選択" };
        if (Directory.Exists(FolderBox.Text)) dialog.InitialDirectory = FolderBox.Text;
        if (dialog.ShowDialog(this) != true) return;
        FolderBox.Text = dialog.FolderName;
        SaveSettings();
        _ = UpdateCountAsync();
    }

    /// <summary>ドロップされたフォルダ(ファイルならその親フォルダ)を返す</summary>
    private static string? GetDroppedFolder(DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return null;
        string path = paths[0];
        if (Directory.Exists(path)) return path;
        return File.Exists(path) ? System.IO.Path.GetDirectoryName(path) : null;
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = GetDroppedFolder(e) != null ? DragDropEffects.Link : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        var folder = GetDroppedFolder(e);
        if (folder == null) return;
        e.Handled = true;
        FolderBox.Text = folder;
        SaveSettings();
        _ = UpdateCountAsync();
    }

    private async Task<List<MediaItem>?> ScanAsync()
    {
        string folder = FolderBox.Text;
        bool recursive = SubfolderCheck.IsChecked == true;
        if (!Directory.Exists(folder)) return null;
        return await Task.Run(() => MediaScanner.Scan(folder, recursive));
    }

    private async Task UpdateCountAsync()
    {
        int version = ++_scanVersion;
        if (!Directory.Exists(FolderBox.Text))
        {
            CountText.Text = string.IsNullOrEmpty(FolderBox.Text) ? "フォルダを選択してください" : "フォルダが見つかりません";
            return;
        }
        CountText.Text = "検索中...";
        try
        {
            var items = await ScanAsync();
            if (version != _scanVersion || items == null) return;
            int videos = items.Count(i => i.IsVideo);
            CountText.Text = $"写真 {items.Count - videos} 枚 / 動画 {videos} 本";
        }
        catch (Exception ex)
        {
            if (version == _scanVersion) CountText.Text = "フォルダを読み込めませんでした";
            AppLog.Write("Scan failed: " + ex.Message);
        }
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        SaveSettings();
        List<MediaItem>? items;
        try
        {
            items = await ScanAsync();
        }
        catch (Exception ex)
        {
            AppLog.Write("Scan failed: " + ex.Message);
            MessageBox.Show(this, "フォルダを読み込めませんでした。\n" + ex.Message, "ikeSlideShow");
            return;
        }
        if (items == null)
        {
            MessageBox.Show(this, "写真・動画のフォルダを選択してください。", "ikeSlideShow");
            return;
        }
        if (items.Count == 0)
        {
            MessageBox.Show(this, "このフォルダには対応する写真・動画がありません。\n(jpg / heic / png / mp4 / mov など)", "ikeSlideShow");
            return;
        }

        var show = new SlideShowWindow(_settings, items) { Left = Left, Top = Top };
        show.Closed += (_, _) =>
        {
            Show();
            Activate();
        };
        Hide();
        show.Show();
    }
}
