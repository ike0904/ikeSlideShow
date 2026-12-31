using System.Globalization;
using System.Windows;

namespace IkeSlideShow;

/// <summary>
/// 表示の言語（v0.3.1〜。ikePon の L と同じ使い方）。L.SetLanguage() で辞書を差し替え、L.S(key) / L.F(key, args) で読む。
/// XAML は DynamicResource で参照しているので、切り替えるとその場で表示が変わる
/// </summary>
public static class L
{
    private static Dictionary<string, string> _strings = [];
    private static ResourceDictionary? _dict;

    /// <summary>"ja" / "en"</summary>
    public static string Language { get; private set; } = "ja";

    /// <summary>設定に言語が無い（初回）ときは Windows の表示言語に合わせる</summary>
    public static string DefaultLanguage =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "ja" : "en";

    public static void SetLanguage(string lang)
    {
        Language = lang == "en" ? "en" : "ja";
        var resources = Application.Current.Resources;
        var dict = new ResourceDictionary { Source = new Uri($"Resources/Strings.{Language}.xaml", UriKind.Relative) };
        if (_dict != null) resources.MergedDictionaries.Remove(_dict);
        resources.MergedDictionaries.Add(dict);
        _dict = dict;
        _strings = dict.Keys.OfType<string>().Where(k => dict[k] is string).ToDictionary(k => k, k => (string)dict[k]);
    }

    public static string S(string key) =>
        _strings.TryGetValue(key, out var v) ? v : $"[{key}]";

    public static string F(string key, params object[] args) =>
        string.Format(S(key), args);
}
