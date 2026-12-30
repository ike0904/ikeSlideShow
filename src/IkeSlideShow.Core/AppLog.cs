namespace IkeSlideShow;

/// <summary>
/// ログ出力。既定では %APPDATA%\ikeSlideShow\log.txt に書く。
/// ほかのアプリに組み込むときは Sink を差し替えて、そのアプリのログに出す
/// </summary>
public static class AppLog
{
    private static readonly object Gate = new();

    public static string DataDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ikeSlideShow");

    /// <summary>null 以外ならファイルの代わりにここへ渡す</summary>
    public static Action<string>? Sink { get; set; }

    public static void Write(string message)
    {
        if (Sink is { } sink)
        {
            sink(message);
            return;
        }
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(DataDir);
                File.AppendAllText(Path.Combine(DataDir, "log.txt"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // ログ失敗は無視
        }
    }
}
