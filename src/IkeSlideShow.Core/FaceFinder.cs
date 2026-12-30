using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;

namespace IkeSlideShow;

/// <summary>Windows 標準の AI 顔検出(Windows.Media.FaceAnalysis)の薄いラッパー</summary>
public static class FaceFinder
{
    public const int DetectLongSide = 800;

    /// <summary>検出用に長辺 DetectLongSide 以下のグレースケール画素へ変換する</summary>
    public static (byte[] pixels, int w, int h) ToGray(BitmapSource src)
    {
        double f = Math.Min(1.0, (double)DetectLongSide / Math.Max(src.PixelWidth, src.PixelHeight));
        BitmapSource scaled = f < 1 ? new TransformedBitmap(src, new ScaleTransform(f, f)) : src;
        var gray = new FormatConvertedBitmap(scaled, PixelFormats.Gray8, null, 0);
        int w = gray.PixelWidth, h = gray.PixelHeight;
        var pixels = new byte[w * h];
        gray.CopyPixels(pixels, w, 0);
        return (pixels, w, h);
    }

    public static FaceDetector CreateDetector(int w, int h)
    {
        var detector = FaceDetector.CreateAsync().AsTask().GetAwaiter().GetResult();
        uint minFace = (uint)Math.Max(24, Math.Min(w, h) / 20);
        detector.MinDetectableFaceSize = new BitmapSize { Width = minFace, Height = minFace };
        return detector;
    }

    public static IList<DetectedFace> Detect(FaceDetector detector, byte[] gray, int w, int h)
    {
        using var sb = SoftwareBitmap.CreateCopyFromBuffer(gray.AsBuffer(), BitmapPixelFormat.Gray8, w, h);
        return detector.DetectFacesAsync(sb).AsTask().GetAwaiter().GetResult();
    }

    /// <summary>写っている顔すべてを囲む範囲を 0..1 の比率で返す。顔が無ければ null</summary>
    public static Rect? FindFaceArea(BitmapSource src)
    {
        var (gray, w, h) = ToGray(src);
        var faces = Detect(CreateDetector(w, h), gray, w, h);
        if (faces.Count == 0) return null;
        var area = Rect.Empty;
        foreach (var face in faces)
        {
            var b = face.FaceBox;
            area.Union(new Rect((double)b.X / w, (double)b.Y / h, (double)b.Width / w, (double)b.Height / h));
        }
        return area;
    }
}
