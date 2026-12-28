using System.Windows;
namespace TiClockle;

public partial class App : Application
{
    Mutex? mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 同じユーザーのセッションで二重起動しない
        mutex = new Mutex(true, @"Local\TiClockle", out bool isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }
        new MainWindow().Show();
    }
}
