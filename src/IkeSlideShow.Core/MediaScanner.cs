using System.Runtime.InteropServices;

namespace IkeSlideShow;

public sealed record MediaItem(string Path, bool IsVideo);

public static class MediaScanner
{
    // HEIC/HEIF・AVIF・DNG は Windows の拡張機能(HEIF 画像拡張機能など)の WIC デコーダーで読む。
    // 拡張機能が無い PC では読み込みに失敗し、その写真は飛ばされる
    private static readonly HashSet<string> ImageExt = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".jfif", ".png", ".webp", ".heic", ".heif", ".hif", ".avif", ".dng", ".gif", ".bmp", ".tif", ".tiff" };

    private static readonly HashSet<string> VideoExt = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mov", ".m4v", ".wmv", ".avi", ".mkv", ".webm", ".3gp", ".3g2", ".mts", ".m2ts" };

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    private static extern int StrCmpLogicalW(string a, string b);

    /// <summary>フォルダ内の写真・動画をエクスプローラーと同じ名前順で返す</summary>
    public static List<MediaItem> Scan(string folder, bool recursive)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = recursive, IgnoreInaccessible = true };
        var list = new List<MediaItem>();
        foreach (var file in Directory.EnumerateFiles(folder, "*", options))
        {
            var ext = System.IO.Path.GetExtension(file);
            if (ImageExt.Contains(ext)) list.Add(new MediaItem(file, false));
            else if (VideoExt.Contains(ext)) list.Add(new MediaItem(file, true));
        }
        list.Sort((a, b) => StrCmpLogicalW(a.Path, b.Path));
        return list;
    }
}
