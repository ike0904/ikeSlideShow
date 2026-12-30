using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace IkeSlideShow;

public sealed class LoadedImage
{
    public required BitmapSource Main { get; init; }
    public BitmapSource? Background { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    /// <summary>true: 画面いっぱいに表示(少し切り抜く) / false: 全体表示+ぼかし背景</summary>
    public bool Fill { get; init; }
    /// <summary>写っている顔すべてを囲む範囲(0..1 の比率)。顔が無ければ null</summary>
    public System.Windows.Rect? FaceArea { get; init; }
}

public static class ImageLoader
{
    /// <summary>この割合以下の切り抜きで済む写真は画面いっぱいに表示する</summary>
    private const double MaxCropForFill = 0.3;

    public static LoadedImage Load(string path, int screenW, int screenH, double maxZoom, RotateMode rotate)
    {
        byte[] data = File.ReadAllBytes(path);

        int rawW, rawH, orientation;
        using (var ms = new MemoryStream(data))
        {
            var decoder = BitmapDecoder.Create(ms, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var frame = decoder.Frames[0];
            rawW = frame.PixelWidth;
            rawH = frame.PixelHeight;
            orientation = ReadOrientation(frame);
        }

        // EXIF の向きは常に適用し、自動回転はその上に追加で回す
        var matrix = OrientationMatrix(orientation);
        int extra = AutoRotator.DetectRotation(path, data, matrix, rawW, rawH, rotate);
        if (extra != 0) matrix = Matrix.Multiply(matrix ?? Matrix.Identity, RotationMatrix(extra));

        bool swap = (orientation is >= 5 and <= 8) ^ (extra is 90 or 270);
        int ow = swap ? rawH : rawW, oh = swap ? rawW : rawH;
        double a = (double)ow / oh, screenAspect = (double)screenW / screenH;
        bool fill = 1 - Math.Min(a / screenAspect, screenAspect / a) <= MaxCropForFill;

        // 画面表示に必要な解像度までに縮小してデコード(メモリと描画負荷の削減)
        // 全体表示の写真も少しズームするので、どちらもズーム分の解像度を確保する
        double scale = (fill
            ? Math.Max((double)screenW / ow, (double)screenH / oh)
            : Math.Min((double)screenW / ow, (double)screenH / oh)) * maxZoom;
        scale = Math.Min(1.0, scale);

        var bi = new BitmapImage();
        bi.BeginInit();
        bi.StreamSource = new MemoryStream(data);
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.DecodePixelWidth = Math.Max(1, (int)Math.Ceiling(rawW * scale));
        bi.EndInit();
        bi.Freeze();

        BitmapSource src = bi;
        if (matrix.HasValue)
        {
            var tb = new TransformedBitmap(bi, new MatrixTransform(matrix.Value));
            tb.Freeze();
            src = tb;
        }

        // UIスレッドでのデコードを避けるため、ここでピクセルを確定させる
        var conv = new FormatConvertedBitmap(src, PixelFormats.Pbgra32, null, 0);
        int w = conv.PixelWidth, h = conv.PixelHeight, stride = w * 4;
        var pixels = new byte[stride * h];
        conv.CopyPixels(pixels, stride, 0);
        var main = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        main.Freeze();

        // 動きがあるときだけ、顔を中心に動かすための顔検出を行う
        System.Windows.Rect? faceArea = null;
        if (fill && maxZoom > 1)
        {
            try
            {
                faceArea = FaceFinder.FindFaceArea(main);
            }
            catch (Exception ex)
            {
                AppLog.Write($"Face detection failed: {path} ({ex.Message})");
            }
        }

        return new LoadedImage
        {
            Main = main,
            Background = fill ? null : MakeBlurredBackground(pixels, w, h),
            Width = w,
            Height = h,
            Fill = fill,
            FaceArea = faceArea,
        };
    }

    private static int ReadOrientation(BitmapFrame frame)
    {
        try
        {
            if (frame.Metadata is BitmapMetadata meta && meta.ContainsQuery("System.Photo.Orientation"))
            {
                var value = meta.GetQuery("System.Photo.Orientation");
                if (value != null) return Convert.ToInt32(value);
            }
        }
        catch
        {
            // PNG / WebP などメタデータ非対応の形式
        }
        return 1;
    }

    private static Matrix? OrientationMatrix(int orientation) => orientation switch
    {
        2 => new Matrix(-1, 0, 0, 1, 0, 0),   // 左右反転
        3 => new Matrix(-1, 0, 0, -1, 0, 0),  // 180°
        4 => new Matrix(1, 0, 0, -1, 0, 0),   // 上下反転
        5 => new Matrix(0, 1, 1, 0, 0, 0),    // 転置
        6 => new Matrix(0, 1, -1, 0, 0, 0),   // 時計回り90°
        7 => new Matrix(0, -1, -1, 0, 0, 0),  // 反転転置
        8 => new Matrix(0, -1, 1, 0, 0, 0),   // 反時計回り90°
        _ => null,
    };

    private static Matrix RotationMatrix(int degreesCw) => degreesCw switch
    {
        90 => new Matrix(0, 1, -1, 0, 0, 0),
        180 => new Matrix(-1, 0, 0, -1, 0, 0),
        270 => new Matrix(0, -1, 1, 0, 0, 0),
        _ => Matrix.Identity,
    };

    /// <summary>縮小+ボックスブラー×3で、ぼかした暗めの背景を作る</summary>
    private static BitmapSource MakeBlurredBackground(byte[] src, int w, int h)
    {
        const int LongSide = 80;
        double f = (double)LongSide / Math.Max(w, h);
        int tw = Math.Max(1, (int)Math.Round(w * f)), th = Math.Max(1, (int)Math.Round(h * f));

        var sum = new double[3][];
        for (int c = 0; c < 3; c++) sum[c] = new double[tw * th];
        var count = new int[tw * th];
        for (int y = 0; y < h; y++)
        {
            int row = Math.Min(th - 1, y * th / h) * tw;
            int si = y * w * 4;
            for (int x = 0; x < w; x++, si += 4)
            {
                int t = row + Math.Min(tw - 1, x * tw / w);
                sum[0][t] += src[si];
                sum[1][t] += src[si + 1];
                sum[2][t] += src[si + 2];
                count[t]++;
            }
        }
        for (int c = 0; c < 3; c++)
            for (int i = 0; i < count.Length; i++)
                sum[c][i] /= Math.Max(1, count[i]);

        var tmp = new double[tw * th];
        for (int pass = 0; pass < 3; pass++)
            for (int c = 0; c < 3; c++)
            {
                BoxBlur(sum[c], tmp, tw, th, 3, true);
                BoxBlur(tmp, sum[c], tw, th, 3, false);
            }

        const double Dim = 0.55;
        var outPx = new byte[tw * th * 4];
        for (int i = 0; i < tw * th; i++)
        {
            outPx[i * 4] = (byte)Math.Clamp(sum[0][i] * Dim, 0, 255);
            outPx[i * 4 + 1] = (byte)Math.Clamp(sum[1][i] * Dim, 0, 255);
            outPx[i * 4 + 2] = (byte)Math.Clamp(sum[2][i] * Dim, 0, 255);
            outPx[i * 4 + 3] = 255;
        }
        var bmp = BitmapSource.Create(tw, th, 96, 96, PixelFormats.Pbgra32, null, outPx, tw * 4);
        bmp.Freeze();
        return bmp;
    }

    private static void BoxBlur(double[] src, double[] dst, int w, int h, int r, bool horizontal)
    {
        int len = horizontal ? w : h, lines = horizontal ? h : w;
        for (int line = 0; line < lines; line++)
        {
            for (int i = 0; i < len; i++)
            {
                double acc = 0;
                for (int k = -r; k <= r; k++)
                {
                    int j = Math.Clamp(i + k, 0, len - 1);
                    acc += horizontal ? src[line * w + j] : src[j * w + line];
                }
                if (horizontal) dst[line * w + i] = acc / (2 * r + 1);
                else dst[i * w + line] = acc / (2 * r + 1);
            }
        }
    }
}

/// <summary>次の数枚だけを先読みしておくキャッシュ</summary>
public sealed class ImageCache
{
    private readonly Dictionary<string, Task<LoadedImage?>> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _gate = new(2);
    private readonly int _screenW, _screenH;
    private readonly double _maxZoom;
    private readonly RotateMode _rotate;

    public ImageCache(int screenW, int screenH, double maxZoom, RotateMode rotate)
    {
        _rotate = rotate;
        _screenW = screenW;
        _screenH = screenH;
        _maxZoom = maxZoom;
    }

    public Task<LoadedImage?> Get(string path)
    {
        if (!_map.TryGetValue(path, out var task))
        {
            task = Task.Run(async () =>
            {
                await _gate.WaitAsync();
                try
                {
                    return ImageLoader.Load(path, _screenW, _screenH, _maxZoom, _rotate);
                }
                catch (Exception ex)
                {
                    AppLog.Write($"Failed to load image: {path} ({ex.Message})");
                    return (LoadedImage?)null;
                }
                finally
                {
                    _gate.Release();
                }
            });
            _map[path] = task;
        }
        return task;
    }

    public void Retain(HashSet<string> keep)
    {
        foreach (var key in _map.Keys.Where(k => !keep.Contains(k)).ToList())
            _map.Remove(key);
    }

    public void Clear() => _map.Clear();
}
