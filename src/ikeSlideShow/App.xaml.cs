using System.Windows;
using System.Windows.Threading;

namespace IkeSlideShow;

public partial class App : Application
{
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Write("Unhandled exception: " + e.Exception);
        MessageBox.Show("予期しないエラーが発生しました。\n\n" + e.Exception.Message,
            "ikeSlideShow", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
