using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace TelegramUploader.Wpf.Services
{
    public sealed class JsonFileStore<T> where T : new()
    {
        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        public JsonFileStore(string filePath)
        {
            _filePath = filePath;
        }

        public async Task<T> LoadAsync()
        {
            if (!File.Exists(_filePath))
                return new T();

            using var stream = File.OpenRead(_filePath);
            var value = await JsonSerializer.DeserializeAsync<T>(stream, _jsonOptions);
            return value ?? new T();
        }

        public async Task SaveAsync(T value)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            using var stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, value, _jsonOptions);
        }
    }
}
