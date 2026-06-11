using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TelegramUploader.Wpf.Infrastructure
{
    public static class AppPaths
    {
        public static string BaseDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TelegramUploader");

        public static string SettingsFile => Path.Combine(BaseDirectory, "settings.json");
        public static string UploadsFile => Path.Combine(BaseDirectory, "uploads.json");

        public static string BackendDirectory =>
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "TelegramUploader.Backend"));

        public static string BackendModulePath =>
            Path.Combine(BackendDirectory, "backend.mjs");
    }
}
