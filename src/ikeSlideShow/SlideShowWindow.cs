using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace IkeSlideShow;

/// <summary>全画面スライドショー。独自の一時停止可能な時計で Ken Burns とクロスフェードを描画する</summary>
public sealed class SlideShowWindow : Window
{
    private const double NavFade = 0.4;
    private const int PreloadAhead = 3;
    private const double VideoOpenTimeout = 10;
    /// <summary>写真の端を画面の外に残しておく幅(DIP)。端が画面内に入って線が見えるのを防ぐ</summary>
    private const double EdgeMargin = 2;

    private readonly AppSettings _settings;
    private readonly List<MediaItem> _items;
    private readonly List<int> _order = new();
    private readonly Random _rnd = new();
    private readonly Stopwatch _clock = new();
    private readonly Grid _stage = new() { ClipToBounds = true, Background = Brushes.Black };
    private readonly SlideLayer _layerA = new(), _layerB = new();
    private readonly TextBlock _pauseOsd, _infoOsd;

    private ImageCache? _cache;
    private double _screenW, _screenH, _normalFade, _k;
    private Slide? _current, _outgoing;
    private int _currentPos = -1;
    private int? _pendingPos;
    private int _pendingDir = 1;
    private double _pendingFade;
    private bool _pendingShowInfo;
    private int _failStreak;
    private bool _paused, _finishing, _closing;
    private double _finishStart;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);
    private const uint EsContinuous = 0x80000000, EsSystemRequired = 0x1, EsDisplayRequired = 0x2;

    private double Now => _clock.Elapsed.TotalSeconds;

    public SlideShowWindow(AppSettings settings, List<MediaItem> items)
    {
        _settings = settings;
        _items = items;

        Title = "ikeSlideShow";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        WindowState = WindowState.Maximized;
        Topmost = true;
        Background = Brushes.Black;
        Cursor = Cursors.None;

        _stage.Children.Add(_layerA.Root);
        _stage.Children.Add(_layerB.Root);

        _pauseOsd = MakeOsd(HorizontalAlignment.Left, VerticalAlignment.Top);
        _pauseOsd.Text = "一時停止中 (スペースで再開)";
        _pauseOsd.Visibility = Visibility.Collapsed;
        _infoOsd = MakeOsd(HorizontalAlignment.Right, VerticalAlignment.Bottom);
        _infoOsd.Opacity = 0;
        _stage.Children.Add(_pauseOsd);
        _stage.Children.Add(_infoOsd);
        Panel.SetZIndex(_pauseOsd, 10);
        Panel.SetZIndex(_infoOsd, 10);
        Content = _stage;

        foreach (var layer in new[] { _layerA, _layerB })
        {
            var l = layer;
            l.Video.MediaOpened += (_, _) => OnVideoOpened(l);
            l.Video.MediaEnded += (_, _) => OnVideoEnded(l);
            l.Video.MediaFailed += (_, e) => OnVideoFailed(l, e.ErrorException);
        }

        Loaded += OnLoaded;
        KeyDown += OnKeyDown;
        Closed += OnClosed;
    }

    private static TextBlock MakeOsd(HorizontalAlignment h, VerticalAlignment v) => new()
    {
        HorizontalAlignment = h,
        VerticalAlignment = v,
        Margin = new Thickness(32),
        Foreground = Brushes.White,
        FontSize = 22,
        FontFamily = new FontFamily("Yu Gothic UI"),
        Effect = new DropShadowEffect { BlurRadius = 8, ShadowDepth = 0, Opacity = 0.9 },
    };

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _screenW = ActualWidth > 0 ? ActualWidth : SystemParameters.PrimaryScreenWidth;
        _screenH = ActualHeight > 0 ? ActualHeight : SystemParameters.PrimaryScreenHeight;
        var dpi = VisualTreeHelper.GetDpi(this);

        _k = Math.Clamp(_settings.MotionStrength, 0, 10) * 0.025;
        _normalFade = Math.Min(1.5, _settings.DisplaySeconds * 0.4);
        _cache = new ImageCache((int)Math.Round(_screenW * dpi.DpiScaleX), (int)Math.Round(_screenH * dpi.DpiScaleY), 1 + _k, RotateModeFromSettings());

        AppendPermutation();
        SchedulePreload(0);
        SetThreadExecutionState(EsContinuous | EsSystemRequired | EsDisplayRequired);

        _clock.Start();
        RequestGoTo(0, +1, _normalFade, false);
        CompositionTarget.Rendering += OnRendering;
        Activate();
        Focus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
        _clock.Stop();
        _layerA.Clear();
        _layerB.Clear();
        _cache?.Clear();
        SetThreadExecutionState(EsContinuous);
    }

    // ---- 再生順 ----

    private void AppendPermutation()
    {
        var perm = Enumerable.Range(0, _items.Count).ToList();
        if (_settings.Shuffle)
        {
            for (int i = perm.Count - 1; i > 0; i--)
            {
                int j = _rnd.Next(i + 1);
                (perm[i], perm[j]) = (perm[j], perm[i]);
            }
            // 周回の継ぎ目で同じ写真が連続しないようにする
            if (_order.Count > 0 && perm.Count > 1 && perm[0] == _order[^1])
                (perm[0], perm[^1]) = (perm[^1], perm[0]);
        }
        _order.AddRange(perm);
    }

    private bool EnsureOrder(int pos)
    {
        while (pos >= _order.Count)
        {
            if (!_settings.Repeat) return false;
            AppendPermutation();
        }
        return pos >= 0;
    }

    private void SchedulePreload(int pos)
    {
        if (_cache == null) return;
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int p = Math.Max(0, pos - 1); p <= pos + PreloadAhead; p++)
        {
            if (!EnsureOrder(p)) break;
            var item = _items[_order[p]];
            if (item.IsVideo) continue;
            keep.Add(item.Path);
            _cache.Get(item.Path);
        }
        _cache.Retain(keep);
    }

    // ---- 遷移 ----

    private void RequestGoTo(int pos, int dir, double fade, bool showInfo)
    {
        if (_finishing) return;
        if (!EnsureOrder(pos))
        {
            BeginFinish();
            return;
        }
        _pendingPos = pos;
        _pendingDir = dir;
        _pendingFade = fade;
        _pendingShowInfo = showInfo;
    }

    private void AdvanceAuto() => RequestGoTo(_currentPos + 1, +1, _normalFade, false);

    private void Navigate(int dir)
    {
        if (_finishing) return;
        int target = (_pendingPos ?? _currentPos) + dir;
        if (target < 0)
        {
            if (!_settings.Repeat) return;
            target = _items.Count - 1;
        }
        _failStreak = 0;
        RequestGoTo(target, dir, NavFade, true);
    }

    private void TryBeginPending(int pos, double now)
    {
        var item = _items[_order[pos]];
        LoadedImage? img = null;
        if (!item.IsVideo)
        {
            var task = _cache!.Get(item.Path);
            if (!task.IsCompleted) return;   // 読み込み待ち(今の写真は動き続ける)
            img = task.Result;
            if (img == null)
            {
                SkipFailed(pos, _pendingDir);
                return;
            }
        }
        _pendingPos = null;
        BeginSlide(pos, item, img, now);
    }

    private void SkipFailed(int pos, int dir)
    {
        _pendingPos = null;
        if (++_failStreak >= _items.Count)
        {
            BeginFinish();
            return;
        }
        int next = pos + dir;
        if (next < 0) next = _settings.Repeat ? _items.Count - 1 : 0;
        RequestGoTo(next, dir, _pendingFade > 0 ? _pendingFade : _normalFade, _pendingShowInfo);
    }

    private void BeginSlide(int pos, MediaItem item, LoadedImage? img, double now)
    {
        if (_current != null && !_current.Started)
        {
            // 準備中の動画は捨てて、表示中の outgoing をそのまま残す
            _current.Layer.Clear();
            _current = null;
        }
        else if (_current != null)
        {
            if (_outgoing != null) _outgoing.Layer.Clear();
            _outgoing = _current;
            _outgoing.Layer.Root.Opacity = 1;
        }

        var layer = _outgoing?.Layer == _layerA ? _layerB : _layerA;
        Panel.SetZIndex(layer.Root, 1);
        if (_outgoing != null) Panel.SetZIndex(_outgoing.Layer.Root, 0);

        var s = new Slide { Pos = pos, Item = item, Layer = layer, Fade = _pendingFade, Requested = now };
        layer.Clear();
        if (img != null)
        {
            SetupPhoto(s, img);
            s.Start = _paused ? now - s.Fade : now;
            _failStreak = 0;
            UpdateMotion(s, now - s.Start);
        }
        else
        {
            layer.ShowVideo(item.Path, _settings.PlayVideoSound);
        }

        _current = s;
        _currentPos = pos;
        SchedulePreload(pos);
        if (_pendingShowInfo) ShowInfo(pos, item);
    }

    private void BeginFinish()
    {
        if (_finishing) return;
        _finishing = true;
        _pendingPos = null;
        _finishStart = Now;
        if (_outgoing != null)
        {
            _outgoing.Layer.Clear();
            _outgoing = null;
        }
        if (_paused || _current == null || !_current.Started) SafeClose();
    }

    private void SafeClose()
    {
        if (_closing) return;
        _closing = true;
        Dispatcher.BeginInvoke(Close);
    }

    // ---- Ken Burns ----

    private void SetupPhoto(Slide s, LoadedImage img)
    {
        double w = _screenW, h = _screenH;
        s.Fill = img.Fill;
        // 画面に合わせる辺は EdgeMargin だけはみ出させ、写真の端が画面の端に来て線が見えるのを防ぐ
        double baseScale = s.Fill
            ? Math.Max((w + 2 * EdgeMargin) / img.Width, (h + 2 * EdgeMargin) / img.Height)
            : Math.Min((w + 2 * EdgeMargin) / img.Width, (h + 2 * EdgeMargin) / img.Height);
        s.BaseW = img.Width * baseScale;
        s.BaseH = img.Height * baseScale;

        // 顔がある写真は顔の位置を中心に小さく行き来し、無い写真は端から端まで動かす
        s.HasFace = s.Fill && img.FaceArea.HasValue;
        if (s.HasFace)
        {
            var face = img.FaceArea!.Value;
            s.FaceX = face.X + face.Width / 2;
            s.FaceY = face.Y + face.Height / 2;
        }

        // ズームは常に1以上(縮めると写真の端が画面内に入って線が見える)。
        // 全体表示の写真と顔がある写真は、アップになりすぎないよう控えめにする
        double lo = 1.0;
        double hi = 1.0 + _k * (s.Fill && !s.HasFace ? 1.0 : 0.4);
        bool zoomIn = _rnd.Next(2) == 0;
        s.S0 = zoomIn ? lo : hi;
        s.S1 = zoomIn ? hi : lo;

        double angle = _rnd.NextDouble() * Math.PI * 2;
        double Amp = s.HasFace ? 0.4 : 0.85;
        s.Fx0 = -Math.Cos(angle) * Amp;
        s.Fy0 = -Math.Sin(angle) * Amp;
        s.Fx1 = -s.Fx0;
        s.Fy1 = -s.Fy0;

        double bgLo = 1.08, bgHi = 1.08 + _k * 0.5;
        bool bgIn = _rnd.Next(2) == 0;
        s.Bg0 = bgIn ? bgLo : bgHi;
        s.Bg1 = bgIn ? bgHi : bgLo;

        s.HoldEnd = s.Fade + _settings.DisplaySeconds;
        s.MotionTotal = s.HoldEnd + _normalFade;   // 次の写真へのフェード中も動き続ける
        s.Layer.ShowPhoto(img, s.BaseW, s.BaseH, w, h);
    }

    private void UpdateMotion(Slide s, double t)
    {
        if (s.IsVideo) return;
        double p = s.MotionTotal > 0 ? Math.Clamp(t / s.MotionTotal, 0, 1) : 0;
        double scale = Lerp(s.S0, s.S1, p);
        double w = s.BaseW * scale, h = s.BaseH * scale;
        double ax = MoveRange(w, _screenW), ay = MoveRange(h, _screenH);
        s.Layer.FgScale.ScaleX = s.Layer.FgScale.ScaleY = scale;
        if (s.HasFace)
        {
            s.Layer.FgMove.X = FaceCentered(s.FaceX, w, ax, s.Fx0, s.Fx1, p) * ax;
            s.Layer.FgMove.Y = FaceCentered(s.FaceY, h, ay, s.Fy0, s.Fy1, p) * ay;
        }
        else
        {
            s.Layer.FgMove.X = Lerp(s.Fx0, s.Fx1, p) * ax;
            s.Layer.FgMove.Y = Lerp(s.Fy0, s.Fy1, p) * ay;
        }
        s.Layer.BgScale.ScaleX = s.Layer.BgScale.ScaleY = Lerp(s.Bg0, s.Bg1, p);
    }

    /// <summary>1辺あたりの移動できる幅(中央からの片側)</summary>
    private double MoveRange(double size, double screen)
    {
        // 画面からはみ出している辺は、はみ出している分(端の余白を残す)だけ動かせる
        if (size >= screen) return Math.Max(0, (size - screen) / 2 - EdgeMargin);
        // 画面より小さい辺(全体表示の写真の左右など)は、画面外に出ない範囲で少しだけ漂わせる
        return Math.Min((screen - size) / 2, screen * _k * 0.3);
    }

    /// <summary>
    /// 顔(比率 face)を画面中央に置く移動量を基準に、o0→o1 だけ行き来させる(移動可能範囲 ±1 に正規化)。
    /// 顔が端にあって中央まで寄せきれないときは、行き来の幅を保ったまま範囲内にずらす
    /// </summary>
    private static double FaceCentered(double face, double size, double range, double o0, double o1, double p)
    {
        if (range <= 0) return 0;
        double c = Math.Clamp(-(face - 0.5) * size / range, -1, 1);
        double v0 = c + o0, v1 = c + o1, shift = 0;
        if (Math.Max(v0, v1) > 1) shift = 1 - Math.Max(v0, v1);
        else if (Math.Min(v0, v1) < -1) shift = -1 - Math.Min(v0, v1);
        return Math.Clamp(Lerp(v0, v1, p) + shift, -1, 1);
    }

    private static double Lerp(double a, double b, double p) => a + (b - a) * p;

    private RotateMode RotateModeFromSettings() =>
        !_settings.AutoRotate ? RotateMode.None
        : RotateMode.Faces | RotateMode.Text | (_settings.AutoRotateAi && OrientationModel.IsAvailable ? RotateMode.Ai : RotateMode.None);

    // ---- フレーム更新 ----

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_closing) return;
        double now = Now;

        if (_pendingPos is int pending) TryBeginPending(pending, now);

        var cur = _current;
        if (cur != null)
        {
            if (!cur.Started)
            {
                if (now - cur.Requested > VideoOpenTimeout)
                    OnVideoFailed(cur.Layer, new TimeoutException("Video open timed out"));
            }
            else
            {
                double t = now - cur.Start;
                UpdateMotion(cur, t);
                if (!_finishing) cur.Layer.Root.Opacity = Math.Clamp(t / cur.Fade, 0, 1);
                if (t >= cur.Fade && _outgoing != null)
                {
                    _outgoing.Layer.Clear();
                    _outgoing = null;
                }
                if (_pendingPos == null && !_finishing)
                {
                    // 動画は「表示秒数だけ再生」の設定なら表示秒数で次へ。「最後まで再生」でも、
                    // 表示秒数より短く最後のコマで止めている動画は表示秒数で次へ(長い動画は終了イベントで次へ)
                    if (!cur.IsVideo && t >= cur.HoldEnd) AdvanceAuto();
                    else if (cur.IsVideo && (!_settings.VideoFullLength || cur.Ended) && t >= _settings.DisplaySeconds) AdvanceAuto();
                }
            }
        }

        if (_outgoing is { Started: true } og) UpdateMotion(og, now - og.Start);

        if (_finishing)
        {
            double f = Math.Clamp(1 - (now - _finishStart) / Math.Max(1.0, _normalFade), 0, 1);
            if (_current != null) _current.Layer.Root.Opacity = Math.Min(_current.Layer.Root.Opacity, f);
            if (f <= 0) SafeClose();
        }
    }

    // ---- 動画 ----

    private Slide? FindSlide(SlideLayer layer) =>
        _current?.Layer == layer ? _current : _outgoing?.Layer == layer ? _outgoing : null;

    private void OnVideoOpened(SlideLayer layer)
    {
        var s = _current;
        if (s == null || s.Layer != layer || !s.IsVideo || s.Started) return;
        double now = Now;
        s.Start = _paused ? now - s.Fade : now;
        if (_paused) layer.Video.Pause();
        _failStreak = 0;
        layer.ConfigureVideoBackground(_screenW / _screenH);
    }

    private void OnVideoEnded(SlideLayer layer)
    {
        var s = FindSlide(layer);
        if (s == null) return;
        s.Ended = true;
        if (s != _current || _pendingPos != null || _finishing) return;
        // 表示秒数より短い動画は、最後のコマのまま表示秒数まで止めておく(次へは OnRendering で進む)
        if (s.Started && Now - s.Start < _settings.DisplaySeconds)
        {
            layer.Video.Pause();
            return;
        }
        AdvanceAuto();
    }

    private void OnVideoFailed(SlideLayer layer, Exception? ex)
    {
        var s = _current;
        if (s == null || s.Layer != layer || !s.IsVideo) return;
        AppLog.Write($"Failed to play video: {s.Item.Path} ({ex?.Message})");
        if (!s.Started)
        {
            layer.Clear();
            _current = null;
        }
        if (_pendingPos == null) SkipFailed(s.Pos, +1);
    }

    // ---- 操作 ----

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space: TogglePause(); break;
            case Key.Right: Navigate(+1); break;
            case Key.Left: Navigate(-1); break;
            case Key.Escape: SafeClose(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void TogglePause()
    {
        if (_finishing) return;
        _paused = !_paused;
        foreach (var s in new[] { _current, _outgoing })
        {
            if (s is not { IsVideo: true, Started: true } || s.Ended) continue;
            if (_paused) s.Layer.Video.Pause();
            else s.Layer.Video.Play();
        }
        if (_paused) _clock.Stop();
        else _clock.Start();
        _pauseOsd.Visibility = _paused ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowInfo(int pos, MediaItem item)
    {
        _infoOsd.Text = $"{pos % _items.Count + 1} / {_items.Count}   {System.IO.Path.GetFileName(item.Path)}";
        var anim = new DoubleAnimationUsingKeyFrames();
        anim.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        anim.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.5))));
        anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.3))));
        _infoOsd.BeginAnimation(OpacityProperty, anim);
    }
}
