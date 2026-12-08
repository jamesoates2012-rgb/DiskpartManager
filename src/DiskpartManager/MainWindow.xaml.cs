using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace DiskpartManager;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        if (version is not null)
        {
            Title = $"Diskpart Manager v{version.ToString(3)}";
        }
    }

    private void LogBox_TextChanged(object sender, TextChangedEventArgs e) => LogBox.ScrollToEnd();
}
