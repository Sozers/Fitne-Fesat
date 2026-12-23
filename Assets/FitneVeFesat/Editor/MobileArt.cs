using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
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
            bool icon = path.Contains("/Simgeler/");
            bool launcher = name.StartsWith("app_icon");
            bool button = name.StartsWith("btn_") && name != "btn_round";
            bool plate = name.StartsWith("ui_player_plate");
            bool cropped = button || plate;
            importer.textureType = launcher ? TextureImporterType.Default : TextureImporterType.Sprite;
            importer.npotScale = TextureImporterNPOTScale.None;
            // Dörtgen parçalarda mipmap, bazı hedeflerde sıkıştırmayı engeller.
            importer.mipmapEnabled = icon || name.StartsWith("badge_") || name == "btn_round" || name == "ui_timer_ring";
            importer.filterMode = importer.mipmapEnabled ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.mipMapBias = importer.mipmapEnabled ? -.6f : 0;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = !path.Contains("/ArkaPlanlar/") && (!launcher || name == "app_icon_fg");
            importer.maxTextureSize = icon ? 256 : name.StartsWith("badge_") || name == "btn_round" || name == "ui_timer_ring" ? 512 : 2048;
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
                    rect = button ? new Rect(36, 340, 1720, 344) : new Rect(36, 316, 1720, 392),
                    border = button ? new Vector4(224, 94, 224, 94) : new Vector4(430, 68, 340, 68)
                };
                provider.SetSpriteRects(new[] { sprite });
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(
                    new[] { new SpriteNameFileIdPair(name, id) });
                provider.Apply();
            }
            importer.SaveAndReimport();
        }

        // Sol, alt, sağ, üst. Uzun telefonlarda boş gökyüzü veya meydan uzar, desen ve kişiler korunur.
        static Vector4 Border(string name)
        {
            switch (name)
            {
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
