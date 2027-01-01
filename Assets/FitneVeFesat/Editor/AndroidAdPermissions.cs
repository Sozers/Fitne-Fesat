#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEditor.Build;

namespace FitneFesat.EditorTools
{
    // Reklamlar kapalıyken (Ads.Enabled = false) reklam kitaplığının kendiliğinden eklediği reklam kimliği
    // izinlerini ve açılışta çalışan parçasını paketten çıkarır. Böylece Google Play'deki "reklam yok,
    // reklam kimliği kullanılmıyor" beyanı paketle aynı olur. Reklamlar açılınca hiçbir şey çıkarılmaz.
    public class AndroidAdPermissions : IPostGenerateGradleAndroidProject
    {
        static readonly string[] Permissions =
        {
            "com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID",
            "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS",
        };
        const string InitProvider = "com.google.android.gms.ads.MobileAdsInitProvider";

        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        const string ToolsNs = "http://schemas.android.com/tools";

        public int callbackOrder => 100;

        // path: unityLibrary klasörü. Çıkarma kuralı uygulamanın kendi manifestinde (launcher) durmalı;
        // bütün kitaplıkların manifestlerine yalnız oradan söz geçer.
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (FitneFesat.Game.Ads.Enabled) return;

            string manifestPath = Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
                throw new BuildFailedException("Android uygulama manifesti bulunamadı: " + manifestPath);

            var doc = new XmlDocument();
            doc.Load(manifestPath);
            var manifest = doc.DocumentElement;
            manifest.SetAttribute("xmlns:tools", ToolsNs);
            foreach (var permission in Permissions) AddRemoval(doc, manifest, "uses-permission", permission);
            if (manifest.SelectSingleNode("application") is XmlElement application)
                AddRemoval(doc, application, "provider", InitProvider);
            doc.Save(manifestPath);
        }

        static void AddRemoval(XmlDocument doc, XmlElement parent, string element, string name)
        {
            var node = doc.CreateElement(element);
            node.SetAttribute("name", AndroidNs, name);
            node.SetAttribute("node", ToolsNs, "remove");
            parent.AppendChild(node);
        }
    }
}
#endif
