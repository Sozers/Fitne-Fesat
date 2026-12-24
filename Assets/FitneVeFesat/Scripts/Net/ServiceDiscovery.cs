using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace FitneFesat.Net
{
    // Oda ilanı ve arama bağımsızdır. Oda kuran oyuncu Oyna ekranından ayrılınca yalnız arama biter.
    static class ServiceDiscovery
    {
        const string Type = "_fitnefesat._tcp.";
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void FFAdvertise(string type, string name, int port);
        [DllImport("__Internal")] static extern void FFBrowse(string type);
        [DllImport("__Internal")] static extern string FFRooms();
        [DllImport("__Internal")] static extern void FFStopBrowse();
        [DllImport("__Internal")] static extern void FFStopAdvertise();
#elif UNITY_ANDROID && !UNITY_EDITOR
        const string Plugin = "com.fitnefesat.oyun.RoomServices";
        static void Invoke(string method, params object[] args)
        {
            using (var service = new AndroidJavaClass(Plugin))
                service.CallStatic(method, args);
        }
#endif
        static bool browsing;
        static bool advertising;

        public static void Publish(string name, int port)
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                FFAdvertise(Type, name, port);
#elif UNITY_ANDROID && !UNITY_EDITOR
                Invoke("advertise", UnityEngine.Android.AndroidApplication.currentContext, Type, name, port);
#endif
                advertising = true;
            }
            catch (Exception e) { Debug.LogWarning("Oda ilanı kullanılamadı: " + e.Message); }
        }

        public static void Browse()
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                FFBrowse(Type);
#elif UNITY_ANDROID && !UNITY_EDITOR
                Invoke("browse", UnityEngine.Android.AndroidApplication.currentContext, Type);
#endif
                browsing = true;
            }
            catch (Exception e) { Debug.LogWarning("Oda taraması kullanılamadı: " + e.Message); }
        }

        public static string Snapshot()
        {
            if (!browsing) return "";
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                return FFRooms() ?? "";
#elif UNITY_ANDROID && !UNITY_EDITOR
                using (var service = new AndroidJavaClass(Plugin))
                    return service.CallStatic<string>("rooms") ?? "";
#else
                return "";
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning("Oda listesi alınamadı: " + e.Message);
                StopBrowse();
                return "";
            }
        }

        public static void StopBrowse()
        {
            if (!browsing) return;
            browsing = false;
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                FFStopBrowse();
#elif UNITY_ANDROID && !UNITY_EDITOR
                Invoke("stopBrowse");
#endif
            }
            catch (Exception e) { Debug.LogWarning("Tarama kapatılamadı: " + e.Message); }
        }

        public static void StopPublish()
        {
            if (!advertising) return;
            advertising = false;
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                FFStopAdvertise();
#elif UNITY_ANDROID && !UNITY_EDITOR
                Invoke("stopAdvertise");
#endif
            }
            catch (Exception e) { Debug.LogWarning("Oda ilanı kapatılamadı: " + e.Message); }
        }
    }
}
