using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace IkeSlideShow;

/// <summary>1枚分の表示レイヤー。クロスフェード用に2つを交互に使う</summary>
public sealed class SlideLayer
{
    public Grid Root { get; } = new() { Opacity = 0, ClipToBounds = true };
    public ScaleTransform BgScale { get; } = new();
    public ScaleTransform FgScale { get; } = new();
    public TranslateTransform FgMove { get; } = new();
    public MediaElement Video { get; } = new()
    {
        LoadedBehavior = MediaState.Manual,
        UnloadedBehavior = MediaState.Manual,
        Stretch = Stretch.Uniform,
        Volume = 1.0,
    };

    // Image + UniformToFill だと上寄せ配置になり拡大時に隙間が出るため、ブラシで中央合わせする
    private readonly Rectangle _bg = new() { RenderTransformOrigin = new Point(0.5, 0.5) };
    private readonly ImageBrush _bgBrush = new() { Stretch = Stretch.UniformToFill };
    private readonly Image _fg = new() { Stretch = Stretch.Fill, RenderTransformOrigin = new Point(0.5, 0.5) };
    private readonly Canvas _fgCanvas = new();
    private readonly Rectangle _videoBg = new() { Opacity = 0.45, RenderTransformOrigin = new Point(0.5, 0.5) };
    // 回転させた動画をぼかし背景にも同じ向きで映すため、入れ物ごとブラシにする
    private readonly Grid _videoHost = new();
    private readonly RotateTransform _videoRotate = new();
    private int _videoAngle;

    public SlideLayer()
    {
        _bg.Fill = _bgBrush;
        _bg.RenderTransform = BgScale;
        _fg.RenderTransform = new TransformGroup { Children = { FgScale, FgMove } };
        RenderOptions.SetBitmapScalingMode(_bg, BitmapScalingMode.Linear);
        RenderOptions.SetBitmapScalingMode(_fg, BitmapScalingMode.Linear);
        _fgCanvas.Children.Add(_fg);

        // 動画用のぼかし背景(動画そのものをぼかして敷く)
        Video.LayoutTransform = _videoRotate;
        _videoHost.Children.Add(Video);
        _videoBg.Fill = new VisualBrush(_videoHost) { Stretch = Stretch.UniformToFill };
        _videoBg.Effect = new BlurEffect { Radius = 50, RenderingBias = RenderingBias.Performance };
        _videoBg.RenderTransform = new ScaleTransform(1.15, 1.15);

        Root.Children.Add(_bg);
        Root.Children.Add(_videoBg);
        Root.Children.Add(_fgCanvas);
        Root.Children.Add(_videoHost);
        Clear();
    }

    public void ShowPhoto(LoadedImage img, double baseW, double baseH, double screenW, double screenH)
    {
        _fg.Source = img.Main;
        _fg.Width = baseW;
        _fg.Height = baseH;
        Canvas.SetLeft(_fg, (screenW - baseW) / 2);
        Canvas.SetTop(_fg, (screenH - baseH) / 2);
        _fgCanvas.Visibility = Visibility.Visible;

        _bgBrush.ImageSource = img.Background;
        _bg.Visibility = img.Background != null ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ShowVideo(string path, bool sound)
    {
        _videoAngle = VideoRotation.Read(path);
        _videoRotate.Angle = _videoAngle;
        Video.IsMuted = !sound;
        Video.Source = new Uri(path);
        Video.Visibility = Visibility.Visible;
        Video.Play();
    }

    /// <summary>画面と縦横比が違う動画(縦動画など)だけぼかし背景を出す</summary>
    public void ConfigureVideoBackground(double screenAspect)
    {
        if (Video.NaturalVideoWidth <= 0 || Video.NaturalVideoHeight <= 0) return;
        double aspect = (double)Video.NaturalVideoWidth / Video.NaturalVideoHeight;
        if (_videoAngle is 90 or 270) aspect = 1 / aspect;
        _videoBg.Visibility = Math.Abs(aspect / screenAspect - 1) > 0.03 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void Clear()
    {
        Root.Opacity = 0;
        _fg.Source = null;
        _bgBrush.ImageSource = null;
        _fgCanvas.Visibility = Visibility.Collapsed;
        _bg.Visibility = Visibility.Collapsed;
        _videoBg.Visibility = Visibility.Collapsed;
        if (Video.Source != null)
        {
            Video.Stop();
            Video.Close();
            Video.Source = null;
        }
        Video.Visibility = Visibility.Collapsed;
    }
}

public sealed class Slide
{
    public required int Pos { get; init; }
    public required MediaItem Item { get; init; }
    public required SlideLayer Layer { get; init; }
    public required double Fade { get; init; }
    public required double Requested { get; init; }
    public bool IsVideo => Item.IsVideo;

    /// <summary>フェードイン開始時刻(スライドショー時計)。動画は再生準備ができるまで NaN</summary>
    public double Start { get; set; } = double.NaN;
    public bool Started => !double.IsNaN(Start);
    public bool Ended { get; set; }

    // Ken Burns パラメータ
    public bool Fill;
    public bool HasFace;
    public double FaceX, FaceY;   // 顔範囲の中心(0..1 の比率)
    public double BaseW, BaseH;
    public double S0, S1, Fx0, Fy0, Fx1, Fy1, Bg0, Bg1;
    public double HoldEnd, MotionTotal;
}
