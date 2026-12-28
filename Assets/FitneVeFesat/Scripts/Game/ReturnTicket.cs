using System;
using System.IO;

namespace FitneFesat.Game
{
    // Yalnızca son oda. Telefonda önbellek silinirse uygulama açık olduğu sürece bellek kopyası kalır.
    sealed class ReturnTicket
    {
        readonly string path;
        string endpoint, name, ticket;
        public bool HasTicket => !string.IsNullOrEmpty(ticket);

        public ReturnTicket(string cache = null)
        {
            if (string.IsNullOrEmpty(cache)) return;
            path = Path.Combine(cache, "fitnefesat-oda-v5");
            try
            {
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path);
                if (lines.Length == 3 && lines[2].Length == 44)
                    (endpoint, name, ticket) = (lines[0], lines[1], lines[2]);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public string For(string address, string player) =>
            address == endpoint && player == name ? ticket ?? "" : "";

        public void Save(string address, string player, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            (endpoint, name, ticket) = (address, player, value);
            if (path == null) return;
            try { File.WriteAllLines(path, new[] { endpoint, name, ticket }); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Clear()
        {
            endpoint = name = ticket = null;
            if (path == null) return;
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
