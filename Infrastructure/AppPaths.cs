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
        public static readonly string Root =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TelegramUploaderWpf");

        public static readonly string SettingsFile = Path.Combine(Root, "settings.json");
        public static readonly string UploadsFile = Path.Combine(Root, "uploads.json");
        public static readonly string LogsFile = Path.Combine(Root, "app.log");
        public static readonly string SessionDirectory = Path.Combine(Root, "session");

        static AppPaths()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(SessionDirectory);
        }
    }
}
