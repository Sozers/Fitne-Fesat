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
            CutTezhipIcons();
            ImportTextures();
            MobileArt.PackControls();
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

        [MenuItem("Fitne ve Fesat/Android APK Derle")]
        public static void BuildAndroid() => BuildAndroidPackage(AndroidApk, false);

        [MenuItem("Fitne ve Fesat/Android Deneme AAB Derle")]
        public static void BuildTestBundle()
        {
            if (PlayerSettings.Android.useCustomKeystore)
                throw new BuildFailedException("Deneme paketi için özel imzayı kapatın.");
            BuildAndroidPackage("Builds/Android/FitneFesat-Deneme.aab", true);
        }

        // Mağaza anahtarı yalnızca Unity'nin yerel Publishing Settings ekranında seçilir.
        // Eksik bilgilerde deneme imzasına sessizce dönme.
        [MenuItem("Fitne ve Fesat/Android Mağaza AAB Derle")]
        public static void BuildStoreBundle()
        {
            if (!PlayerSettings.Android.useCustomKeystore ||
                !File.Exists(PlayerSettings.Android.keystoreName) ||
                string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName) ||
                string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) ||
                string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                throw new BuildFailedException("Önce Publishing Settings bölümünde yükleme anahtarını ve parolaları ayarlayın.");
            BuildAndroidPackage("Builds/Android/FitneFesat-Magaza.aab", true);
        }

        // Komut satırından mağaza AAB'si (Araclar/android_magaza_aab.ps1 çağırır). Parolalar yalnız ortam
        // değişkenlerinden okunur ve projeye yazılmaz; anahtar ayarları derlemeden sonra eski haline döner.
        //   FF_ANAHTAR          yükleme anahtarının yolu (varsayılan Imza/yukleme.keystore)
        //   FF_ANAHTAR_ADI      anahtarın takma adı (varsayılan fitnefesat)
        //   FF_ANAHTAR_PAROLA   anahtar deposunun parolası
        //   FF_TAKMA_PAROLA     takma adın parolası (boşsa FF_ANAHTAR_PAROLA)
        // Sürüm kodu: -androidSurumKodu N (Google Play her yüklemede öncekinden büyük bir sayı ister).
        public static void BuildStoreBundleFromEnvironment()
        {
            string Env(string name, string fallback = null)
            {
                string v = System.Environment.GetEnvironmentVariable(name);
                return string.IsNullOrEmpty(v) ? fallback : v;
            }
            string keystore = Path.GetFullPath(Env("FF_ANAHTAR", "Imza/yukleme.keystore"));
            string storePass = Env("FF_ANAHTAR_PAROLA");
            if (!File.Exists(keystore))
                throw new BuildFailedException("Yükleme anahtarı bulunamadı: " + keystore);
            if (string.IsNullOrEmpty(storePass))
                throw new BuildFailedException("FF_ANAHTAR_PAROLA ortam değişkeni boş.");

            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-androidSurumKodu");
            int code = PlayerSettings.Android.bundleVersionCode;
            if (i >= 0 && i + 1 < args.Length && !int.TryParse(args[i + 1], out code))
                throw new BuildFailedException("-androidSurumKodu bir sayı olmalı.");

            bool oldUse = PlayerSettings.Android.useCustomKeystore;
            string oldStore = PlayerSettings.Android.keystoreName, oldAlias = PlayerSettings.Android.keyaliasName;
            int oldCode = PlayerSettings.Android.bundleVersionCode;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = Env("FF_ANAHTAR_ADI", "fitnefesat");
                PlayerSettings.Android.keyaliasPass = Env("FF_TAKMA_PAROLA", storePass);
                PlayerSettings.Android.bundleVersionCode = code;
                Debug.Log($"Fitne&Fesat: mağaza AAB'si, sürüm {PlayerSettings.bundleVersion}, sürüm kodu {code}");
                BuildAndroidPackage("Builds/Android/FitneFesat-Magaza.aab", true);
            }
            finally
            {
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keystoreName = oldStore;
                PlayerSettings.Android.keyaliasName = oldAlias;
                PlayerSettings.Android.useCustomKeystore = oldUse;
                PlayerSettings.Android.bundleVersionCode = oldCode;
            }
        }

        static void BuildAndroidPackage(string output, bool bundle)
        {
            // Android manifest adımları (AndroidLanPermissions, AndroidAdPermissions) yalnız etkin hedef Android iken
            // derlenir; değilse paket, oda bulma izinleri olmadan sessizce çıkar.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Etkin hedef Android değil. Komut satırında -buildTarget Android verin ya da Build Profiles içinden Android'e geçin.");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            bool previous = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Android derlemesi başarısız: " + report.summary.result);
                Debug.Log($"Fitne&Fesat: {output} hazır ({new FileInfo(output).Length / 1048576f:F1} MiB)");
            }
            finally { EditorUserBuildSettings.buildAppBundle = previous; }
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
            PlayerSettings.companyName = "Mysterious Cengaver";
            PlayerSettings.productName = "Fitne&Fesat";
            ConfigureAdMob();
            PlayerSettings.bundleVersion = "1.0.0";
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

        // AdMob uygulama kimlikleri. Şimdilik Google'ın deneme kimlikleri; AdMob hesabı açılınca
        // gerçekleri buraya, reklam birimi kimlikleri Ads.cs içindeki AdIds'e yazılır. Kimlikler gizli değildir.
        const string AdMobAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        const string AdMobIosAppId = "ca-app-pub-3940256099942544~1458002511";

        // Eklentinin ayar dosyası (Assets/GoogleMobileAds/Resources) eklentinin içinde gizli bir sınıftır;
        // kimlikler alan adlarıyla yazılır.
        static void ConfigureAdMob()
        {
            var type = System.Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            var load = type?.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (!(load?.Invoke(null, null) is ScriptableObject settings))
            {
                Debug.LogWarning("Fitne&Fesat: AdMob eklentisi bulunamadı, reklam ayarları yazılmadı.");
                return;
            }
            var so = new SerializedObject(settings);
            so.FindProperty("adMobAndroidAppId").stringValue = AdMobAndroidAppId;
            so.FindProperty("adMobIOSAppId").stringValue = AdMobIosAppId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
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
            art.tabTown = MobileArt.Load<Sprite>("Telefon/tab_town");
            art.tabRole = MobileArt.Load<Sprite>("Telefon/tab_role");
            art.tabLog = MobileArt.Load<Sprite>("Telefon/tab_log");
            art.tabCodex = MobileArt.Load<Sprite>("Telefon/tab_codex");
            art.phaseDay = MobileArt.Load<Sprite>("Telefon/ic_phase_day");
            art.phaseNight = MobileArt.Load<Sprite>("Telefon/ic_phase_night");
            art.smallButton = MobileArt.Load<Sprite>("Telefon/btn_small");
            art.bottomBand = MobileArt.Load<Sprite>("Telefon/ui_bottom_bar");
            art.dialog = MobileArt.Load<Sprite>("Telefon/ui_dialog");
            art.selectFrame = MobileArt.Load<Sprite>("Telefon/ui_select_frame");
            art.voteSeal = MobileArt.Load<Sprite>("Telefon/ui_vote_seal");
            art.noteRibbon = MobileArt.Load<Sprite>("Telefon/ui_note_tag");
            art.jailBars = MobileArt.Load<Sprite>("Telefon/ui_jail_bars");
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
            Sprite Tezhip(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{TezhipDir}/{name}.png");
            art.tezhipAtes = Tezhip("ates");
            art.tezhipMektup = Tezhip("mektup");
            art.tezhipHancer = Tezhip("hancer");
            art.tezhipHalka = Tezhip("halka");
            art.tezhipKapi = Tezhip("kapi");
            art.titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/ElMessiri.ttf");
            art.bodyFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Alegreya.ttf");
            if (art.titleFont == null || art.bodyFont == null) Debug.LogWarning("Fitne&Fesat: yazı tipleri bulunamadı.");
            art.studioLogo = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/UI/Giris/mysterious_cengaver.jpg");
            if (art.studioLogo == null) Debug.LogWarning("Fitne&Fesat: stüdyo logosu bulunamadı.");
            EditorUtility.SetDirty(art);
            return art;
        }

        // ------------------------------------------------------------ Tezhip simgeleri

        const string TezhipSource = Root + "/UI/Kaynak/Tezhip_Ikon_Seti.png";
        const string TezhipDir = Root + "/UI/Tezhip";

        // Simge sayfası 3 × 2 düzende 6 simgedir. Hilal ve yıldız alınmaz (amblem kullanılmaz kararı).
        static readonly string[,] TezhipNames =
        {
            { "ates", null, "mektup" },
            { "hancer", "halka", "kapi" },
        };

        // Beyaz zemin kenardan başlayan doldurmayla şeffaflaşır, kenarlar yumuşatılır, simge kendi boyutuna kırpılır.
        static void CutTezhipIcons()
        {
            if (!File.Exists(TezhipSource)) return;
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            sheet.LoadImage(File.ReadAllBytes(TezhipSource));
            Directory.CreateDirectory(TezhipDir);

            int cols = TezhipNames.GetLength(1), rows = TezhipNames.GetLength(0);
            int cw = sheet.width / cols, ch = sheet.height / rows;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    string name = TezhipNames[r, c];
                    if (name == null) continue;
                    // Görselin üst satırı dokunun üstündedir (Unity'de y aşağıdan başlar).
                    var pixels = sheet.GetPixels(c * cw, (rows - 1 - r) * ch, cw, ch);
                    var cut = RemoveWhite(pixels, cw, ch, out var bounds);
                    if (bounds.width <= 0) continue;
                    const int pad = 8;
                    int x0 = Mathf.Max(0, bounds.xMin - pad), y0 = Mathf.Max(0, bounds.yMin - pad);
                    int x1 = Mathf.Min(cw, bounds.xMax + pad), y1 = Mathf.Min(ch, bounds.yMax + pad);
                    var icon = new Texture2D(x1 - x0, y1 - y0, TextureFormat.RGBA32, false);
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                            icon.SetPixel(x - x0, y - y0, cut[y * cw + x]);
                    icon.Apply();
                    File.WriteAllBytes($"{TezhipDir}/{name}.png", icon.EncodeToPNG());
                    Object.DestroyImmediate(icon);
                }
            }
            Object.DestroyImmediate(sheet);
            AssetDatabase.Refresh();
        }

        static bool IsPaper(Color p)
        {
            float min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
            float max = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
            return min > 0.86f && max - min < 0.09f;
        }

        static Color[] RemoveWhite(Color[] px, int w, int h, out RectInt bounds)
        {
            var bg = new bool[px.Length];
            var stack = new Stack<int>();
            for (int x = 0; x < w; x++) { stack.Push(x); stack.Push((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { stack.Push(y * w); stack.Push(y * w + w - 1); }
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                if (bg[i] || !IsPaper(px[i])) continue;
                bg[i] = true;
                int x = i % w, y = i / w;
                if (x > 0) stack.Push(i - 1);
                if (x < w - 1) stack.Push(i + 1);
                if (y > 0) stack.Push(i - w);
                if (y < h - 1) stack.Push(i + w);
            }

            var outPx = new Color[px.Length];
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    var p = px[i];
                    // Kapalı kalan saf beyaz boşluklar da (halkanın ortası gibi) şeffaflaşır.
                    float min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
                    if (bg[i] || (min > 0.96f && Mathf.Max(p.r, Mathf.Max(p.g, p.b)) - min < 0.04f))
                    {
                        outPx[i] = new Color(p.r, p.g, p.b, 0f);
                        continue;
                    }
                    // Zemine komşu açık renkli kenar pikselleri yarı saydam olur (yumuşak kenar).
                    bool edge = (x > 0 && bg[i - 1]) || (x < w - 1 && bg[i + 1]) || (y > 0 && bg[i - w]) || (y < h - 1 && bg[i + w]);
                    float a = edge ? Mathf.Clamp01((1f - min) / 0.35f) : 1f;
                    outPx[i] = new Color(p.r, p.g, p.b, a);
                    if (a > 0.1f)
                    {
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                    }
                }
            }
            bounds = maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            return outPx;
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
