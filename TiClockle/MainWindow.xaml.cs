using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Threading;
namespace TiClockle;

public partial class MainWindow : Window
{
    readonly Settings s = Settings.Load();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    SettingsWindow? dialog;
    int lastSecond = -1;
    readonly System.Windows.Forms.NotifyIcon tray = new() { Text = "TiClockle" };

    static string ShortcutPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "TiClockle.lnk");

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);

    public MainWindow()
    {
        InitializeComponent();
        Face.S = s;
        Apply();

        // 画面外に保存されていた場合は中央に表示
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (s.Left is double l && s.Top is double t && screen.Contains(new Point(l + s.Size / 2, t + s.Size / 2)))
            (Left, Top) = (l, t);
        else
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

        timer.Tick += (_, _) =>
        {
            if (DateTime.Now.Second == lastSecond) return;
            lastSecond = DateTime.Now.Second;
            Face.InvalidateVisual();
        };
        timer.Start();
        Closing += (_, _) => { dialog?.Close(); Save(); };

        using (var stream = Application.GetResourceStream(new Uri("TiClockle.ico", UriKind.Relative)).Stream)
            tray.Icon = new System.Drawing.Icon(stream, System.Windows.Forms.SystemInformation.SmallIconSize);
        tray.MouseUp += (_, e) =>
        {
            if (e.Button != System.Windows.Forms.MouseButtons.Right) return;
            // 前面にしておくと、メニューの外をクリックしたときに閉じる
            SetForegroundWindow(new WindowInteropHelper(this).Handle);
            Menu.PlacementTarget = this;
            Menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            Menu.IsOpen = true;
        };
        tray.Visible = true;
    }

    void Apply()
    {
        Width = Height = s.Size;
        Opacity = s.Opacity;
        Topmost = s.Topmost;
        LockItem.IsChecked = s.Locked;
        TopItem.IsChecked = s.Topmost;
        Face.InvalidateVisual();
    }

    void Save()
    {
        (s.Left, s.Top) = (Left, Top);
        s.Save();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        pressed = s.Locked;
        if (s.Locked) return;
        DragMove();
        Save();
    }

    bool pressed; // 固定中に時計の上で左ボタンを押した

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!pressed) return;
        pressed = false;
        if (s.Locked) OpenNotificationCenter();
    }

    [DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extraInfo);

    // 通知センターを開くショートカット(Windows + N)を送る
    static void OpenNotificationCenter()
    {
        const byte LeftWindows = 0x5B, N = 0x4E;
        const uint Extended = 0x1, KeyUp = 0x2;
        keybd_event(LeftWindows, 0, Extended, UIntPtr.Zero);
        keybd_event(N, 0, 0, UIntPtr.Zero);
        keybd_event(N, 0, KeyUp, UIntPtr.Zero);
        keybd_event(LeftWindows, 0, Extended | KeyUp, UIntPtr.Zero);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (s.Locked) return;
        s.Size = Math.Clamp(s.Size + Math.Sign(e.Delta) * 10, 80, 800);
        Apply();
        Save();
    }

    void OpenSettings(object sender, RoutedEventArgs e)
    {
        if (dialog != null) { dialog.Activate(); return; }
        dialog = new SettingsWindow(s, Apply);
        dialog.Closed += (_, _) => { dialog = null; Save(); };
        dialog.Show();
    }

    void ToggleLock(object sender, RoutedEventArgs e) { s.Locked = LockItem.IsChecked; Save(); }
    void ToggleTop(object sender, RoutedEventArgs e) { s.Topmost = TopItem.IsChecked; Apply(); Save(); }
    void MenuOpened(object sender, RoutedEventArgs e) => StartupItem.IsChecked = File.Exists(ShortcutPath);

    void ToggleStartup(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!StartupItem.IsChecked) { File.Delete(ShortcutPath); return; }
            CreateShortcut();
        }
        catch (Exception ex) { MessageBox.Show("スタートアップを変更できません。\n" + ex.Message, "TiClockle"); }
    }

    static void CreateShortcut()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic link = shell.CreateShortcut(ShortcutPath);
        link.TargetPath = Environment.ProcessPath;
        link.WorkingDirectory = AppContext.BaseDirectory;
        link.Save();
    }

    void Exit(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        tray.Dispose();
        Application.Current.Shutdown();
    }
}
