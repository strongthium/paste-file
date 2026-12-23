using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace Strongthium.PasteFile.App;

/// <summary>The tray icon, the window it opens, and the watcher that does the work.</summary>
public sealed partial class App : Application
{
    public static new App Current => (App)Application.Current;
    public static ImageSource Icon { get; } = BitmapFrame.Create(new Uri("pack://application:,,,/paste-file;component/Assets/paste-file.png"));

    private ClipboardWatcher? watcher;
    private DragWatcher? drags;
    private Forms.NotifyIcon? trayIcon;
    private Forms.ToolStripMenuItem? onItem;
    private MainWindow? mainWindow;
    private Window? about;
    private bool on = true;

    /// <summary>The last file pasted, as a full path; not kept after the program quits.</summary>
    public string? LastPasted { get; private set; }

    /// <summary>Whether Paste is being helped. It's on whenever the program starts.</summary>
    public bool On
    {
        get => on;
        set
        {
            on = value;
            if (watcher is not null) watcher.Enabled = value;
            if (drags is not null) drags.Enabled = value;
            if (onItem is not null) onItem.Checked = value;
            if (trayIcon is not null) trayIcon.Text = value ? "paste-file" : "paste-file (off)";
            mainWindow?.Refresh();
        }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (Program.Sample) LastPasted = @"C:\Users\Alex\Pictures\Holiday\clip1.png";
        else
        {
            watcher = new ClipboardWatcher();
            watcher.Pasted += Made;
            drags = new DragWatcher();
            drags.Dropped += Made;
            Autostart.Refresh();
            ShowTrayIcon();
            Program.WhenStartedAgain(() => Dispatcher.BeginInvoke(ShowMainWindow));
        }
        if (Program.ShowAbout) ShowAbout();
        else if (!Program.InTray) ShowMainWindow();
    }

    private void Made(string path)
    {
        LastPasted = path;
        mainWindow?.Refresh();
    }

    public void ShowMainWindow()
    {
        if (mainWindow is null)
        {
            mainWindow = new MainWindow();
            mainWindow.Closed += (_, _) => WindowClosed(ref mainWindow);
        }
        Show(mainWindow);
    }

    public void ShowAbout()
    {
        if (about is null)
        {
            about = new Window
            {
                Title = "About Paste File", Icon = Icon, Content = new AboutPage(), Width = 760, Height = 760,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
            };
            about.Closed += (_, _) => WindowClosed(ref about);
        }
        Show(about);
    }

    private static void Show(Window window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    // The sample has no tray icon to come back from: it quits with its last window.
    private void WindowClosed<T>(ref T? window) where T : Window
    {
        window = null;
        if (Program.Sample && mainWindow is null && about is null) Shutdown();
    }

    private void ShowTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => ShowMainWindow());
        onItem = new Forms.ToolStripMenuItem("Paste copied content as files", null, (_, _) => On = !On) { Checked = true };
        menu.Items.Add(onItem);
        menu.Items.Add("About", null, (_, _) => ShowAbout());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => Shutdown());
        using var icon = GetResourceStream(new Uri("pack://application:,,,/paste-file;component/Assets/paste-file.ico")).Stream;
        trayIcon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(icon, Forms.SystemInformation.SmallIconSize),
            Text = "paste-file",
            ContextMenuStrip = menu,
            Visible = true,
        };
        trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left) ShowMainWindow();
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        drags?.Dispose();
        watcher?.Dispose();
        trayIcon?.Dispose();
        base.OnExit(e);
    }
}
