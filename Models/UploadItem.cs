using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Text.Json.Serialization;
using System.Threading;

namespace TelegramUploader.Wpf.Models
{
    public partial class UploadItem : ObservableObject
    {
        [ObservableProperty] private Guid id = Guid.NewGuid();
        [ObservableProperty] private string filePath = string.Empty;
        [ObservableProperty] private string fileName = string.Empty;
        [ObservableProperty] private double sizeMb;
        [ObservableProperty] private string destinationDisplay = string.Empty;
        [ObservableProperty] private string caption = string.Empty;
        [ObservableProperty] private string status = "Pending";
        [ObservableProperty] private double progressPercent;
        [ObservableProperty] private string errorMessage = string.Empty;

        [JsonIgnore]
        public CancellationTokenSource? CancellationTokenSource { get; set; }
    }
}
