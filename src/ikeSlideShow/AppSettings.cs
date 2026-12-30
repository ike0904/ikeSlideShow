using System.Text.Json;

namespace IkeSlideShow;

/// <summary>前回のフォルダと設定を %APPDATA%\ikeSlideShow\settings.json に保存する</summary>
public sealed class AppSettings
{
    public string Folder { get; set; } = "";
    public bool IncludeSubfolders { get; set; }
    public double DisplaySeconds { get; set; } = 6;
    public int MotionStrength { get; set; } = 5;   // 0..10
    public bool Shuffle { get; set; }
    public bool Repeat { get; set; } = true;
    public bool PlayVideoSound { get; set; }
    public bool AutoRotate { get; set; }
    /// <summary>自動回転で AI モデルも使う(試験的)</summary>
    public bool AutoRotateAi { get; set; }
    /// <summary>true: 動画は最後まで再生 / false: 表示秒数だけ再生</summary>
    public bool VideoFullLength { get; set; } = true;

    public static string DataDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ikeSlideShow");

    private static string FilePath => Path.Combine(DataDir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to load settings: " + ex.Message);
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            AppLog.Write("Failed to save settings: " + ex.Message);
        }
    }
}

public static class AppLog
{
    private static readonly object Gate = new();

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppSettings.DataDir);
                File.AppendAllText(Path.Combine(AppSettings.DataDir, "log.txt"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // ログ失敗は無視
        }
    }
}
