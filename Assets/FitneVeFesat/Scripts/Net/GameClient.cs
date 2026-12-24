using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace FitneFesat.Net
{
    // Oyuncunun telefonundaki istemci: ev sahibine bağlanır, paket gönderir ve alır.
    public class GameClient
    {
        Connection connection;
        readonly ConcurrentQueue<Packet> inbox = new ConcurrentQueue<Packet>();
        public bool Connected => connection != null && !connection.Closed;

        TcpClient pending;
        IAsyncResult connecting;
        public bool Connecting => pending != null;

        // Ana döngü bağlantıyı beklemez. Geri tuşu, TCP kurulmadan da denemeyi iptal edebilir.
        public void BeginConnect(string host, int port)
        {
            pending = new TcpClient();
            try { connecting = pending.BeginConnect(host, port, null, null); }
            catch { Close(); throw; }
        }

        public bool TryFinishConnect()
        {
            if (connecting == null || !connecting.IsCompleted) return false;
            try
            {
                pending.EndConnect(connecting);
                connection = new Connection(0, pending, inbox, null);
                pending = null;
                connecting = null;
                return true;
            }
            catch { Close(); throw; }
        }

        public void Send(string type, object body)
        {
            connection?.Send(type, body);
        }

        public bool TryReceive(out Packet packet)
        {
            return inbox.TryDequeue(out packet);
        }

        public void Close()
        {
            pending?.Close();
            pending = null;
            connecting = null;
            connection?.Close();
            connection = null;
        }
    }

    // Yerel ağdaki odaları bulur: UDP yayını ve aynı bilgisayardaki odalar için 127.0.0.1.
    public class RoomFinder
    {
        public class Room
        {
            public string Name;
            public string Address;
            public int Port;
            public DateTime LastSeen;
        }

        volatile UdpClient udp;
        bool searching;
        readonly object roomLock = new object();
        readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>();

        public void Start()
        {
            if (searching) return;
            searching = true;
            ServiceDiscovery.Browse();
#if !UNITY_IOS || UNITY_EDITOR
            LanSupport.AcquireBroadcast();
            try
            {
                // Oyna ekranı hızla yeniden açılırsa eski iş parçacıkları yeni sokete geçmesin.
                var socket = new UdpClient(0) { EnableBroadcast = true };
                udp = socket;
                new Thread(() => ReceiveLoop(socket)) { IsBackground = true, Name = "FitneFesat oda arama" }.Start();
                new Thread(() => AskLoop(socket)) { IsBackground = true, Name = "FitneFesat oda sorma" }.Start();
            }
            catch (SocketException)
            {
                LanSupport.ReleaseBroadcast();
            }
#endif
        }

        void AskLoop(UdpClient socket)
        {
            byte[] ask = Encoding.UTF8.GetBytes(NetConfig.DiscoveryAsk);
            List<IPAddress> targets = null;
            for (int tick = 0; udp == socket; tick++)
            {
                // Telefon ağ değiştirebilir (Wi-Fi'ye sonradan bağlanmak gibi); adresler ara ara yenilenir.
                if (tick % 5 == 0) targets = LanSupport.BroadcastAddresses();
                foreach (var target in targets)
                {
                    try { socket.Send(ask, ask.Length, new IPEndPoint(target, NetConfig.DiscoveryPort)); } catch (Exception) { }
                }
                try { socket.Send(ask, ask.Length, new IPEndPoint(IPAddress.Loopback, NetConfig.DiscoveryPort)); } catch (Exception) { }
                Thread.Sleep(1000);
            }
        }

        void ReceiveLoop(UdpClient socket)
        {
            while (udp == socket)
            {
                try
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    string msg = Encoding.UTF8.GetString(socket.Receive(ref from));
                    var parts = msg.Split('|');
                    if (parts.Length == 3 && parts[0] == NetConfig.DiscoveryReply && int.TryParse(parts[2], out int port)
                        && port >= NetConfig.TcpPort && port < NetConfig.TcpPort + NetConfig.PortCount)
                    {
                        string address = from.Address.ToString();
                        lock (roomLock)
                        {
                            if (udp != socket) return;
                            string key = parts[1] + "@" + port;
                            // Aynı oda hem 127.0.0.1 hem ağ adresinden yanıt verebilir; ağ adresi yeğlenir.
                            if (!rooms.TryGetValue(key, out var room) || room.Address == "127.0.0.1")
                                rooms[key] = room = new Room { Name = parts[1], Address = address, Port = port };
                            room.LastSeen = DateTime.UtcNow;
                        }
                    }
                }
                catch (Exception)
                {
                    if (udp != socket) return;
                }
            }
        }

        public List<Room> Rooms()
        {
            var list = new List<Room>();
            lock (roomLock)
            {
                foreach (var r in rooms.Values)
                    if ((DateTime.UtcNow - r.LastSeen).TotalSeconds < 4) list.Add(r);
            }
            if (searching)
                foreach (var row in ServiceDiscovery.Snapshot().Split('\n'))
                    if (RoomAddress.ReadService(row, out var address, out var port, out var name)
                        && !list.Exists(r => r.Address == address && r.Port == port))
                        list.Add(new Room { Address = address, Port = port, Name = name });
            return list;
        }

        public void Stop()
        {
            if (searching) ServiceDiscovery.StopBrowse();
            searching = false;
            var socket = udp;
            udp = null;
            if (socket != null) LanSupport.ReleaseBroadcast();
            try { socket?.Close(); } catch (Exception) { }
            lock (roomLock) rooms.Clear();
        }
    }
}
