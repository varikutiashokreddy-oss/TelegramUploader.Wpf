using System.Collections.Generic;
using System.Windows;
using TelegramUploader.Wpf.Infrastructure;
using TelegramUploader.Wpf.Models;
using TelegramUploader.Wpf.Services;
using TelegramUploader.Wpf.ViewModels;

namespace TelegramUploader.Wpf
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var settingsStore = new JsonFileStore<AppSettings>(AppPaths.SettingsFile);
            var uploadsStore = new JsonFileStore<List<UploadItem>>(AppPaths.UploadsFile);

            var settings = await settingsStore.LoadAsync();
            var mtcute = new MtcuteService(settings);
            var uploadQueueService = new UploadQueueService(mtcute, uploadsStore);

            var vm = new MainViewModel(mtcute, uploadQueueService, settingsStore, uploadsStore);
            var window = new MainWindow { DataContext = vm };
            window.Show();
        }
    }

}
