using System.Collections.Concurrent;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;

namespace IkeSlideShow;

/// <summary>
/// Windows 標準の AI 顔検出で、横倒し・逆さまの写真を見つける。
/// EXIF で向きを直した後の画像を 0/90/180/270° 回転させて調べ、
/// そのままでは顔が無く、他の向きでだけ顔が見つかる場合に回転させる
/// </summary>
public static class AutoRotator
{
    private const int DetectLongSide = 800;

    private static readonly ConcurrentDictionary<string, int> Results = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>追加で時計回りに回す角度(0/90/180/270)。判定できなければ 0</summary>
    public static int DetectRotation(string path, byte[] data, Matrix? exifMatrix, int rawW, int rawH)
    {
        if (Results.TryGetValue(path, out int cached)) return cached;
        int result = 0;
        try
        {
            result = Detect(data, exifMatrix, rawW, rawH);
            if (result != 0) AppLog.Write($"Auto-rotate {result} deg: {path}");
        }
        catch (Exception ex)
        {
            AppLog.Write($"Auto-rotate failed: {path} ({ex.Message})");
        }
        Results[path] = result;
        return result;
    }

    private static int Detect(byte[] data, Matrix? exifMatrix, int rawW, int rawH)
    {
        // 検出用の小さなグレースケール画像を作る(EXIF の向きは適用済み)
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.StreamSource = new MemoryStream(data);
        bi.CacheOption = BitmapCacheOption.OnLoad;
        if (rawW >= rawH) bi.DecodePixelWidth = Math.Min(rawW, DetectLongSide);
        else bi.DecodePixelHeight = Math.Min(rawH, DetectLongSide);
        bi.EndInit();
        bi.Freeze();

        BitmapSource src = bi;
        if (exifMatrix.HasValue) src = new TransformedBitmap(bi, new MatrixTransform(exifMatrix.Value));
        var gray = new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0);
        int w = gray.PixelWidth, h = gray.PixelHeight;
        var pixels = new byte[w * h];
        gray.CopyPixels(pixels, w, 0);

        var detector = FaceDetector.CreateAsync().AsTask().GetAwaiter().GetResult();
        uint minFace = (uint)Math.Max(24, Math.Min(w, h) / 20);
        detector.MinDetectableFaceSize = new BitmapSize { Width = minFace, Height = minFace };

        var counts = new int[4];
        for (int r = 0; r < 4; r++)
        {
            var (buf, bw, bh) = Rotate(pixels, w, h, r);
            using var sb = SoftwareBitmap.CreateCopyFromBuffer(buf.AsBuffer(), BitmapPixelFormat.Gray8, bw, bh);
            counts[r] = detector.DetectFacesAsync(sb).AsTask().GetAwaiter().GetResult().Count;
            if (r == 0 && counts[0] > 0) return 0;   // そのままで顔があれば正しい向き
        }

        int best = 0;
        for (int r = 1; r < 4; r++)
            if (counts[r] > counts[best]) best = r;
        // 複数の向きで同数なら判断しない
        if (best == 0 || Enumerable.Range(1, 3).Count(r => counts[r] == counts[best]) > 1) return 0;
        return best * 90;
    }

    /// <summary>グレースケール画素を時計回りに r×90° 回転する</summary>
    private static (byte[] buf, int w, int h) Rotate(byte[] src, int w, int h, int r)
    {
        if (r == 0) return (src, w, h);
        int nw = r == 2 ? w : h, nh = r == 2 ? h : w;
        var dst = new byte[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int dx, dy;
                switch (r)
                {
                    case 1: dx = h - 1 - y; dy = x; break;           // 90°
                    case 2: dx = w - 1 - x; dy = h - 1 - y; break;   // 180°
                    default: dx = y; dy = w - 1 - x; break;          // 270°
                }
                dst[dy * nw + dx] = src[y * w + x];
            }
        return (dst, nw, nh);
    }
}
