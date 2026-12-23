using System.Collections.Generic;
using System.IO;
using System.Linq;
using FitneFesat.Core;
using FitneFesat.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FitneFesat.EditorTools
{
    // Projeyi hazırlar (oyuncu ayarları, görsellerin içe aktarımı, sahne) ve deneme sürümü derler.
    // Komut satırından: Unity.exe -batchmode -projectPath . -executeMethod FitneFesat.EditorTools.ProjectSetup.SetupAndBuildWindows -quit
    public static class ProjectSetup
    {
        const string Root = "Assets/FitneVeFesat";
        const string ScenePath = Root + "/Sahneler/Ana.unity";
        const string ArtPath = Root + "/ArtLibrary.asset";
        const string WindowsExe = "Builds/Windows/FitneFesat.exe";

        [MenuItem("Fitne ve Fesat/Projeyi Hazırla")]
        public static void Setup()
        {
            ConfigurePlayer();
            ImportTextures();
            MobileArt.ConfigureLaunch();
            ImportAtlas();
            var art = CreateArtLibrary();
            CreateScene(art);
            AssetDatabase.SaveAssets();
            Debug.Log("Fitne&Fesat: proje hazır.");
        }

        [MenuItem("Fitne ve Fesat/Windows Denemesi Derle")]
        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsExe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows derlemesi başarısız: " + report.summary.result);
            Debug.Log($"Fitne&Fesat: Windows derlemesi hazır: {WindowsExe} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }

        public static void SetupAndBuildWindows()
        {
            Setup();
            BuildWindows();
        }

        const string AndroidApk = "Builds/Android/FitneFesat.apk";

        // Telefona doğrudan kurulacak APK (mağaza için ileride .aab gerekecek).
        // Komut satırından: Unity.exe -batchmode -buildTarget Android -projectPath . -executeMethod FitneFesat.EditorTools.ProjectSetup.SetupAndBuildAndroid -quit
        [MenuItem("Fitne ve Fesat/Android APK Derle")]
        public static void BuildAndroid()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(AndroidApk));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = AndroidApk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android derlemesi başarısız: " + report.summary.result);
            Debug.Log($"Fitne&Fesat: Android APK hazır: {AndroidApk} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }

        public static void SetupAndBuildAndroid()
        {
            Setup();
            BuildAndroid();
        }

        const string IosMinimumVersion = "15.0";
        const string IosProject = "Builds/iOS";

        // Xcode projesi çıkarır. Uygulama Mac'te Xcode ile derlenir; yapımcının Mac'i olmadığı için bu adım bulutta yapılır.
        // Komut satırından: Unity.exe -batchmode -buildTarget iOS -projectPath . -executeMethod FitneFesat.EditorTools.ProjectSetup.SetupAndBuildIos -quit
        // Bulut derleyicisi yapı numarasını -iosYapiNo <sayı> ile verir (TestFlight her yüklemede daha büyük bir sayı ister).
        [MenuItem("Fitne ve Fesat/iOS Xcode Projesi Çıkar")]
        public static void BuildIos()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-iosYapiNo");
            if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int buildNumber))
                PlayerSettings.iOS.buildNumber = buildNumber.ToString();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = IosProject,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("iOS derlemesi başarısız: " + report.summary.result);
            Debug.Log($"Fitne&Fesat: iOS Xcode projesi hazır: {IosProject} (yapı {PlayerSettings.iOS.buildNumber})");
        }

        public static void SetupAndBuildIos()
        {
            Setup();
            BuildIos();
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Fitne ve Fesat";
            PlayerSettings.productName = "Fitne&Fesat";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fitnefesat.oyun");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.fitnefesat.oyun");

            // Telefon: yalnız dikey.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.forceInternetPermission = true;

            // iOS: yalnız iPhone (iPad'de büyütülmüş iPhone görünümüyle açılır; mağaza iPad görüntüsü istemez).
            // Oyun yerel ağda oynandığı için Wi-Fi bağlantısı açık tutulur.
            // Yerel ağ izni metni ve öteki Info.plist anahtarları: IosBuildSettings.
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.iOS.targetOSVersionString = IosMinimumVersion;
            PlayerSettings.iOS.requiresPersistentWiFi = true;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            // Windows denemesi: telefon gibi dikey pencere, birden çok kopya yan yana çalışabilir.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.forceSingleInstance = false;
            PlayerSettings.usePlayerLog = true;
        }

        static void ImportTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Portreler", Root + "/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("FitneFesat_UI_Atlas.png")) continue; // Atlası kendi içe aktarma betiği böler.
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                if (path.StartsWith(MobileArt.Root))
                {
                    MobileArt.Import(importer);
                    continue;
                }
                bool portrait = path.Contains("/Portreler/");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = portrait;
                if (portrait)
                {
                    importer.filterMode = FilterMode.Trilinear;
                    importer.mipMapBias = -.6f;
                }
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = portrait ? 1024 : 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        static ArtLibrary CreateArtLibrary()
        {
            var art = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<ArtLibrary>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }

            art.headingFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/YaziTipleri/ElMessiri/ElMessiri-Bold.ttf");
            art.portraits = new Sprite[RoleInfo.All.Length];
            foreach (var role in RoleInfo.All)
            {
                string path = $"{Root}/Portreler/{RoleInfo.PortraitFolder(role)}/{RoleInfo.Key(role)}.png";
                art.portraits[(int)role] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (art.portraits[(int)role] == null) throw new BuildFailedException($"Fitne&Fesat: {RoleInfo.Name(role)} portresi yok ({path}).");
            }
            art.menuBackground = MobileArt.Load<Sprite>("ArkaPlanlar/bg_menu");
            art.nightBackground = MobileArt.Load<Sprite>("ArkaPlanlar/bg_night");
            art.morningBackground = MobileArt.Load<Sprite>("ArkaPlanlar/bg_morning");
            art.dayBackground = MobileArt.Load<Sprite>("ArkaPlanlar/bg_day");
            art.townEnd = MobileArt.Load<Sprite>("ArkaPlanlar/bg_end_town");
            art.plotEnd = MobileArt.Load<Sprite>("ArkaPlanlar/bg_end_plot");
            art.cannibalEnd = MobileArt.Load<Sprite>("ArkaPlanlar/bg_end_cannibal");
            art.drawEnd = MobileArt.Load<Sprite>("ArkaPlanlar/bg_end_draw");

            art.buttonWide = MobileArt.Load<Sprite>("Parcalar/btn_normal");
            art.buttonConfirm = MobileArt.Load<Sprite>("Parcalar/btn_confirm");
            art.buttonDanger = MobileArt.Load<Sprite>("Parcalar/btn_danger");
            art.buttonPressed = MobileArt.Load<Sprite>("Parcalar/btn_pressed");
            art.buttonCircle = MobileArt.Load<Sprite>("Parcalar/btn_round");
            art.panelVertical = MobileArt.Load<Sprite>("Parcalar/ui_scroll_panel");
            art.timerRing = MobileArt.Load<Sprite>("Parcalar/ui_timer_ring");
            art.titleFrame = MobileArt.Load<Sprite>("Parcalar/ui_logo_frame");
            art.cardFront = MobileArt.Load<Sprite>("Parcalar/ui_card_front");
            art.cardBack = MobileArt.Load<Sprite>("Parcalar/ui_card_back");
            art.plate = MobileArt.Load<Sprite>("Parcalar/ui_player_plate");
            art.deadPlate = MobileArt.Load<Sprite>("Parcalar/ui_player_plate_dead");
            art.jailedPlate = MobileArt.Load<Sprite>("Parcalar/ui_player_plate_jailed");
            art.badgeTown = MobileArt.Load<Sprite>("Parcalar/badge_town");
            art.badgePlot = MobileArt.Load<Sprite>("Parcalar/badge_plot");
            art.badgeNeutral = MobileArt.Load<Sprite>("Parcalar/badge_neutral");

            art.iconDeathPlot = MobileArt.Load<Sprite>("Simgeler/ic_death_plot");
            art.iconDeathShot = MobileArt.Load<Sprite>("Simgeler/ic_death_shot");
            art.iconDeathCannibal = MobileArt.Load<Sprite>("Simgeler/ic_death_cannibal");
            art.iconDeathExecute = MobileArt.Load<Sprite>("Simgeler/ic_death_execute");
            art.iconDeathRemorse = MobileArt.Load<Sprite>("Simgeler/ic_death_remorse");
            art.iconDeath = MobileArt.Load<Sprite>("Simgeler/ic_death");
            art.iconInnocent = MobileArt.Load<Sprite>("Simgeler/ic_innocent");
            art.iconSuspicious = MobileArt.Load<Sprite>("Simgeler/ic_suspicious");
            art.iconVisitor = MobileArt.Load<Sprite>("Simgeler/ic_visitor");
            art.iconProtected = MobileArt.Load<Sprite>("Simgeler/ic_protected");
            art.iconDistracted = MobileArt.Load<Sprite>("Simgeler/ic_distracted");
            art.iconJailed = MobileArt.Load<Sprite>("Simgeler/ic_jailed");
            art.iconVote = MobileArt.Load<Sprite>("Simgeler/ic_vote");
            art.iconVoteDouble = MobileArt.Load<Sprite>("Simgeler/ic_vote_double");
            art.iconAbstain = MobileArt.Load<Sprite>("Simgeler/ic_abstain");
            art.iconTime = MobileArt.Load<Sprite>("Simgeler/ic_time");
            art.iconSentence = MobileArt.Load<Sprite>("Simgeler/ic_sentence");
            art.iconTie = MobileArt.Load<Sprite>("Simgeler/ic_tie");
            art.iconOwner = MobileArt.Load<Sprite>("Simgeler/ic_owner");
            art.iconYou = MobileArt.Load<Sprite>("Simgeler/ic_you");
            art.iconReady = MobileArt.Load<Sprite>("Simgeler/ic_ready");
            art.iconNotReady = MobileArt.Load<Sprite>("Simgeler/ic_not_ready");
            art.iconJoin = MobileArt.Load<Sprite>("Simgeler/ic_join");
            art.iconLobby = MobileArt.Load<Sprite>("Simgeler/ic_lobby");
            art.iconBack = MobileArt.Load<Sprite>("Simgeler/ic_back");
            art.iconSettings = MobileArt.Load<Sprite>("Simgeler/ic_settings");
            art.iconSoundOn = MobileArt.Load<Sprite>("Simgeler/ic_sound_on");
            art.iconSoundOff = MobileArt.Load<Sprite>("Simgeler/ic_sound_off");
            art.iconNetOn = MobileArt.Load<Sprite>("Simgeler/ic_net_on");
            art.iconNetOff = MobileArt.Load<Sprite>("Simgeler/ic_net_off");
            art.iconHowto = MobileArt.Load<Sprite>("Simgeler/ic_howto");
            art.iconRules = MobileArt.Load<Sprite>("Simgeler/ic_rules");
            art.iconHost = MobileArt.Load<Sprite>("Simgeler/ic_host");
            art.iconName = MobileArt.Load<Sprite>("Simgeler/ic_name");
            art.iconExit = MobileArt.Load<Sprite>("Simgeler/ic_exit");

            // Mevcut atlasın başlık şeridi, ilerleme çubuğu ve gece eşyaları kullanılır.
            var atlas = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().ToDictionary(s => s.name);
            Sprite Get(string name)
            {
                if (atlas.TryGetValue(name, out var s)) return s;
                Debug.LogWarning($"Fitne&Fesat: atlasta {name} yok.");
                return null;
            }
            art.titleBanner = Get("ui_title_banner");
            art.progressFrame = Get("ui_progress_frame");
            art.iconKama = Get("icon_kama");
            art.iconMedicine = Get("icon_medicine");
            art.iconScale = Get("icon_scale");
            art.iconTelescope = Get("icon_telescope");
            art.iconBasket = Get("icon_basket");
            art.iconDrum = Get("icon_drum");
            art.iconKeys = Get("icon_keys");
            art.iconDocument = Get("icon_document");
            EditorUtility.SetDirty(art);
            return art;
        }

        const string AtlasPath = Root + "/UI/FitneFesat_UI_Atlas.png";

        // Uzayan parçaların kenar dilimleri (sol, alt, sağ, üst; atlas pikseli). Süslü köşeler korunur.
        static readonly Dictionary<string, Vector4> SliceBorders = new Dictionary<string, Vector4>
        {
            { "ui_button_wide", new Vector4(100, 90, 100, 90) },
            { "ui_panel_vertical", new Vector4(80, 215, 80, 215) },
            { "ui_progress_frame", new Vector4(80, 0, 80, 0) },
        };

        static void ImportAtlas()
        {
            // Atlası yapımcının içe aktarma betiği böler; ardından kenar dilimleri ve mobil sıkıştırma eklenir.
            FitneFesatAtlasImporter.ImportAtlas();
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects();
            foreach (var r in rects)
                if (SliceBorders.TryGetValue(r.name, out var border)) r.border = border;
            provider.SetSpriteRects(rects);
            provider.Apply();
            importer.SaveAndReimport();
        }

        static void CreateScene(ArtLibrary art)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Kamera", typeof(Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x10, 0x16, 0x2E, 0xFF);
            camGo.transform.position = new Vector3(0, 0, -10);

            var appGo = new GameObject("FitneFesat");
            var app = appGo.AddComponent<AppMain>();
            app.art = art;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
