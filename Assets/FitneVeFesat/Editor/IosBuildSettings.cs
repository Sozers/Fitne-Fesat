#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace FitneFesat.EditorTools
{
    // iOS derlemesinde Xcode projesinin Info.plist dosyasına oyunun gerektirdiği anahtarları yazar.
    public static class IosBuildSettings
    {
        // iPhone, uygulama yerel ağa ilk kez eriştiğinde bu metinle izin sorar.
        // İzin verilmezse odalar bulunamaz ve odaya bağlanılamaz.
        const string LocalNetworkReason =
            "Fitne&Fesat, aynı Wi-Fi ağındaki arkadaşlarının telefonlarıyla oda kurmak ve odaya katılmak için yerel ağı kullanır.";

        // İzleme izni (ATT). Pencereyi Google'ın onay aracı (UMP) gösterir; AdMob panelinde
        // "IDFA açıklama mesajı" açıksa önce kendi açıklamasını, ardından iPhone'un izin penceresini açar.
        // İzin verilmezse reklam kimliği gönderilmez, oyun aynı şekilde çalışır.
        const string TrackingReason =
            "Fitne&Fesat ücretsizdir ve lobideki reklamlarla desteklenir. İzin verirsen sana daha ilgili reklamlar gösterilir; izin vermesen de oyun aynı şekilde çalışır.";

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;

            root.SetString("NSLocalNetworkUsageDescription", LocalNetworkReason);
            // Reklam kapalıyken izleme izni istenmez; anahtar da yazılmaz (kullanılmayan izin metni incelemede soru doğurur).
            if (FitneFesat.Game.Ads.Enabled) root.SetString("NSUserTrackingUsageDescription", TrackingReason);
            else root.values.Remove("NSUserTrackingUsageDescription");
            const string service = "_fitnefesat._tcp";
            var services = root.values.TryGetValue("NSBonjourServices", out var value)
                ? value.AsArray() : root.CreateArray("NSBonjourServices");
            if (!services.values.Exists(s => s.AsString() == service)) services.AddString(service);
            // Oyunun dili Türkçe; sistemin uygulama adına gösterdiği metinler de Türkçe olur.
            root.SetString("CFBundleDevelopmentRegion", "tr");
            // Oyun yalnız düz TCP/UDP kullanır, şifreleme içermez; TestFlight'a her yüklemede
            // "ihracat uyumu" sorusu sorulmasın.
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);

            plist.WriteToFile(plistPath);

            // İzin penceresinin çerçevesi; eski iOS'ta bulunmasa da uygulama açılsın diye zayıf bağlanır.
            string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", true);
            project.WriteToFile(projectPath);
        }
    }
}
#endif
