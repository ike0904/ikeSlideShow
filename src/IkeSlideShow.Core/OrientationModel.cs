using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.AI.MachineLearning;

namespace IkeSlideShow;

/// <summary>
/// 写真の向きを当てる AI モデル(EfficientNetV2、0/90/180/270° の4分類)を Windows ML で動かす。
/// モデル: DuarteBarbosa/deep-image-orientation-detection (MIT License)。
/// 約 80MB あるため exe には含めず、初めて使うときに %LOCALAPPDATA%\ikeSlideShow\models\ へダウンロードする
/// </summary>
public static class OrientationModel
{
    public const string DownloadUrl =
        "https://huggingface.co/DuarteBarbosa/deep-image-orientation-detection/resolve/main/orientation_model_v2_0.9882.onnx";
    private const long ExpectedSize = 80_578_424;
    private const int Size = 384;

    /// <summary>この確率以上のときだけ判定を使う</summary>
    public const float MinProbability = 0.85f;

    // 大きいファイルなので、同期されることがある Roaming ではなく Local に置く
    public static string ModelPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ikeSlideShow", "models", "orientation_model_v2.onnx");

    public static bool IsAvailable => File.Exists(ModelPath) && new FileInfo(ModelPath).Length == ExpectedSize;

    private static readonly object Gate = new();
    private static LearningModel? _model;
    private static LearningModelSession? _session;

    /// <summary>モデルをダウンロードする。progress には 0..1 を渡す</summary>
    public static async Task DownloadAsync(IProgress<double> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ModelPath)!);
        string tmp = ModelPath + ".download";
        using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
        using (var res = await http.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            res.EnsureSuccessStatusCode();
            long total = res.Content.Headers.ContentLength ?? ExpectedSize;
            await using var src = await res.Content.ReadAsStreamAsync(ct);
            await using var dst = File.Create(tmp);
            var buf = new byte[1 << 16];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                progress.Report((double)done / total);
            }
        }
        if (new FileInfo(tmp).Length != ExpectedSize)
        {
            File.Delete(tmp);
            throw new InvalidDataException("Downloaded model size mismatch");
        }
        File.Move(tmp, ModelPath, true);
    }

    /// <summary>
    /// 正しい向きにするために時計回りに回す角度(0/90/180/270)と、その確率を返す。モデルが無ければ null
    /// </summary>
    public static (int angle, float probability)? Predict(BitmapSource src)
    {
        if (!IsAvailable) return null;
        var input = Preprocess(src);
        lock (Gate)
        {
            if (_session == null)
            {
                _model = LearningModel.LoadFromFilePath(ModelPath);
                _session = new LearningModelSession(_model, new LearningModelDevice(LearningModelDeviceKind.Cpu));
            }
            var binding = new LearningModelBinding(_session);
            binding.Bind(_model!.InputFeatures[0].Name, TensorFloat.CreateFromArray(new long[] { 1, 3, Size, Size }, input));
            var result = _session.Evaluate(binding, "orientation");
            var logits = ((TensorFloat)result.Outputs[_model.OutputFeatures[0].Name]).GetAsVectorView().ToArray();

            float max = logits.Max();
            var e = logits.Select(v => MathF.Exp(v - max)).ToArray();
            float sum = e.Sum();
            int cls = Array.IndexOf(e, e.Max());
            // クラス 1 は「時計回りに 90° 回せば正しい」、3 は「反時計回りに 90°」
            return (cls * 90, e[cls] / sum);
        }
    }

    /// <summary>
    /// 写真を 0/90/180/270° に回した4枚をそれぞれ判定し、元の写真に必要な回転が4回とも一致したときだけその角度を返す。
    /// 1回の判定は自信のない写真でも確率が高く出るため、一致を見ることで誤判定を減らす。一致しなければ 0
    /// </summary>
    public static int PredictConsistent(BitmapSource src)
    {
        int? agreed = null;
        foreach (int rot in new[] { 0, 90, 180, 270 })
        {
            BitmapSource r = rot == 0 ? src : new TransformedBitmap(src, new RotateTransform(rot));
            if (Predict(r) is not var (angle, _)) return 0;
            int needed = (angle + rot) % 360;   // 元の写真に必要な時計回りの回転
            if (agreed == null) agreed = needed;
            else if (agreed != needed) return 0;
        }
        return agreed ?? 0;
    }

    /// <summary>学習時と同じ前処理: (S+32)×(S+32) に縮小 → 中央 S×S を切り出し → ImageNet の平均・標準偏差で正規化(NCHW)</summary>
    private static float[] Preprocess(BitmapSource src)
    {
        int big = Size + 32;
        var scaled = new TransformedBitmap(src, new ScaleTransform((double)big / src.PixelWidth, (double)big / src.PixelHeight));
        var bgra = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        int w = bgra.PixelWidth, h = bgra.PixelHeight;
        var px = new byte[w * h * 4];
        bgra.CopyPixels(px, w * 4, 0);

        int ox = (w - Size) / 2, oy = (h - Size) / 2, plane = Size * Size;
        var data = new float[3 * plane];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = ((y + oy) * w + x + ox) * 4, o = y * Size + x;
                data[o] = (px[i + 2] / 255f - 0.485f) / 0.229f;
                data[plane + o] = (px[i + 1] / 255f - 0.456f) / 0.224f;
                data[2 * plane + o] = (px[i] / 255f - 0.406f) / 0.225f;
            }
        return data;
    }
}
