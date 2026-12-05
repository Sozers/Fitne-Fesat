#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace FitneFesat.EditorTools
{
    // Android derlemesinde yerel ağda oda bulmak için gereken izinleri Unity'nin manifestine ekler.
    // Çoklu yayın kilidi (LanSupport) CHANGE_WIFI_MULTICAST_STATE ister; kullanıcıya sorulmayan bir izindir.
    // Ayrı bir manifest şablonu ya da eklenti yerine bu yol seçildi: Unity ve Gradle sürümüne bağlı değildir.
    public class AndroidLanPermissions : IPostGenerateGradleAndroidProject
    {
        static readonly string[] Permissions =
        {
            "android.permission.INTERNET",
            "android.permission.ACCESS_NETWORK_STATE",
            "android.permission.ACCESS_WIFI_STATE",
            "android.permission.CHANGE_WIFI_MULTICAST_STATE",
        };

        const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 0;

        // path: Gradle projesindeki unityLibrary klasörü.
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("Fitne&Fesat: Android manifesti bulunamadı: " + manifestPath);
                return;
            }

            var doc = new XmlDocument();
            doc.Load(manifestPath);
            var manifest = doc.DocumentElement;
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("android", AndroidNs);

            foreach (var permission in Permissions)
            {
                if (manifest.SelectSingleNode($"uses-permission[@android:name='{permission}']", ns) != null) continue;
                var node = doc.CreateElement("uses-permission");
                node.SetAttribute("name", AndroidNs, permission);
                manifest.PrependChild(node);
            }
            doc.Save(manifestPath);
        }
    }
}
#endif
