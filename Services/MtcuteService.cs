using EdgeJs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TelegramUploader.Wpf.Infrastructure;
using TelegramUploader.Wpf.Models;

namespace TelegramUploader.Wpf.Services
{
    public sealed class MtcuteService
    {
        private readonly Func<object, Task<object>> _invoke;
        private readonly AppSettings _settings;

        public MtcuteService(AppSettings settings)
        {
            _settings = settings;

            var backendPath = AppPaths.BackendModulePath.Replace("\\", "\\\\");

            _invoke = Edge.Func($@"
            const path = require('path');
            const {{ pathToFileURL }} = require('url');

            const backendUrl = pathToFileURL('{backendPath}').href;

            return async function (data, cb) {{
                try {{
                    const module = await import(backendUrl);
                    const fn = module[data.method];

                    if (!fn) {{
                        cb(new Error('Backend method not found: ' + data.method));
                        return;
                    }}

                    const result = await fn(data.args);
                    cb(null, result);

                }} catch (err) {{
                    console.error('EDGE BACKEND ERROR:', err);
                    cb(err, null);
                }}
            }};
        ");

        }

        private object BuildConfig() => new
        {
            apiId = _settings.ApiId,
            apiHash = _settings.ApiHash,
            phoneNumber = _settings.PhoneNumber
        };

        private Task<object> CallAsync(string method, object args) =>
            _invoke(new { method, args });

        public async Task<string> LoginAsync()
        {
            var result = await CallAsync("login", BuildConfig());
            dynamic d = result;
            return $"{d.firstName} {d.lastName} (@{d.username})";
        }

        public async Task<IReadOnlyList<TelegramPeerOption>> GetPeersAsync()
        {
            var result = await CallAsync("listPeers", BuildConfig());
            var list = new List<TelegramPeerOption>();

            foreach (dynamic p in (IEnumerable)result)
            {
                list.Add(new TelegramPeerOption
                {
                    DisplayName = $"{(string)p.type}: {(string)p.title}",
                    PeerId = (long)p.id
                });
            }

            return list;
        }

        public async Task StartUploadAsync(string uploadId, string filePath, long peerId, string caption, int parallel)
        {
            var args = new
            {
                config = BuildConfig(),
                filePath,
                peerId,
                caption,
                uploadId,
                parallel
            };

            await CallAsync("startUpload", args);
        }

        public async Task<(double progress, string status, string? error)> GetUploadStatusAsync(string uploadId)
        {
            var args = new { uploadId };
            dynamic result = await CallAsync("getUploadStatus", args);

            double progress = result.progress;
            string status = result.status;
            string? error = null;
            try { error = result.error; } catch { }

            return (progress, status, error);
        }

        public async Task CancelUploadAsync(string uploadId)
        {
            var args = new { uploadId };
            await CallAsync("cancelUpload", args);
        }
    }
}
