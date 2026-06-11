using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using TelegramUploader.Wpf.Models;
using TelegramUploader.Wpf.Services;

namespace TelegramUploader.Wpf.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly JsonFileStore<AppSettings> _settingsStore;
        private readonly JsonFileStore<List<UploadItem>> _uploadsStore;
        private readonly UploadQueueService _uploadQueueService;
        private MtcuteService _mtcute;

        [ObservableProperty] private string apiId = "";
        [ObservableProperty] private string apiHash = "";
        [ObservableProperty] private string phoneNumber = "";
        [ObservableProperty] private string statusMessage = "Ready";
        [ObservableProperty] private string logText = "";
        [ObservableProperty] private UploadItem? selectedUpload;
        [ObservableProperty] private TelegramPeerOption? selectedPeer;
        [ObservableProperty] private int parallelChunks = 8;

        public ObservableCollection<TelegramPeerOption> AvailablePeers { get; } = new();
        public ObservableCollection<UploadItem> Uploads { get; } = new();

        public MainViewModel(
            MtcuteService mtcute,
            UploadQueueService uploadQueueService,
            JsonFileStore<AppSettings> settingsStore,
            JsonFileStore<List<UploadItem>> uploadsStore)
        {
            _mtcute = mtcute;
            _uploadQueueService = uploadQueueService;
            _settingsStore = settingsStore;
            _uploadsStore = uploadsStore;

            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            var settings = await _settingsStore.LoadAsync();
            ApiId = settings.ApiId;
            ApiHash = settings.ApiHash;
            PhoneNumber = settings.PhoneNumber;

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

            await _settingsStore.SaveAsync(settings);
            _mtcute = new MtcuteService(settings);
            StatusMessage = "Settings saved.";
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            try
            {
                StatusMessage = "Logging in...";
                await SaveSettingsAsync();

                var me = await _mtcute.LoginAsync();
                StatusMessage = $"Logged in as {me}";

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
                var peers = await _mtcute.GetPeersAsync();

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
                    ParallelChunks,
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

            var peerId = ResolvePeerForItem(SelectedUpload);
            if (peerId == null)
            {
                MessageBox.Show("Could not resolve the selected item's destination.", "Destination Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                await _uploadQueueService.StartSingleAsync(
                    SelectedUpload,
                    peerId,
                    Uploads,
                    ParallelChunks,
                    CancellationToken.None);

                await PersistUploadsAsync();
                StatusMessage = "Selected upload finished.";
            }
            catch (Exception ex)
            {
                AppendLog("Selected upload error: " + ex.Message);
                MessageBox.Show(ex.Message, "Upload Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private long? ResolvePeerForItem(UploadItem item)
        {
            var match = AvailablePeers.FirstOrDefault(x => x.DisplayName == item.DestinationDisplay);
            return match?.PeerId ?? SelectedPeer?.PeerId;
        }

        private Task PersistUploadsAsync() =>
            _uploadsStore.SaveAsync(Uploads.ToList());

        private void AppendLog(string message)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[{DateTime.Now:HH:mm:ss}] {message}");

            if (!string.IsNullOrWhiteSpace(LogText))
                LogText += Environment.NewLine;

            LogText += sb.ToString().TrimEnd();
        }
    }
}
