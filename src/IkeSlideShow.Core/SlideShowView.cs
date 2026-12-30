using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace IkeSlideShow;

/// <summary>
/// スライドショーの表示部品。独自の一時停止可能な時計で Ken Burns とクロスフェードを描画する。
/// 窓(全画面・キー操作・スリープ抑止)は使う側が持つ。Start で再生を始め、Stop で止める
/// </summary>
public sealed class SlideShowView : Grid
{
    private const double NavFade = 0.4;
    private const int PreloadAhead = 3;
    private const double VideoOpenTimeout = 10;
    /// <summary>写真の端を画面の外に残しておく幅(DIP)。端が画面内に入って線が見えるのを防ぐ</summary>
    private const double EdgeMargin = 2;

    private readonly SlideShowOptions _settings;
    private List<MediaItem> _items;
    // 再生順(周ごとに並べた写真・動画)。周ごとにフォルダを読み直すので、項目そのものを持つ
    private readonly List<MediaItem> _order = new();
    private readonly List<int> _lapStarts = new();   // 各周の始まりの位置
    private readonly Random _rnd = new();
    private readonly Stopwatch _clock = new();
    private readonly SlideLayer _layerA = new(), _layerB = new();
    private readonly TextBlock _pauseOsd, _infoOsd;

    private ImageCache? _cache;
    private double _screenW, _screenH, _normalFade, _k;
    private Slide? _current, _outgoing;
    private int _currentPos = -1;
    private int _startPos;
    private int? _pendingPos;
    private int _pendingDir = 1;
    private double _pendingFade;
    private bool _pendingShowInfo;
    private int _failStreak;
    private bool _paused, _finishing, _closing, _started, _stopped;
    private double _finishStart;

    private double Now => _clock.Elapsed.TotalSeconds;

    /// <summary>最後まで再生し終わった(繰り返しなし)ときに呼ばれる</summary>
    public event Action? Finished;

    public bool IsPaused => _paused;

    /// <summary>写真・動画の数(今の周)</summary>
    public int Count => _currentPos < 0 ? _items.Count : LapLength(_currentPos);

    /// <summary>今表示している番目(1〜Count。シャッフルならシャッフルした順番での番目)。まだ何も出ていなければ 0</summary>
    public int Position => _currentPos < 0 ? 0 : _currentPos - LapStart(_currentPos) + 1;

    /// <summary>
    /// 次の周に入るときに呼んで、写真・動画の一覧を取り直す(フォルダに追加・削除されたものを反映する)。
    /// null なら最初の一覧のまま。空の一覧が返ったときも前の一覧のまま
    /// </summary>
    public Func<List<MediaItem>>? Rescan { get; set; }

    /// <summary>
    /// true なら、周の最後の 1 枚の表示秒数が終わったところで次の周へ進まず、その 1 枚を出したまま LapEnded を呼ぶ
    /// (ikePon のパッドの「そのまま終了」「次のPICを再生」用。消すのは呼び出し側)。途中で false にすれば次の周へ進む
    /// </summary>
    public bool StopAtLapEnd { get; set; }

    /// <summary>StopAtLapEnd のとき、周の最後の 1 枚の表示秒数が終わったら 1 回呼ばれる</summary>
    public event Action? LapEnded;
    private bool _lapEndRaised;

    private int LapStart(int pos)
    {
        int start = 0;
        foreach (int s in _lapStarts)
        {
            if (s > pos) break;
            start = s;
        }
        return start;
    }

    private int LapLength(int pos)
    {
        int start = LapStart(pos);
        int i = _lapStarts.IndexOf(start);
        int end = i + 1 < _lapStarts.Count ? _lapStarts[i + 1] : _order.Count;
        return Math.Max(1, end - start);
    }

    /// <summary>表示する写真・動画が変わったときに呼ばれる(引数は Position)</summary>
    public event Action<int>? PositionChanged;

