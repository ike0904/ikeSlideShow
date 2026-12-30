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

    /// <summary>
    /// フォルダ内の写真・動画を名前順(エクスプローラーと同じ、数字は数として比べる)で返す。
    /// recursive なら、各フォルダでまずそのフォルダの写真・動画を名前順に、そのあとサブフォルダを名前順に 1 つずつ
    /// (中身をまとめて)並べる(v0.2.5〜。v0.2.4 まではフルパスの名前順で、ファイルとサブフォルダが混ざっていた)
    /// </summary>
    public static List<MediaItem> Scan(string folder, bool recursive)
    {
        var list = new List<MediaItem>();
        ScanFolder(folder, recursive, list);
        return list;
    }

    // 隠し・システムのファイルとフォルダは飛ばす(EnumerationOptions の既定)。読めないものも飛ばす
    private static readonly EnumerationOptions Options = new() { IgnoreInaccessible = true };

    private static void ScanFolder(string folder, bool recursive, List<MediaItem> list)
    {
        List<string> files;
        try { files = Directory.EnumerateFiles(folder, "*", Options).ToList(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        files.Sort((a, b) => StrCmpLogicalW(System.IO.Path.GetFileName(a), System.IO.Path.GetFileName(b)));
        foreach (var file in files)
        {
            var ext = System.IO.Path.GetExtension(file);
            if (ImageExt.Contains(ext)) list.Add(new MediaItem(file, false));
            else if (VideoExt.Contains(ext)) list.Add(new MediaItem(file, true));
        }
        if (!recursive) return;

        List<string> dirs;
        try { dirs = Directory.EnumerateDirectories(folder, "*", Options).ToList(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        dirs.Sort((a, b) => StrCmpLogicalW(System.IO.Path.GetFileName(a), System.IO.Path.GetFileName(b)));
        foreach (var dir in dirs)
        {
            // ジャンクション・シンボリックリンクはたどらない(同じフォルダを何度も読む・抜けられなくなるのを防ぐ)
            try { if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            ScanFolder(dir, true, list);
        }
    }
}
