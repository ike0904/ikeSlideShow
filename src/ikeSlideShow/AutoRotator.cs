using System.Collections.Concurrent;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace IkeSlideShow;

/// <summary>自動回転で使う判定方法</summary>
[Flags]
public enum RotateMode
{
    None = 0,
    /// <summary>顔の向きで判定する</summary>
    Faces = 1,
    /// <summary>顔が無い写真は文字の向きで判定する</summary>
    Text = 2,
    /// <summary>顔・文字で判定できない写真は AI モデルで判定する(横倒しのみ)。顔による回転の確認にも使う</summary>
    Ai = 4,
}

/// <summary>
/// Windows 標準の AI 顔検出で、横倒し・逆さまの写真を見つける。
/// EXIF で向きを直した後の画像を 0/90/180/270° 回転させて調べ、
/// そのままでは顔が無く、他の向きでだけ顔が見つかる場合に回転させる。
/// どの向きにも顔が無い写真は、指定があれば文字の向き(TextOrienter)、さらに AI モデル(OrientationModel)で判定する
/// </summary>
public static class AutoRotator
{
    private static readonly ConcurrentDictionary<(string, RotateMode), int> Results = new();

    /// <summary>追加で時計回りに回す角度(0/90/180/270)。判定できなければ 0</summary>
    public static int DetectRotation(string path, byte[] data, Matrix? exifMatrix, int rawW, int rawH, RotateMode mode)
    {
        if (mode == RotateMode.None) return 0;
        var key = (path.ToLowerInvariant(), mode);
        if (Results.TryGetValue(key, out int cached)) return cached;
        int result = 0;
        try
        {
            result = Detect(data, exifMatrix, rawW, rawH, mode);
            if (result != 0) AppLog.Write($"Auto-rotate {result} deg: {path}");
        }
        catch (Exception ex)
        {
            AppLog.Write($"Auto-rotate failed: {path} ({ex.Message})");
        }
        Results[key] = result;
        return result;
    }

    private static int Detect(byte[] data, Matrix? exifMatrix, int rawW, int rawH, RotateMode mode)
    {
        // 検出用の小さな画像を作る(EXIF の向きは適用済み)。文字の判定には大きめの画像が要る
        int longSide = mode.HasFlag(RotateMode.Text) ? TextOrienter.DetectLongSide : FaceFinder.DetectLongSide;
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.StreamSource = new MemoryStream(data);
        bi.CacheOption = BitmapCacheOption.OnLoad;
        if (rawW >= rawH) bi.DecodePixelWidth = Math.Min(rawW, longSide);
        else bi.DecodePixelHeight = Math.Min(rawH, longSide);
        bi.EndInit();
        bi.Freeze();

        BitmapSource src = bi;
        if (exifMatrix.HasValue) src = new TransformedBitmap(bi, new MatrixTransform(exifMatrix.Value));
        if (!mode.HasFlag(RotateMode.Faces)) return DetectWithoutFaces(src, mode);

        var (pixels, w, h) = FaceFinder.ToGray(src);
        var detector = FaceFinder.CreateDetector(w, h);

        var counts = new int[4];
        for (int r = 0; r < 4; r++)
        {
            var (buf, bw, bh) = Rotate(pixels, w, h, r);
            counts[r] = FaceFinder.Detect(detector, buf, bw, bh).Count;
            if (r == 0 && counts[0] > 0) return 0;   // そのままで顔があれば正しい向き
        }

        // どの向きにも顔が無ければ、文字の向き・AI モデルで判定する
        if (counts.All(c => c == 0)) return DetectWithoutFaces(src, mode);

        int best = 0;
        for (int r = 1; r < 4; r++)
            if (counts[r] > counts[best]) best = r;
        // 複数の向きで同数なら判断しない
        if (best == 0 || Enumerable.Range(1, 3).Count(r => counts[r] == counts[best]) > 1) return 0;

        // 顔検出は絵や写真の中の顔(お札の肖像など)にも反応するので、AI モデルが自信をもって
        // 「そのままで正しい」と判定した場合は回さない
        if (mode.HasFlag(RotateMode.Ai) && OrientationModel.Predict(src) is { angle: 0 } ai && ai.probability >= OrientationModel.MinProbability)
            return 0;
        return best * 90;
    }

    /// <summary>顔が無い写真: 文字の向き → AI モデル(横倒しのみ)の順に判定する</summary>
    private static int DetectWithoutFaces(BitmapSource src, RotateMode mode)
    {
        if (mode.HasFlag(RotateMode.Text))
        {
            var (angle, uprightChars) = TextOrienter.Detect(src);
            if (angle != 0) return angle;
            // 今の向きで文字が十分に読める(縦書きも含む)写真は、AI モデルでは回さない
            if (uprightChars >= TextOrienter.TextPhotoChars) return 0;
        }
        if (mode.HasFlag(RotateMode.Ai))
        {
            // 4方向に回した判定が一致したときだけ使う。逆さま(180°)は誤りが多い
            // (正しい向きの画面写真などを逆さまと判定する)ので使わない
            int aiAngle = OrientationModel.PredictConsistent(src);
            if (aiAngle is 90 or 270) return aiAngle;
        }
        return 0;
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
