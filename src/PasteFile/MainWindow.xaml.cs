using System.Diagnostics;
using System.Security;
using System.Windows;

namespace Strongthium.PasteFile.App;

/// <summary>On and off, starting with Windows, and the last file pasted.</summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Icon = ProgramIcon.Source = App.Icon;
        StartBox.IsChecked = Program.Sample || Autostart.Enabled;
        Refresh();
    }

    public void Refresh()
    {
        OnBox.IsChecked = App.Current.On;
        var last = App.Current.LastPasted;
        LastName.Text = last is null ? "Nothing pasted yet" : $"Pasted {Path.GetFileName(last)}";
        LastFolder.Text = last is null ? "Copy a picture, then right-click in a folder and choose Paste." : $"in {Path.GetDirectoryName(last)}";
        ShowButton.Visibility = last is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void On_Click(object sender, RoutedEventArgs e) => App.Current.On = OnBox.IsChecked == true;

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (Program.Sample) return;
        try
        {
            Autostart.Enabled = StartBox.IsChecked == true;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
            StartText.Text = "Windows didn't let that be changed: " + exception.Message;
            StartBox.IsChecked = Autostart.Enabled;
        }
    }

    private void Show_Click(object sender, RoutedEventArgs e)
    {
        if (Program.Sample || App.Current.LastPasted is not { } last) return;
        // It has probably been renamed since: then its folder is opened.
        if (File.Exists(last)) Process.Start("explorer.exe", $"/select,\"{last}\"").Dispose();
        else if (Directory.Exists(Path.GetDirectoryName(last))) Process.Start("explorer.exe", $"\"{Path.GetDirectoryName(last)}\"").Dispose();
    }

    private void About_Click(object sender, RoutedEventArgs e) => App.Current.ShowAbout();
}
