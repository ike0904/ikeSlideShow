using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;

namespace IkeSlideShow;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private int _scanVersion;

    public MainWindow()
    {
        // 表示の言語は XAML を読む前に決める（初回は Windows の表示言語に合わせる）
        _settings = AppSettings.Load();
        L.SetLanguage(_settings.Language is "ja" or "en" ? _settings.Language : L.DefaultLanguage);

        InitializeComponent();
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        Title = $"ikeSlideShow v{v?.Major}.{v?.Minor}.{v?.Build}";

        FolderBox.Text = _settings.Folder;
        SubfolderCheck.IsChecked = _settings.IncludeSubfolders;
        SetBoxValue(SecondsBox, true, Math.Clamp(_settings.DisplaySeconds, SecondsMin, SecondsMax));
        SetBoxValue(MotionBox, false, Math.Clamp(_settings.MotionStrength, 0, 10));
        OrderRadio.IsChecked = !_settings.Shuffle;
        ShuffleRadio.IsChecked = _settings.Shuffle;
        RepeatCheck.IsChecked = _settings.Repeat;
        SoundCheck.IsChecked = _settings.PlayVideoSound;
        AutoRotateCheck.IsChecked = _settings.AutoRotate;
        AutoRotateAiCheck.IsChecked = _settings.AutoRotateAi && OrientationModel.IsAvailable;
        UpdateAiStatus();
        UpdateAiEnabled();
        VideoFullRadio.IsChecked = _settings.VideoFullLength;
        VideoSecondsRadio.IsChecked = !_settings.VideoFullLength;

        RefreshMonitors();
        Activated += (_, _) => RefreshMonitors();
        Loaded += (_, _) => SetLightTitleBar(this);
        SubfolderCheck.Click += (_, _) => _ = UpdateCountAsync();
        Closing += (_, _) => SaveSettings();
        _ = UpdateCountAsync();
    }

    /// <summary>日本語 ⇔ English を切り替える。XAML の表示は DynamicResource で変わるので、コードで作った文字だけ作り直す</summary>
    private void LangButton_Click(object sender, RoutedEventArgs e)
    {
        L.SetLanguage(L.Language == "ja" ? "en" : "ja");
        _settings.Language = L.Language;
        _settings.Save();
        UpdateAiStatus();
        RefreshMonitors();
        CountText.Text = _countText();
    }

    private bool _downloading;

    private void UpdateAiStatus()
    {
        if (!_downloading)
            AiStatusText.Text = OrientationModel.IsAvailable ? "" : L.S("Str_AiNote");
        AiStatusText.Visibility = AiStatusText.Text == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    private void AutoRotateCheck_Changed(object sender, RoutedEventArgs e) => UpdateAiEnabled();

    /// <summary>AI モデルは自動回転がオンのときだけ選べる（ikePon と同じ）</summary>
    private void UpdateAiEnabled()
    {
        if (AutoRotateAiCheck == null || AiLabel == null || AiPanel == null) return;
        bool on = AutoRotateCheck.IsChecked == true;
        AutoRotateAiCheck.IsEnabled = on && !_downloading;
        AiLabel.Opacity = on ? 1.0 : 0.4;
        AiPanel.Opacity = on ? 1.0 : 0.4;
    }

    /// <summary>AI モデルを初めて使うときは確認してからダウンロードする。いいえ・失敗ならチェックを外す</summary>
    private async void AutoRotateAiCheck_Checked(object sender, RoutedEventArgs e)
    {
        if (OrientationModel.IsAvailable || _downloading) return;
        if (!ConfirmDialog.Show(this, L.S("Str_AiConfirm")))
        {
            AutoRotateAiCheck.IsChecked = false;
            return;
        }
        _downloading = true;
        StartButton.IsEnabled = false;
        UpdateAiEnabled();
        AiStatusText.Visibility = Visibility.Visible;
        var progress = new Progress<double>(p => AiStatusText.Text = L.F("Str_AiDownloading", p));
        try
        {
            await OrientationModel.DownloadAsync(progress, CancellationToken.None);
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to download orientation model: " + ex.Message);
            AutoRotateAiCheck.IsChecked = false;
            MessageBox.Show(this, L.S("Str_AiDownloadFailed"), "ikeSlideShow");
        }
        finally
        {
            _downloading = false;
            StartButton.IsEnabled = true;
            UpdateAiEnabled();
            UpdateAiStatus();
        }
    }

    private static string SameMonitorText => L.S("Str_MonitorSame");

    /// <summary>モニターの一覧を作り直す。1 台のときは選べないようにする（つなぎ直したときのため、開くたびに読む）</summary>
    private void RefreshMonitors()
    {
        var monitors = Monitors.GetAll();
        string selected = MonitorCombo.Items.Count == 0 ? _settings.Monitor
            : (MonitorCombo.SelectedItem as MonitorEntry)?.DeviceName ?? "";
        // 1 台のときは選んでいたモニターを設定に残しておく（つなぎ直したら元に戻る）
        if (!MonitorCombo.IsEnabled && MonitorCombo.Items.Count > 0) selected = _settings.Monitor;

        MonitorCombo.Items.Clear();
        MonitorCombo.Items.Add(SameMonitorText);
        foreach (var m in monitors) MonitorCombo.Items.Add(m);
        MonitorCombo.SelectedItem = monitors.FirstOrDefault(m => m.DeviceName == selected) ?? (object)SameMonitorText;

        bool multi = monitors.Count > 1;
        MonitorCombo.IsEnabled = multi;
        MonitorRow.Opacity = multi ? 1.0 : 0.4;
    }

    /// <summary>再生するモニター。null なら設定画面と同じモニター</summary>
    private MonitorEntry? SelectedMonitor => MonitorCombo.IsEnabled ? MonitorCombo.SelectedItem as MonitorEntry : null;

    private void SaveSettings()
    {
        CommitBox(SecondsBox);
        CommitBox(MotionBox);
        _settings.Folder = FolderBox.Text;
        _settings.IncludeSubfolders = SubfolderCheck.IsChecked == true;
        _settings.DisplaySeconds = GetBoxCurrentValue(SecondsBox, true);
        _settings.MotionStrength = (int)GetBoxCurrentValue(MotionBox, false);
        _settings.Shuffle = ShuffleRadio.IsChecked == true;
        _settings.Repeat = RepeatCheck.IsChecked == true;
        _settings.PlayVideoSound = SoundCheck.IsChecked == true;
        _settings.AutoRotate = AutoRotateCheck.IsChecked == true;
        _settings.AutoRotateAi = AutoRotateAiCheck.IsChecked == true;
        _settings.VideoFullLength = VideoFullRadio.IsChecked == true;
        if (MonitorCombo.IsEnabled)
            _settings.Monitor = (MonitorCombo.SelectedItem as MonitorEntry)?.DeviceName ?? "";
        _settings.Save();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = L.S("Str_SelectFolderTitle") };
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

    /// <summary>写真・動画の数の表示。言語を切り替えたときに作り直せるよう、文字ではなく作り方を持つ</summary>
    private Func<string> _countText = () => "";

    private void SetCountText(Func<string> text)
    {
        _countText = text;
        CountText.Text = text();
    }

    private async Task UpdateCountAsync()
    {
        int version = ++_scanVersion;
        if (!Directory.Exists(FolderBox.Text))
        {
            string key = string.IsNullOrEmpty(FolderBox.Text) ? "Str_CountSelect" : "Str_CountNotFound";
            SetCountText(() => L.S(key));
            return;
        }
        SetCountText(() => L.S("Str_CountSearching"));
        try
        {
            var items = await ScanAsync();
            if (version != _scanVersion || items == null) return;
            int videos = items.Count(i => i.IsVideo);
            int photos = items.Count - videos;
            SetCountText(() => L.F("Str_Count", photos, videos));
        }
        catch (Exception ex)
        {
            if (version == _scanVersion) SetCountText(() => L.S("Str_CountFailed"));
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
            MessageBox.Show(this, L.F("Str_ScanFailed", ex.Message), "ikeSlideShow");
            return;
        }
        if (items == null)
        {
            MessageBox.Show(this, L.S("Str_NoFolder"), "ikeSlideShow");
            return;
        }
        if (items.Count == 0)
        {
            MessageBox.Show(this, L.S("Str_NoItems"), "ikeSlideShow");
            return;
        }

        var show = new SlideShowWindow(_settings, items, SelectedMonitor) { Left = Left, Top = Top };
        show.Closed += (_, _) =>
        {
            Show();
            Activate();
        };
        Hide();
        show.Show();
    }

    // ──────────────────────────── 見た目（ikePon の詳細設定と同じ） ────────────────────────────

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;

    /// <summary>タイトルバーを白背景・黒文字にする（ikePon と同じ）</summary>
    internal static void SetLightTitleBar(Window window)
    {
        try
        {
            IntPtr hwnd = new WindowInteropHelper(window).EnsureHandle();
            int light = 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref light, sizeof(int));
            int captionColor = 0x00FFFFFF; // COLORREF: 0x00BBGGRR
            DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
            int textColor = 0x00000000;
            DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref textColor, sizeof(int));
        }
        catch { }
    }

    /// <summary>入力欄の外をクリックしたら入力を確定する</summary>
    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (Mouse.Captured is TextBox) Mouse.Capture(null);
        if (e.OriginalSource is TextBox tb) { tb.Focus(); return; }
        Keyboard.ClearFocus();
    }

    // ──────────────────────────── 数値ボックス（ikePon と同じ操作: 上下ドラッグ・ホイール、秒数は Shift で 5 刻み） ────────────────────────────

    private const double SecondsMin = 2.0;
    private const double SecondsMax = 60.0;

    private TextBox? _dragBox;
    private double _dragStartY;
    private double _dragStartVal;
    private bool _isDragging;

    private (double min, double max, bool isFloat) GetBoxParams(TextBox tb) =>
        tb == SecondsBox ? (SecondsMin, SecondsMax, true) : (0.0, 10.0, false);

    private static double GetBoxCurrentValue(TextBox tb, bool isFloat)
    {
        if (isFloat)
            return double.TryParse(tb.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double f) ? f : 0.0;
        return int.TryParse(tb.Text.Trim(), out int i) ? i : 0.0;
    }

    private static void SetBoxValue(TextBox tb, bool isFloat, double value) =>
        tb.Text = isFloat
            ? value.ToString("0.#", CultureInfo.InvariantCulture)
            : ((int)Math.Round(value)).ToString();

    private void CommitBox(TextBox tb)
    {
        var (min, max, isFloat) = GetBoxParams(tb);
        SetBoxValue(tb, isFloat, Math.Clamp(GetBoxCurrentValue(tb, isFloat), min, max));
    }

    private void NumericBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Return or Key.Enter)) return;
        if (sender is TextBox tb)
        {
            CommitBox(tb);
            // 入力欄の Enter は値を確定して開始ボタンへ（もう一度 Enter で開始）
            StartButton.Focus();
        }
        e.Handled = true;
    }

    private void NumericBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb) CommitBox(tb);
    }

    private void NumericBox_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBox tb || e.LeftButton != MouseButtonState.Pressed) return;
        var (_, _, isFloat) = GetBoxParams(tb);
        _dragBox = tb;
        _dragStartY = e.GetPosition(this).Y;
        _dragStartVal = GetBoxCurrentValue(tb, isFloat);
        _isDragging = false;
    }

    private void NumericBox_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragBox == null || sender is not TextBox tb || tb != _dragBox) return;
        if (e.LeftButton != MouseButtonState.Pressed) { _dragBox = null; return; }
        double deltaY = _dragStartY - e.GetPosition(this).Y; // 上へドラッグで増やす
        if (Math.Abs(deltaY) < 3) return;
        _isDragging = true;
        var (min, max, isFloat) = GetBoxParams(tb);
        bool shift = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
        double stepSize = isFloat && shift ? 5.0 : 1.0;
        SetBoxValue(tb, isFloat, Math.Clamp(_dragStartVal + (int)(deltaY / 5.0) * stepSize, min, max));
        e.Handled = true;
    }

    private void NumericBox_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging)
        {
            // 入力欄がマウスをつかんだままだと次のクリックが空振りするので離す
            Mouse.Capture(null);
            e.Handled = true;
        }
        _dragBox = null;
        _isDragging = false;
    }

    private void NumericBox_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not TextBox tb) return;
        var (min, max, isFloat) = GetBoxParams(tb);
        bool shift = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
        double stepSize = isFloat && shift ? 5.0 : 1.0;
        SetBoxValue(tb, isFloat, Math.Clamp(GetBoxCurrentValue(tb, isFloat) + (e.Delta > 0 ? stepSize : -stepSize), min, max));
        e.Handled = true;
    }
}
