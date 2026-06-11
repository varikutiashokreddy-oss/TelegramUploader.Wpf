using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TelegramUploader.Wpf.Models;

namespace TelegramUploader.Wpf.Services
{
    public sealed class UploadQueueService
    {
        private readonly MtcuteService _mtcute;
        private readonly JsonFileStore<List<UploadItem>> _uploadsStore;
        private readonly SemaphoreSlim _queueLock = new(1, 1);

        public UploadQueueService(MtcuteService mtcute, JsonFileStore<List<UploadItem>> uploadsStore)
        {
            _mtcute = mtcute;
            _uploadsStore = uploadsStore;
        }

        public Task<List<UploadItem>> LoadUploadsAsync() => _uploadsStore.LoadAsync();
        public Task SaveUploadsAsync(IEnumerable<UploadItem> uploads) =>
            _uploadsStore.SaveAsync(uploads.ToList());

        public async Task StartQueueAsync(
            IList<UploadItem> uploads,
            Func<UploadItem, long?> peerResolver,
            int parallelChunks,
            CancellationToken cancellationToken)
        {
            await _queueLock.WaitAsync(cancellationToken);
            try
            {
                foreach (var item in uploads.Where(x => x.Status is "Pending" or "Failed"))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await RunSingleAsync(item, peerResolver(item), uploads, parallelChunks, cancellationToken);
                }
            }
            finally
            {
                _queueLock.Release();
            }
        }

        public Task StartSingleAsync(
            UploadItem item,
            long? peerId,
            IEnumerable<UploadItem> allUploads,
            int parallelChunks,
            CancellationToken cancellationToken) =>
            RunSingleAsync(item, peerId, allUploads, parallelChunks, cancellationToken);

        private async Task RunSingleAsync(
            UploadItem item,
            long? peerId,
            IEnumerable<UploadItem> allUploads,
            int parallelChunks,
            CancellationToken cancellationToken)
        {
            if (peerId == null)
            {
                item.Status = "Failed";
                item.ErrorMessage = "No destination selected.";
                await SaveUploadsAsync(allUploads);
                return;
            }

            item.Status = "Uploading";
            item.ErrorMessage = "";
            item.ProgressPercent = 0;

            var uploadId = item.Id.ToString("N");

            try
            {
                await _mtcute.StartUploadAsync(uploadId, item.FilePath, peerId.Value, item.Caption, parallelChunks);

                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var (progress, status, error) = await _mtcute.GetUploadStatusAsync(uploadId);
                    item.ProgressPercent = progress;
                    item.Status = status switch
                    {
                        "uploading" => "Uploading",
                        "completed" => "Completed",
                        "failed" => "Failed",
                        _ => item.Status
                    };
                    if (!string.IsNullOrWhiteSpace(error))
                        item.ErrorMessage = error;

                    await SaveUploadsAsync(allUploads);

                    if (status is "completed" or "failed")
                        break;

                    await Task.Delay(500, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                item.Status = "Failed";
                item.ErrorMessage = "Canceled";
                await _mtcute.CancelUploadAsync(uploadId);
            }
            catch (Exception ex)
            {
                item.Status = "Failed";
                item.ErrorMessage = ex.Message;
            }

            await SaveUploadsAsync(allUploads);
        }
    }
}
