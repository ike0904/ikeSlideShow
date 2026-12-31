using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace IkeSlideShow;

/// <summary>
/// はい / いいえ の確認（v0.3.1〜）。MessageBox はボタンが Windows の言語になるため、表示の言語に合わせて自前で出す。
/// 見た目は設定画面と同じ（背景 #212121・白いタイトルバー）。Enter・Esc はどちらも「いいえ」
/// </summary>
public static class ConfirmDialog
{
    public static bool Show(Window owner, string message)
    {
        bool result = false;
        var window = new Window
        {
            Owner = owner,
            Title = "ikeSlideShow",
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            UseLayoutRounding = true,
            Background = new SolidColorBrush(Color.FromRgb(0x21, 0x21, 0x21)),
        };

        var yes = MakeButton(L.S("Str_Yes"), primary: true);
        var no = MakeButton(L.S("Str_No"), primary: false);
        no.IsDefault = true;
        no.IsCancel = true;
        yes.Click += (_, _) => { result = true; window.Close(); };
        no.Click += (_, _) => window.Close();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(yes);
        buttons.Children.Add(no);

        var panel = new StackPanel { Margin = new Thickness(20, 16, 16, 16), MinWidth = 300 };
        panel.Children.Add(new TextBlock
        {
            Text = message,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 420,
            Margin = new Thickness(0, 0, 0, 16),
        });
        panel.Children.Add(buttons);
        window.Content = panel;
        window.Loaded += (_, _) => { MainWindow.SetLightTitleBar(window); no.Focus(); };
        window.ShowDialog();
        return result;
    }

    /// <summary>はい = 開始ボタンと同じ青、いいえ = 参照ボタンと同じグレー</summary>
    private static Button MakeButton(string text, bool primary) => new()
    {
        Content = text,
        MinWidth = 80,
        Padding = new Thickness(8, 3, 8, 3),
        Margin = new Thickness(8, 0, 0, 0),
        Cursor = System.Windows.Input.Cursors.Hand,
        Foreground = primary ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
        Background = new SolidColorBrush(primary ? Color.FromRgb(0x1C, 0x44, 0x6E) : Color.FromRgb(0x3C, 0x3C, 0x3C)),
        BorderBrush = new SolidColorBrush(primary ? Color.FromRgb(0x3A, 0x9F, 0xFF) : Color.FromRgb(0x55, 0x55, 0x55)),
    };
}
