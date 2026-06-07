using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TelegramUploader.Wpf.Models
{
    public sealed class AppSettings
    {
        public string ApiId { get; set; } = string.Empty;
        public string ApiHash { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
