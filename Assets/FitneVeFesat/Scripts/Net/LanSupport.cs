using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace FitneFesat.Net
{
    // Telefonların aynı Wi-Fi ağında birbirini bulması için platform ayrıntıları.
    public static class LanSupport
    {
        static readonly object lockGate = new object();
        static int lockUsers;
#if UNITY_ANDROID && !UNITY_EDITOR
        static UnityEngine.AndroidJavaObject multicastLock;
#endif

        // Android, pil için Wi-Fi'de yayın (broadcast) paketlerini süzer; çoklu yayın kilidi açıkken süzmez.
        // Oda kuran telefon keşif sorularını, arayan telefon yanıtları alabilsin diye ikisi de kilidi tutar.
        // Ana iş parçacığından çağrılır. Başka platformlarda bir şey yapmaz.
        public static void AcquireBroadcast()
        {
            lock (lockGate)
            {
                lockUsers++;
                if (lockUsers > 1) return;
#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    var context = UnityEngine.Android.AndroidApplication.currentContext;
                    using (var wifi = context.Call<UnityEngine.AndroidJavaObject>("getSystemService", "wifi"))
                    {
                        multicastLock = wifi.Call<UnityEngine.AndroidJavaObject>("createMulticastLock", "FitneFesat");
                        multicastLock.Call("setReferenceCounted", false);
                        multicastLock.Call("acquire");
                    }
                }
                catch (Exception e)
                {
                    // Kilit alınamazsa keşif bazı telefonlarda çalışmaz; adresle katılma yine çalışır.
                    UnityEngine.Debug.LogWarning("Fitne&Fesat: çoklu yayın kilidi alınamadı: " + e.Message);
                    multicastLock = null;
                }
#endif
            }
        }

        public static void ReleaseBroadcast()
        {
            lock (lockGate)
            {
                if (lockUsers == 0) return;
                lockUsers--;
                if (lockUsers > 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
                try { multicastLock?.Call("release"); } catch (Exception) { }
                multicastLock?.Dispose();
                multicastLock = null;
#endif
            }
        }

        // Keşif sorusunun gönderileceği yayın adresleri: genel yayın ve her ağ arayüzünün kendi alt ağı.
        // Bazı telefonlar 255.255.255.255'i mobil veriye yönlendirir ya da yönlendirici geçirmez;
        // alt ağ yayını (ör. 192.168.1.255) doğrudan Wi-Fi'ye gider.
        public static List<IPAddress> BroadcastAddresses()
        {
            var result = new List<IPAddress>();
            var seen = new HashSet<string>();
            void Add(IPAddress a)
            {
                if (a != null && seen.Add(a.ToString())) result.Add(a);
            }

            Add(IPAddress.Broadcast);
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        IPAddress mask = null;
                        try { mask = ua.IPv4Mask; } catch (Exception) { }
                        if (mask == null || mask.Equals(IPAddress.Any)) continue;
                        Add(DirectedBroadcast(ua.Address, mask));
                    }
                }
            }
            catch (Exception)
            {
                // Bazı Android sürümlerinde arayüz listesi alınamaz; aşağıdaki tahmin yeter.
            }

            // Arayüz bilgisi yoksa kendi adresinden /24 alt ağ varsayılır (ev ve telefon paylaşımı ağlarının çoğu).
            if (IPAddress.TryParse(HostServer.LocalAddress(), out var local) && !IPAddress.IsLoopback(local))
                Add(DirectedBroadcast(local, new IPAddress(new byte[] { 255, 255, 255, 0 })));
            return result;
        }

        public static IPAddress DirectedBroadcast(IPAddress address, IPAddress mask)
        {
            byte[] a = address.GetAddressBytes();
            byte[] m = mask.GetAddressBytes();
            if (a.Length != 4 || m.Length != 4) return null;
            var b = new byte[4];
            for (int i = 0; i < 4; i++) b[i] = (byte)(a[i] | ~m[i]);
            return new IPAddress(b);
        }
    }
}