    public SlideShowView(SlideShowOptions settings, List<MediaItem> items)
    {
        _settings = settings;
        _items = items;
        ClipToBounds = true;
        Background = Brushes.Black;

        Children.Add(_layerA.Root);
        Children.Add(_layerB.Root);

        _pauseOsd = MakeOsd(HorizontalAlignment.Left, VerticalAlignment.Top);
        _pauseOsd.Text = "一時停止中 (スペースで再開)";
        _pauseOsd.Visibility = Visibility.Collapsed;
        _infoOsd = MakeOsd(HorizontalAlignment.Right, VerticalAlignment.Bottom);
        _infoOsd.Opacity = 0;
        Children.Add(_pauseOsd);
        Children.Add(_infoOsd);
        Panel.SetZIndex(_pauseOsd, 10);
        Panel.SetZIndex(_infoOsd, 10);

        foreach (var layer in new[] { _layerA, _layerB })
        {
            var l = layer;
            l.Video.MediaOpened += (_, _) => OnVideoOpened(l);
            l.Video.MediaEnded += (_, _) => OnVideoEnded(l);
            l.Video.MediaFailed += (_, e) => OnVideoFailed(l, e.ErrorException);
        }

        // 表示サイズが変わったら次の写真から合わせる(組み込み先の窓の大きさが変わる場合)
        SizeChanged += (_, _) =>
        {
            if (ActualWidth > 0 && ActualHeight > 0)
            {
                _screenW = ActualWidth;
                _screenH = ActualHeight;
            }
        };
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

    /// <summary>再生を始める。まだ表示されていなければ、表示されてから始める</summary>
    public void Start()
    {
        if (_started || _stopped) return;
        if (!IsLoaded || ActualWidth <= 0 || ActualHeight <= 0)
        {
            void OnReady(object? sender, EventArgs e)
            {
                if (!IsLoaded || ActualWidth <= 0 || ActualHeight <= 0) return;
                Loaded -= OnReady;
                SizeChanged -= OnReady;
                Start();
            }
            Loaded += OnReady;
            SizeChanged += OnReady;
            return;
        }
        if (_items.Count == 0) return;
        _started = true;
        _screenW = ActualWidth;
        _screenH = ActualHeight;
        var dpi = VisualTreeHelper.GetDpi(this);

        _k = Math.Clamp(_settings.MotionStrength, 0, 10) * 0.025;
        _normalFade = Math.Min(1.5, _settings.DisplaySeconds * 0.4);
        _cache = new ImageCache((int)Math.Round(_screenW * dpi.DpiScaleX), (int)Math.Round(_screenH * dpi.DpiScaleY), 1 + _k, _settings.RotateMode);

        AppendPermutation();
        SchedulePreload(_startPos);

        if (!_paused) _clock.Start();
        RequestGoTo(_startPos, +1, _normalFade, false);
        CompositionTarget.Rendering += OnRendering;
    }

    /// <summary>再生を止めて、動画・読み込み中の写真を片付ける。止めたあとは再開できない</summary>
    public void Stop()
    {
        if (_stopped) return;
        _stopped = true;
        _closing = true;
        CompositionTarget.Rendering -= OnRendering;
        _clock.Stop();
        _layerA.Clear();
        _layerB.Clear();
        _cache?.Clear();
    }

    // ---- 再生順 ----

    private void AppendPermutation()
    {
        if (_order.Count > 0 && Rescan != null)
        {
            try
            {
                var fresh = Rescan();
                if (fresh.Count > 0)
                {
                    if (fresh.Count != _items.Count) AppLog.Write($"Slideshow items changed: {_items.Count} -> {fresh.Count}");
                    _items = fresh;
                }
            }
            catch (Exception ex)
            {
                AppLog.Write("Slideshow rescan failed: " + ex.Message);
            }
        }
        _lapStarts.Add(_order.Count);
        var perm = Enumerable.Range(0, _items.Count).ToList();
        if (_settings.Shuffle)
        {
            for (int i = perm.Count - 1; i > 0; i--)
            {
                int j = _rnd.Next(i + 1);
                (perm[i], perm[j]) = (perm[j], perm[i]);
            }
            // 周回の継ぎ目で同じ写真が連続しないようにする
            if (_order.Count > 0 && perm.Count > 1 && _items[perm[0]] == _order[^1])
                (perm[0], perm[^1]) = (perm[^1], perm[0]);
        }
        _order.AddRange(perm.Select(i => _items[i]));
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
            var item = _order[p];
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

    private void AdvanceAuto()
    {
        if (StopAtLapEnd && _currentPos >= 0 && Position >= Count)
        {
            if (!_lapEndRaised)
            {
                _lapEndRaised = true;
                LapEnded?.Invoke();
            }
            return;
        }
        RequestGoTo(_currentPos + 1, +1, _normalFade, false);
    }

    /// <summary>前(-1)・次(+1)へ移る</summary>
    public void Navigate(int dir)
    {
        if (_finishing) return;
        int target = (_pendingPos ?? _currentPos) + dir;
        if (target < 0)
        {
            if (!_settings.Repeat) return;
            target = LapLength(0) - 1;   // 最初の周の最後
        }
        _failStreak = 0;
        RequestGoTo(target, dir, NavFade, true);
    }

    private void TryBeginPending(int pos, double now)
    {
        var item = _order[pos];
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
        if (next < 0) next = _settings.Repeat ? LapLength(0) - 1 : 0;
        RequestGoTo(next, dir, _pendingFade > 0 ? _pendingFade : _normalFade, _pendingShowInfo);
    }

    private void BeginSlide(int pos, MediaItem item, LoadedImage? img, double now)
    {
        _lapEndRaised = false;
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
        // 周の最後の 1 枚を出したら、先読みのために作ってあった次の周以降を捨てて作り直す
        // (次の周を最新のフォルダの中身で始めるため。作り直しは下の SchedulePreload で行われる)
        int nextLap = _lapStarts.IndexOf(pos + 1);
        if (Rescan != null && nextLap > 0)
        {
            _order.RemoveRange(pos + 1, _order.Count - pos - 1);
            _lapStarts.RemoveRange(nextLap, _lapStarts.Count - nextLap);
        }
        PositionChanged?.Invoke(Position);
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
        Dispatcher.BeginInvoke(() =>
        {
            Stop();
            Finished?.Invoke();
        });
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

    /// <summary>
    /// 今の周回の index 番目(1〜Count)へ移る。シャッフルなら、シャッフルした順番での番目
    /// </summary>
    public void JumpTo(int index)
    {
        if (_finishing || _stopped || _items.Count == 0) return;
        index = Math.Clamp(index, 1, Count);
        if (!_started)
        {
            _startPos = index - 1;
            return;
        }
        int cycleStart = LapStart(Math.Max(0, _pendingPos ?? _currentPos));
        _failStreak = 0;
        RequestGoTo(cycleStart + index - 1, +1, NavFade, true);
    }

    public void Pause()
    {
        if (!_paused) TogglePause();
    }

    public void Resume()
    {
        if (_paused) TogglePause();
    }

    /// <summary>一時停止・再開を切り替える(始まる前に呼べば、一時停止したまま始まる)</summary>
    public void TogglePause()
    {
        if (_finishing || _stopped) return;
        if (!_started)
        {
            _paused = !_paused;
            return;
        }
        _paused = !_paused;
        foreach (var s in new[] { _current, _outgoing })
        {
            if (s is not { IsVideo: true, Started: true } || s.Ended) continue;
            if (_paused) s.Layer.Video.Pause();
            else s.Layer.Video.Play();
        }
        if (_paused) _clock.Stop();
        else _clock.Start();
        _pauseOsd.Visibility = _paused && _settings.ShowOsd ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowInfo(int pos, MediaItem item)
    {
        if (!_settings.ShowOsd) return;
        _infoOsd.Text = $"{pos - LapStart(pos) + 1} / {LapLength(pos)}   {System.IO.Path.GetFileName(item.Path)}";
        var anim = new DoubleAnimationUsingKeyFrames();
        anim.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        anim.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.5))));
        anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.3))));
        _infoOsd.BeginAnimation(OpacityProperty, anim);
    }
}
