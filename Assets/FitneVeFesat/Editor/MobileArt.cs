using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.U2D;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace FitneFesat.EditorTools
{
    // PNG'ler özgün boyutlarını korur. Düğme ve plakalardaki şeffaf payı yalnız sprite dikdörtgeninden çıkar.
    static class MobileArt
    {
        public const string Root = "Assets/FitneVeFesat/UI/Arayuz/";

        public static void Import(TextureImporter importer)
        {
            string path = importer.assetPath;
            string name = Path.GetFileNameWithoutExtension(path);
            bool phone = path.Contains("/Telefon/");
            bool icon = path.Contains("/Simgeler/") || name.StartsWith("tab_") || name.StartsWith("ic_phase_");
            bool launcher = name.StartsWith("app_icon");
            bool button = name.StartsWith("btn_") && name != "btn_round";
            bool plate = name.StartsWith("ui_player_plate");
            bool cropped = button || plate || phone;
            importer.textureType = launcher ? TextureImporterType.Default : TextureImporterType.Sprite;
            importer.npotScale = TextureImporterNPOTScale.None;
            // Dörtgen parçalarda mipmap, bazı hedeflerde sıkıştırmayı engeller.
            importer.mipmapEnabled = icon || name.StartsWith("badge_") || name == "btn_round" || name == "ui_timer_ring";
            importer.filterMode = importer.mipmapEnabled ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.mipMapBias = importer.mipmapEnabled ? -.6f : 0;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = !path.Contains("/ArkaPlanlar/") && (!launcher || name == "app_icon_fg");
            importer.maxTextureSize = icon ? 256 : phone ? (name == "ui_dialog" || name == "ui_bottom_bar" ? 1024 : 512)
                : name.StartsWith("badge_") || name == "btn_round" || name == "ui_timer_ring" ? 512 : 2048;
            importer.textureCompression = launcher ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (!launcher)
            {
                importer.spriteImportMode = cropped ? SpriteImportMode.Multiple : SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.spriteBorder = Border(name);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);
            }
            if (cropped)
            {
                var factories = new SpriteDataProviderFactories();
                factories.Init();
                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var existing = provider.GetSpriteRects().FirstOrDefault(s => s.name == name);
                var id = existing == null ? GUID.Generate() : existing.spriteID;
                var sprite = new SpriteRect
                {
                    name = name, spriteID = id, alignment = SpriteAlignment.Center, pivot = new Vector2(.5f, .5f),
                    rect = phone ? ContentRect(path) : button ? new Rect(36, 340, 1720, 344) : new Rect(36, 316, 1720, 392),
                    border = phone ? Border(name) : button ? new Vector4(224, 94, 224, 94) : new Vector4(430, 68, 340, 68)
                };
                provider.SetSpriteRects(new[] { sprite });
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(
                    new[] { new SpriteNameFileIdPair(name, id) });
                provider.Apply();
            }
            importer.SaveAndReimport();
        }

        // Farklı tuval ölçülerinde şeffaf payı sprite'ın dokunma alanından çıkar.
        static Rect ContentRect(string path)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path))) throw new BuildFailedException(path);
                int w = texture.width, h = texture.height, x0 = w, y0 = h, x1 = 0, y1 = 0;
                var pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i].a < 80) continue;
                    int x = i % w, y = i / w;
                    x0 = Mathf.Min(x0, x);
                    y0 = Mathf.Min(y0, y);
                    x1 = Mathf.Max(x1, x);
                    y1 = Mathf.Max(y1, y);
                }
                if (x1 <= x0 || y1 <= y0) throw new BuildFailedException("Boş görsel: " + path);
                return Rect.MinMaxRect(Mathf.Max(x0 - 4, 0), Mathf.Max(y0 - 4, 0), Mathf.Min(x1 + 5, w), Mathf.Min(y1 + 5, h));
            }
            finally { Object.DestroyImmediate(texture); }
        }

        public static void PackControls()
        {
            const string path = Root + "Telefon.spriteatlasv2";
            var atlas = new SpriteAtlasAsset();
            atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(Root + "Telefon"),
                AssetDatabase.LoadAssetAtPath<DefaultAsset>(Root + "Simgeler") });
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            var pack = importer.packingSettings;
            pack.enableRotation = false;
            pack.enableTightPacking = false;
            pack.padding = 4;
            importer.packingSettings = pack;
            importer.includeInBuild = true;
            importer.SaveAndReimport();
        }

        // Sol, alt, sağ, üst. Uzun telefonlarda boş gökyüzü veya meydan uzar, desen ve kişiler korunur.
        static Vector4 Border(string name)
        {
            switch (name)
            {
                case "btn_small": return new Vector4(160, 140, 160, 140);
                case "ui_bottom_bar": return new Vector4(48, 28, 48, 92);
                case "ui_dialog": return new Vector4(230, 200, 230, 290);
                case "ui_select_frame": return new Vector4(275, 270, 275, 270);
                case "ui_note_tag": return new Vector4(168, 36, 168, 36);
                case "bg_menu": return new Vector4(120, 1260, 120, 268);
                case "bg_night": return new Vector4(112, 668, 112, 510);
                case "bg_morning": return new Vector4(112, 490, 112, 860);
                case "bg_day": return new Vector4(140, 560, 140, 640);
                case "bg_end_cannibal": return new Vector4(112, 890, 112, 425);
                case "bg_end_draw":
                case "bg_end_plot":
                case "bg_end_town": return new Vector4(112, 630, 112, 680);
                case "ui_scroll_panel": return new Vector4(252, 300, 252, 300);
                default: return Vector4.zero;
            }
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + path + ".png");
            if (asset == null) throw new BuildFailedException("Görsel yüklenemedi: " + path);
            return asset;
        }

        public static void ConfigureLaunch()
        {
            var icon = Load<Texture2D>("Uygulama/app_icon");
            var foreground = Load<Texture2D>("Uygulama/app_icon_fg");
            var background = Load<Texture2D>("Uygulama/app_icon_bg");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
                {
                    var slots = PlayerSettings.GetPlatformIcons(target, kind);
                    foreach (var slot in slots)
                    {
                        if (target == NamedBuildTarget.Android && slot.maxLayerCount >= 2)
                            slot.SetTextures(background, foreground);
                        else
                            slot.SetTexture(icon);
                    }
                    PlayerSettings.SetPlatformIcons(target, kind, slots);
                }
            }
            var splash = Load<Sprite>("Uygulama/splash");
            PlayerSettings.SplashScreen.background = splash;
            PlayerSettings.SplashScreen.backgroundPortrait = splash;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.overlayOpacity = 0;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
        }
    }
}
