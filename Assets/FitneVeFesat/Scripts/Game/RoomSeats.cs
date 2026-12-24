using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using FitneFesat.Net;

namespace FitneFesat.Game
{
    // Aynı ismi seçen iki kişi ayrı koltuklara oturur. Adlar herkese açık, biletler özeldir.
    sealed class RoomSeats
    {
        internal sealed class Seat
        {
            public int ConnId;
            public string Name;
            public bool IsHost;
            public bool Connected => ConnId >= 0;
            public int PlayerId = -1;
            public readonly string Ticket = NewTicket();
        }

        internal readonly List<Seat> All = new List<Seat>();
        internal readonly string HostToken = NewTicket();

        static string NewTicket()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        internal static bool ValidName(string name) =>
            !string.IsNullOrWhiteSpace(name) && name.Length <= 16 &&
            !name.Any(c => c == '|' || c == '<' || c == '>' || char.IsControl(c));

        string Unique(string name)
        {
            string candidate = name;
            for (int i = 2; All.Any(s => s.Name == candidate); i++)
            {
                string suffix = " " + i;
                int count = Math.Min(name.Length, 16 - suffix.Length);
                if (char.IsHighSurrogate(name[count - 1])) count--;
                candidate = name.Substring(0, count).TrimEnd() + suffix;
            }
            return candidate;
        }

        // Bir bağlantıya ikinci koltuk verilmez. Oyun sırasında eşleşen eski bağlantı
        // hâlâ açık görünüyorsa gelen cihaz onu devralır. Eski kapanış yeni koltuğu etkilemez.
        internal Seat Join(int connId, Hello hello, bool inGame, int limit, out int replaced, out string error)
        {
            replaced = -1;
            error = "";
            if (All.Any(s => s.ConnId == connId)) return null;
            if (hello == null || hello.version != NetConfig.ProtocolVersion)
            {
                error = "Oyunun sürümü bu odayla uyumsuz. Uygulamayı güncelleyin.";
                return null;
            }

            string name = hello.name?.Trim();
            if (!ValidName(name))
            {
                error = "Adını en fazla 16 karakterle, <, > ve | kullanmadan yaz.";
                return null;
            }

            var saved = All.FirstOrDefault(s => s.Name == name && s.Ticket == hello.ticket);
            if (saved != null && (!saved.IsHost || hello.token == HostToken))
            {
                replaced = saved.ConnId;
                saved.ConnId = connId;
                return saved;
            }
            if (inGame)
            {
                error = "Oyun sürüyor. Geri dönmek için aynı cihazı ve lobideki adını kullan.";
                return null;
            }
            if (All.Count >= limit)
            {
                error = "Oda dolu.";
                return null;
            }

            var seat = new Seat { ConnId = connId, Name = Unique(name), IsHost = hello.token == HostToken };
            All.Add(seat);
            return seat;
        }

        internal bool Disconnect(int connId, bool inGame)
        {
            var seat = All.FirstOrDefault(s => s.ConnId == connId);
            if (seat == null) return false;
            if (inGame) seat.ConnId = -1;
            else All.Remove(seat);
            return true;
        }
    }
}
