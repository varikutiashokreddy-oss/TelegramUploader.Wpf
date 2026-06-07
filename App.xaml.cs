using System.Windows;
using TelegramUploader.Wpf.Services;
using TelegramUploader.Wpf.ViewModels;

namespace TelegramUploader.Wpf
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var settingsStore = new JsonFileStore<Models.AppSettings>(Infrastructure.AppPaths.SettingsFile);
            var uploadsStore = new JsonFileStore<List<Models.UploadItem>>(Infrastructure.AppPaths.UploadsFile);

            var telegramService = new TelegramClientService(settingsStore);
            var uploadQueueService = new UploadQueueService(telegramService, uploadsStore);

            var vm = new MainViewModel(telegramService, uploadQueueService, settingsStore, uploadsStore);
            var window = new MainWindow
            {
                DataContext = vm
            };
            window.Show();
        }
    }

}
