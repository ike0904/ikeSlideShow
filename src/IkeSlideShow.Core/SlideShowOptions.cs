namespace IkeSlideShow;

/// <summary>スライドショーの再生設定</summary>
public sealed class SlideShowOptions
{
    public double DisplaySeconds { get; set; } = 6;
    public int MotionStrength { get; set; } = 5;   // 0..10
    public bool Shuffle { get; set; }
    public bool Repeat { get; set; } = true;
    public bool PlayVideoSound { get; set; }
    /// <summary>true: 動画は最後まで再生 / false: 表示秒数だけ再生</summary>
    public bool VideoFullLength { get; set; } = true;
    /// <summary>横倒しの写真を顔・文字の向きで自動回転する</summary>
    public bool AutoRotate { get; set; }
    /// <summary>自動回転で AI モデルも使う(試験的。モデルがダウンロード済みのときだけ効く)</summary>
    public bool AutoRotateAi { get; set; }
    /// <summary>一時停止・ファイル名の表示を出す</summary>
    public bool ShowOsd { get; set; } = true;
    /// <summary>一時停止中の表示（v0.3.1〜。英語表示のため差し替えられるように）</summary>
    public string PauseText { get; set; } = "一時停止中 (スペースで再開)";

    public RotateMode RotateMode =>
        !AutoRotate ? RotateMode.None
        : RotateMode.Faces | RotateMode.Text | (AutoRotateAi && OrientationModel.IsAvailable ? RotateMode.Ai : RotateMode.None);
}
