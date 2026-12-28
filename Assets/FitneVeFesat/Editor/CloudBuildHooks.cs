#if UNITY_CLOUD_BUILD
using UnityEditor;

namespace FitneFesat.EditorTools
{
    // Unity Build Automation (bulut derlemesi) için. Hedef ayarlarında
    // "Pre-export method name" alanına FitneFesat.EditorTools.CloudBuildHooks.PreExport yazılır.
    // Yalnız bulutta derlenir; yerel derlemeler bu dosyayı görmez.
    public static class CloudBuildHooks
    {
        // TestFlight her yüklemede öncekinden büyük bir yapı numarası ister.
        // Bulutun derleme sayacı her derlemede bir artar; yapı numarası olarak o kullanılır.
        public static void PreExport(UnityEngine.CloudBuild.BuildManifestObject manifest)
        {
            string number = manifest.GetValue("buildNumber", "1");
            PlayerSettings.iOS.buildNumber = number;
            UnityEngine.Debug.Log("Fitne&Fesat: bulut derlemesi, iOS yapı numarası " + number);
        }
    }
}
#endif
