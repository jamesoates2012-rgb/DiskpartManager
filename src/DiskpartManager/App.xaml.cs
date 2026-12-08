using System.Text;
using System.Windows;
using DiskpartManager.Services;
using DiskpartManager.ViewModels;
using DiskpartManager.Views;

namespace DiskpartManager;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // diskpart writes output in the OEM code page, which .NET only knows after registering this provider.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        if (!Elevation.IsAdministrator())
        {
            MessageBox.Show(
                "Diskpart Manager needs administrator rights, because diskpart does.\n\nRight-click the app and choose \"Run as administrator\". You can look at your disks, but every change is turned off until then.",
                "Administrator rights needed",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        var window = new MainWindow();
        var viewModel = new MainViewModel(new StorageQueryService(), new DiskpartRunner(), new DialogService(window));
        window.DataContext = viewModel;
        MainWindow = window;
        window.Show();
        await viewModel.RefreshAsync();
    }
}
