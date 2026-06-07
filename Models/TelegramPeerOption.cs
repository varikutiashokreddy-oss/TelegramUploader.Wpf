using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TL;

namespace TelegramUploader.Wpf.Models
{
    public sealed class TelegramPeerOption
    {
        public string DisplayName { get; set; } = string.Empty;
        public InputPeer Peer { get; set; } = InputPeer.Self;
    }
}
