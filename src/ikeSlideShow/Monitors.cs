using System.Runtime.InteropServices;

namespace IkeSlideShow;

/// <summary>つながっているモニター 1 台分。DeviceName は \\.\DISPLAY2 のような名前（設定に保存する）</summary>
public sealed record MonitorEntry(string DeviceName, int Number, bool IsPrimary, int Left, int Top, int Width, int Height)
{
    public override string ToString() => L.F(IsPrimary ? "Str_MonitorMain" : "Str_MonitorName", Number);
}

/// <summary>モニターの一覧（v0.2.7〜。再生するモニターを選ぶため）</summary>
public static class Monitors
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int cbSize;
        public Rect rcMonitor;
        public Rect rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, IntPtr lprcMonitor, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc proc, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfoEx mi);

    private const uint MonitorInfoFPrimary = 1;

    /// <summary>左にあるモニターから順に返す</summary>
    public static List<MonitorEntry> GetAll()
    {
        var list = new List<MonitorEntry>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMon, _, _, _) =>
        {
            var mi = new MonitorInfoEx { cbSize = Marshal.SizeOf<MonitorInfoEx>() };
            if (GetMonitorInfo(hMon, ref mi))
            {
                // \\.\DISPLAY2 → 2（Windows の「ディスプレイ」設定の番号）
                string digits = new(mi.szDevice.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());
                int number = int.TryParse(digits, out int n) ? n : list.Count + 1;
                var r = mi.rcMonitor;
                list.Add(new MonitorEntry(mi.szDevice, number, (mi.dwFlags & MonitorInfoFPrimary) != 0,
                    r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top));
            }
            return true;
        }, IntPtr.Zero);
        return list.OrderBy(m => m.Left).ThenBy(m => m.Top).ToList();
    }
}
