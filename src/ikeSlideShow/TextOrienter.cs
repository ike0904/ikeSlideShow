using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace IkeSlideShow;

/// <summary>
/// Windows 標準の文字認識(Windows.Media.Ocr)で、横倒しの文字だけの写真を見つける。
/// 0/90/270° に回して読み、横書きの行として読める文字が今の向きより明らかに多い向きを選ぶ。
/// 逆さま(180°)は判定が不確かなので扱わない
/// </summary>
public static class TextOrienter
{
    public const int DetectLongSide = 1600;

    /// <summary>この文字数より少なければ判定しない</summary>
    private const int MinChars = 30;

    /// <summary>この文字数以上が今の向きで読めれば、文字のある写真として扱う(AI モデルでは回さない)</summary>
    public const int TextPhotoChars = MinChars;

    /// <summary>
    /// 追加で時計回りに回す角度(0/90/270。判定できなければ 0)と、今の向きで読めた文字数(縦書きも含む)
    /// </summary>
    public static (int angle, int uprightChars) Detect(BitmapSource src)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine == null) return (0, 0);

        double k = Math.Min(1.0, (double)DetectLongSide / Math.Max(src.PixelWidth, src.PixelHeight));
        if (k < 1) src = new TransformedBitmap(src, new ScaleTransform(k, k));

        var s0 = Score(engine, src, 0);
        var s90 = Score(engine, src, 90);
        var s270 = Score(engine, src, 270);
        var (angle, best) = s90.horizontal >= s270.horizontal ? (90, s90) : (270, s270);

        // 横書きの行が十分に読め、今の向きより明らかに多いときだけ回す。
        // 総文字数も比べ、縦書きの文書を横に倒してしまうのを防ぐ
        if (best.horizontal < MinChars || best.horizontal < s0.horizontal * 3 || best.total < s0.total * 0.9)
            return (0, s0.total);
        return (angle, s0.total);
    }

    /// <summary>時計回りに angle 回した画像を読み、(全文字数, 横長の行の文字数) を返す</summary>
    private static (int total, int horizontal) Score(OcrEngine engine, BitmapSource src, int angle)
    {
        BitmapSource rotated = angle == 0 ? src : new TransformedBitmap(src, new RotateTransform(angle));
        var bgra = new FormatConvertedBitmap(rotated, PixelFormats.Bgra32, null, 0);
        int w = bgra.PixelWidth, h = bgra.PixelHeight;
        var pixels = new byte[w * h * 4];
        bgra.CopyPixels(pixels, w * 4, 0);

        using var sb = SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(), BitmapPixelFormat.Bgra8, w, h);
        var result = engine.RecognizeAsync(sb).AsTask().GetAwaiter().GetResult();

        int total = 0, horizontal = 0;
        foreach (var line in result.Lines)
        {
            double x0 = double.MaxValue, y0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue;
            foreach (var word in line.Words)
            {
                var b = word.BoundingRect;
                x0 = Math.Min(x0, b.X); y0 = Math.Min(y0, b.Y);
                x1 = Math.Max(x1, b.X + b.Width); y1 = Math.Max(y1, b.Y + b.Height);
            }
            int n = line.Words.Sum(word => word.Text.Count(char.IsLetterOrDigit));
            total += n;
            // 横倒しの横書きは縦書きとして読まれるので、横長の行だけを数える
            if (n >= 3 && x1 - x0 > (y1 - y0) * 2) horizontal += n;
        }
        return (total, horizontal);
    }
}
