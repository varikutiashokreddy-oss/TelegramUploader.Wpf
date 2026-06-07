using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using TelegramUploader.Wpf.Dialogs;
using TelegramUploader.Wpf.Models;
using TelegramUploader.Wpf.Services;
using TL;

namespace TelegramUploader.Wpf.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly TelegramClientService _telegramService;
        private readonly UploadQueueService _uploadQueueService;
        private readonly JsonFileStore<AppSettings> _settingsStore;
        private readonly JsonFileStore<List<UploadItem>> _uploadsStore;

        [ObservableProperty] private string apiId = "";
        [ObservableProperty] private string apiHash = "";
        [ObservableProperty] private string phoneNumber = "";
        [ObservableProperty] private string statusMessage = "Ready";
        [ObservableProperty] private string logText = "";
        [ObservableProperty] private UploadItem? selectedUpload;
        [ObservableProperty] private TelegramPeerOption? selectedPeer;

        public ObservableCollection<TelegramPeerOption> AvailablePeers { get; } = new();
        public ObservableCollection<UploadItem> Uploads { get; } = new();

        public MainViewModel(
            TelegramClientService telegramService,
            UploadQueueService uploadQueueService,
            JsonFileStore<AppSettings> settingsStore,
            JsonFileStore<List<UploadItem>> uploadsStore)
        {
            _telegramService = telegramService;
            _uploadQueueService = uploadQueueService;
            _settingsStore = settingsStore;
            _uploadsStore = uploadsStore;

            _telegramService.InputRequested += OnInputRequestedAsync;
            _telegramService.LogRaised += AppendLog;

            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            var settings = await _settingsStore.LoadAsync();
            ApiId = settings.ApiId;
            ApiHash = settings.ApiHash;
            PhoneNumber = settings.PhoneNumber;

            await _telegramService.InitializeAsync();

            var uploads = await _uploadQueueService.LoadUploadsAsync();
            Uploads.Clear();
            foreach (var item in uploads)
                Uploads.Add(item);

            StatusMessage = "Settings and upload history loaded.";
        }

        [RelayCommand]
        private async Task SaveSettingsAsync()
        {
            var settings = new AppSettings
            {
                ApiId = ApiId.Trim(),
                ApiHash = ApiHash.Trim(),
                PhoneNumber = PhoneNumber.Trim()
            };

            await _telegramService.SaveSettingsAsync(settings);
            StatusMessage = "Settings saved.";
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            try
            {
                StatusMessage = "Logging in...";
                await SaveSettingsAsync();
                var user = await _telegramService.LoginAsync();
                StatusMessage = user == null ? "Login failed." : $"Logged in as {user}";
                await RefreshDialogsAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = "Login failed.";
                AppendLog("Login error: " + ex.Message);
                MessageBox.Show(ex.Message, "Login Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task RefreshDialogsAsync()
        {
            try
            {
                StatusMessage = "Loading available chats...";
                var peers = await _telegramService.GetAvailablePeersAsync();

                AvailablePeers.Clear();
                foreach (var peer in peers)
                    AvailablePeers.Add(peer);

                SelectedPeer ??= AvailablePeers.FirstOrDefault();
                StatusMessage = $"Loaded {AvailablePeers.Count} destinations.";
            }
            catch (Exception ex)
            {
                AppendLog("Refresh dialogs error: " + ex.Message);
                MessageBox.Show(ex.Message, "Dialogs Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void AddFiles()
        {
            if (SelectedPeer == null)
            {
                MessageBox.Show("Select a destination first.", "Missing Destination", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            foreach (var path in dialog.FileNames)
            {
                var fileInfo = new FileInfo(path);
                var item = new UploadItem
                {
                    FilePath = path,
                    FileName = fileInfo.Name,
                    SizeMb = Math.Round(fileInfo.Length / 1024d / 1024d, 2),
                    DestinationDisplay = SelectedPeer.DisplayName,
                    Caption = "",
                    Status = "Pending",
                    ProgressPercent = 0,
                    ErrorMessage = ""
                };

                Uploads.Add(item);
            }

            _ = PersistUploadsAsync();
            StatusMessage = $"{dialog.FileNames.Length} file(s) added to queue.";
        }

        [RelayCommand]
        private async Task StartQueueAsync()
        {
            if (SelectedPeer == null)
            {
                MessageBox.Show("Select a destination first.", "Missing Destination", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                StatusMessage = "Starting upload queue...";
                await _uploadQueueService.StartQueueAsync(
                    Uploads,
                    ResolvePeerForItem,
                    CancellationToken.None);

                await PersistUploadsAsync();
                StatusMessage = "Queue finished.";
            }
            catch (Exception ex)
            {
                AppendLog("Queue error: " + ex.Message);
                MessageBox.Show(ex.Message, "Queue Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task StartSelectedAsync()
        {
            if (SelectedUpload == null)
                return;

            var peer = ResolvePeerForItem(SelectedUpload);
            if (peer == null)
            {
                MessageBox.Show("Could not resolve the selected item's destination.", "Destination Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                await _uploadQueueService.StartSingleAsync(SelectedUpload, peer, Uploads, CancellationToken.None);
                await PersistUploadsAsync();
                StatusMessage = "Selected upload finished.";
            }
            catch (Exception ex)
            {
                AppendLog("Selected upload error: " + ex.Message);
                MessageBox.Show(ex.Message, "Upload Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void CancelSelected()
        {
            if (SelectedUpload == null)
                return;

            _uploadQueueService.Cancel(SelectedUpload);
            StatusMessage = "Cancellation requested.";
        }

        [RelayCommand]
        private async Task RemoveSelectedAsync()
        {
            if (SelectedUpload == null)
                return;

            Uploads.Remove(SelectedUpload);
            await PersistUploadsAsync();
            StatusMessage = "Selected upload removed.";
        }

        [RelayCommand]
        private async Task RemoveCompletedAsync()
        {
            var completed = Uploads.Where(x => x.IsCompleted).ToList();
            foreach (var item in completed)
                Uploads.Remove(item);

            await PersistUploadsAsync();
            StatusMessage = $"Removed {completed.Count} completed item(s).";
        }

        private InputPeer? ResolvePeerForItem(UploadItem item)
        {
            var match = AvailablePeers.FirstOrDefault(x => x.DisplayName == item.DestinationDisplay);
            return match?.Peer ?? SelectedPeer?.Peer;
        }

        private async Task PersistUploadsAsync()
        {
            await _uploadsStore.SaveAsync(Uploads.ToList());
        }

        private Task<string?> OnInputRequestedAsync(string prompt, string description, bool isPassword)
        {
            return Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
                var dialog = new InputDialog(prompt, description, isPassword)
                {
                    Owner = owner
                };

                var ok = dialog.ShowDialog();
                return ok == true ? dialog.ResponseText : null;
            }).Task;
        }

        private void AppendLog(string message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var sb = new StringBuilder();
                sb.AppendLine($"[{DateTime.Now:HH:mm:ss}] {message}");

                if (!string.IsNullOrWhiteSpace(LogText))
                    LogText += Environment.NewLine;

                LogText += sb.ToString().TrimEnd();
            });
        }
    }
}
