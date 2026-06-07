using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json.Serialization;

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
        [ObservableProperty] private DateTimeOffset createdAt = DateTimeOffset.Now;
        [ObservableProperty] private DateTimeOffset? completedAt;

        [JsonIgnore]
        public CancellationTokenSource? CancellationTokenSource { get; set; }

        [JsonIgnore]
        public bool IsCompleted => Status == "Completed";

        [JsonIgnore]
        public bool IsFailed => Status == "Failed";

        [JsonIgnore]
        public bool IsUploading => Status == "Uploading";

        [JsonIgnore]
        public bool IsCanceled => Status == "Canceled";
    }
}
