namespace IkeSlideShow;

/// <summary>
/// MP4/MOV の映像トラックの回転指定(tkhd の行列)を読む。
/// iPhone などの縦動画は横長の映像＋回転指定で保存されるが、WPF の MediaElement はこれを無視するため自前で回す
/// </summary>
public static class VideoRotation
{
    /// <summary>表示時に時計回りに回す角度(0/90/180/270)。読めなければ 0</summary>
    public static int Read(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return Walk(fs, 0, fs.Length) ?? 0;
        }
        catch (Exception ex)
        {
            AppLog.Write($"Failed to read video rotation: {path} ({ex.Message})");
            return 0;
        }
    }

    /// <summary>moov → trak → tkhd とたどり、幅・高さのある(映像の)トラックの回転を返す</summary>
    private static int? Walk(FileStream fs, long start, long end)
    {
        var head = new byte[16];
        long pos = start;
        while (pos + 8 <= end)
        {
            fs.Position = pos;
            if (fs.Read(head, 0, 8) < 8) return null;
            long size = U32(head, 0);
            string type = System.Text.Encoding.ASCII.GetString(head, 4, 4);
            long header = 8;
            if (size == 1)
            {
                if (fs.Read(head, 8, 8) < 8) return null;
                size = (long)((ulong)U32(head, 8) << 32 | U32(head, 12));
                header = 16;
            }
            else if (size == 0)
            {
                size = end - pos;
            }
            if (size < header || pos + size > end) return null;

            if (type is "moov" or "trak")
            {
                var r = Walk(fs, pos + header, pos + size);
                if (r != null) return r;
            }
            else if (type == "tkhd" && ReadTkhd(fs, pos + header, size - header) is int rot)
            {
                return rot;
            }
            pos += size;
        }
        return null;
    }

    private static int? ReadTkhd(FileStream fs, long pos, long length)
    {
        var b = new byte[Math.Min(length, 128)];
        fs.Position = pos;
        if (fs.Read(b, 0, b.Length) < b.Length) return null;

        // version 0: 時刻などが 4 バイト、version 1: 8 バイト
        int m = b[0] == 1 ? 4 + 8 + 8 + 4 + 4 + 8 : 4 + 4 + 4 + 4 + 4 + 4;
        m += 8 + 2 + 2 + 2 + 2;   // reserved, layer, alternate group, volume, reserved
        if (m + 36 + 8 > b.Length) return null;
        int a = (int)U32(b, m), c = (int)U32(b, m + 4);
        uint width = U32(b, m + 36), height = U32(b, m + 40);
        if (width == 0 || height == 0) return null;   // 音声トラックなど

        return (a, c) switch
        {
            (0, 0x10000) => 90,
            (-0x10000, 0) => 180,
            (0, -0x10000) => 270,
            _ => 0,
        };
    }

    private static uint U32(byte[] b, int i) => (uint)(b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]);
}
