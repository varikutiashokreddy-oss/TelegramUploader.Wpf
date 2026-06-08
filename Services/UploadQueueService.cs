using TelegramUploader.Wpf.Models;
using TL;

namespace TelegramUploader.Wpf.Services
{
    public sealed class UploadQueueService
    {
        private readonly TelegramClientService _telegramClientService;
        private readonly JsonFileStore<List<UploadItem>> _uploadsStore;
        private readonly SemaphoreSlim _workerLock = new(1, 1);

        public UploadQueueService(
            TelegramClientService telegramClientService,
            JsonFileStore<List<UploadItem>> uploadsStore)
        {
            _telegramClientService = telegramClientService;
            _uploadsStore = uploadsStore;
        }

        public async Task<List<UploadItem>> LoadUploadsAsync()
        {
            return await _uploadsStore.LoadAsync();
        }

        public async Task SaveUploadsAsync(IEnumerable<UploadItem> uploads)
        {
            await _uploadsStore.SaveAsync(uploads.ToList());
        }

        public async Task StartQueueAsync(
            IList<UploadItem> uploads,
            Func<UploadItem, InputPeer?> peerResolver,
            CancellationToken cancellationToken)
        {
            await _workerLock.WaitAsync(cancellationToken);
            try
            {
                // Snapshot the items to process to avoid "collection was modified" when
                // the underlying collection is updated (e.g. by UI bindings or SaveUploadsAsync).
                var itemsToProcess = uploads.Where(x => x.Status is "Pending" or "Failed" or "Canceled").ToList();
                foreach (var item in itemsToProcess)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await StartSingleAsync(item, peerResolver(item), uploads, cancellationToken);
                }
            }
            finally
            {
                _workerLock.Release();
            }
        }

        public async Task StartSingleAsync(
            UploadItem item,
            InputPeer? peer,
            IEnumerable<UploadItem> allUploads,
            CancellationToken cancellationToken)
        {
            if (peer == null)
            {
                item.Status = "Failed";
                item.ErrorMessage = "No destination selected.";
                await SaveUploadsAsync(allUploads);
                return;
            }

            item.CancellationTokenSource ??= new CancellationTokenSource();
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, item.CancellationTokenSource.Token);

            try
            {
                await _telegramClientService.UploadAsync(item, peer, linkedCts.Token);
                await SaveUploadsAsync(allUploads);
            }
            catch (OperationCanceledException)
            {
                item.Status = "Canceled";
                item.ErrorMessage = "Upload canceled.";
                await SaveUploadsAsync(allUploads);
            }
            catch (Exception ex)
            {
                item.Status = "Failed";
                item.ErrorMessage = ex.Message;
                await SaveUploadsAsync(allUploads);
            }
        }

        public void Cancel(UploadItem? item)
        {
            item?.CancellationTokenSource?.Cancel();
        }
    }
}
