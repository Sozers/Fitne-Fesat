using System;
using System.Net;
using System.Net.Sockets;

namespace FitneFesat.Net
{
    // UDP ve telefonun servis keşfi aynı sunucuyu bildirebilir. Kimlik adres ile porttur.
    public static class RoomAddress
    {
        public static bool Parse(string text, out string host, out int port)
        {
            host = "";
            port = NetConfig.TcpPort;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Trim().Split(':');
            if (parts.Length > 2 || (parts.Length == 2 && !int.TryParse(parts[1], out port))) return false;
            if (port < NetConfig.TcpPort || port >= NetConfig.TcpPort + NetConfig.PortCount) return false;
            if (!IPAddress.TryParse(parts[0], out var address) || address.AddressFamily != AddressFamily.InterNetwork ||
                address.ToString() != parts[0] || address.GetAddressBytes()[0] == 0 || address.GetAddressBytes()[0] >= 224)
                return false;
            host = address.ToString();
            return true;
        }

        // Yerel eklentilerden gelen kayıtlar "IP:port\toda adı" biçimindedir.
        public static bool ReadService(string row, out string host, out int port, out string name)
        {
            host = name = "";
            port = 0;
            if (string.IsNullOrEmpty(row)) return false;
            int sep = row.IndexOf('\t');
            if (sep <= 0 || row.IndexOf(':', 0, sep) < 0 || !Parse(row.Substring(0, sep), out host, out port)) return false;
            name = row.Substring(sep + 1).Trim();
            if (name.Length == 0 || name.Length > 63 || IPAddress.IsLoopback(IPAddress.Parse(host))) return false;
            foreach (char c in name) if (char.IsControl(c)) return false;
            return true;
        }
    }
}
