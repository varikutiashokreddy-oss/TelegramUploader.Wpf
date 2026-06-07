using System.IO;
using TelegramUploader.Wpf.Infrastructure;
using TelegramUploader.Wpf.Models;
using TL;
using WTelegram;

namespace TelegramUploader.Wpf.Services
{
    public sealed class TelegramClientService
    {
        private readonly JsonFileStore<AppSettings> _settingsStore;
        private AppSettings _settings = new();
        private Client? _client;

        public bool IsLoggedIn => _client?.User != null;
        public User? CurrentUser => _client?.User;

        public event Func<string, string, bool, Task<string?>>? InputRequested;
        public event Action<string>? LogRaised;

        public TelegramClientService(JsonFileStore<AppSettings> settingsStore)
        {
            _settingsStore = settingsStore;
        }

        public async Task InitializeAsync()
        {
            _settings = await _settingsStore.LoadAsync();
        }

        public async Task SaveSettingsAsync(AppSettings settings)
        {
            _settings = settings;
            await _settingsStore.SaveAsync(settings);
            Log("Settings saved.");
        }

        public async Task<User?> LoginAsync()
        {
            if (_client != null && _client.User != null)
            {
                Log($"Already logged in as {_client.User}");
                return _client.User;
            }

            Directory.SetCurrentDirectory(AppPaths.SessionDirectory);

            WTelegram.Helpers.Log = (lvl, msg) =>
            {
                try
                {
                    var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{lvl}] {msg}{Environment.NewLine}";
                    File.AppendAllText(AppPaths.LogsFile, line);
                    LogRaised?.Invoke(line.TrimEnd());
                }
                catch
                {
                    // swallow logging failures
                }
            };

            _client = new Client(Config);
            var user = await _client.LoginUserIfNeeded();
            Log($"Logged in as {user}");
            return user;
        }

        public async Task<IReadOnlyList<TelegramPeerOption>> GetAvailablePeersAsync()
        {
            EnsureClient();

            var result = new List<TelegramPeerOption>
        {
            new()
            {
                DisplayName = "Saved Messages",
                Peer = InputPeer.Self
            }
        };

            var dialogs = await _client!.Messages_GetAllDialogs();

            foreach (var dialog in dialogs.dialogs)
            {
                var entity = dialogs.UserOrChat(dialog);
                if (entity == null) continue;

                switch (entity)
                {
                    case User user when user.IsActive && !user.IsBot:
                        result.Add(new TelegramPeerOption
                        {
                            DisplayName = $"User: {GetUserDisplayName(user)}",
                            Peer = user
                        });
                        break;

                    case ChatBase chat when chat.IsActive:
                        result.Add(new TelegramPeerOption
                        {
                            DisplayName = $"Chat: {chat}",
                            Peer = chat
                        });
                        break;
                }
            }

            return result
                .GroupBy(x => x.DisplayName)
                .Select(g => g.First())
                .OrderBy(x => x.DisplayName == "Saved Messages" ? "" : x.DisplayName)
                .ToList();
        }

        public async Task UploadAsync(
            UploadItem item,
            InputPeer peer,
            CancellationToken cancellationToken)
        {
            EnsureClient();

            item.Status = "Uploading";
            item.ErrorMessage = "";
            item.ProgressPercent = 0;

            var progress = new Client.ProgressCallback((transmitted, total) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                item.ProgressPercent = total <= 0 ? 0 : Math.Round((double)transmitted * 100d / total, 2);
            });

            var inputFile = await _client!.UploadFileAsync(item.FilePath, progress);
            cancellationToken.ThrowIfCancellationRequested();

            await _client.SendMediaAsync(peer, item.Caption, inputFile);

            item.ProgressPercent = 100;
            item.Status = "Completed";
            item.CompletedAt = DateTimeOffset.Now;
            Log($"Uploaded: {item.FileName} -> {item.DestinationDisplay}");
        }

        private string? Config(string what)
        {
            return what switch
            {
                "api_id" => _settings.ApiId,
                "api_hash" => _settings.ApiHash,
                "phone_number" => _settings.PhoneNumber,
                "verification_code" => RequestInputSync("Verification Code", "Enter the Telegram login code sent to your account.", false),
                "password" => RequestInputSync("Two-Step Password", "Enter your Telegram 2FA password.", true),
                "first_name" => RequestInputSync("First Name", "Telegram needs your first name to finish registration.", false),
                "last_name" => RequestInputSync("Last Name", "Telegram needs your last name to finish registration.", false),
                "email" => RequestInputSync("Email", "Telegram requested an email for verification. Leave blank to skip if allowed.", false),
                "email_verification_code" => RequestInputSync("Email Verification Code", "Enter the code sent to your email.", false),
                _ => null
            };
        }

        private string? RequestInputSync(string prompt, string description, bool isPassword)
        {
            if (InputRequested == null)
                return null;

            return InputRequested.Invoke(prompt, description, isPassword)
                .GetAwaiter()
                .GetResult();
        }

        private static string GetUserDisplayName(User user)
        {
            var parts = new[]
            {
            user.first_name?.Trim(),
            user.last_name?.Trim(),
            string.IsNullOrWhiteSpace(user.username) ? null : "@" + user.username
        }.Where(x => !string.IsNullOrWhiteSpace(x));

            return string.Join(" ", parts);
        }

        private void EnsureClient()
        {
            if (_client == null)
                throw new InvalidOperationException("Telegram client is not initialized. Login first.");
        }

        private void Log(string message)
        {
            LogRaised?.Invoke(message);
            try
            {
                File.AppendAllText(AppPaths.LogsFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
            catch
            {
                // ignore log failures
            }
        }
    }
}
