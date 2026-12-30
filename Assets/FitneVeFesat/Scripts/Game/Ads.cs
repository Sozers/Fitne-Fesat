using System;
using UnityEngine;
#if UNITY_ANDROID || UNITY_IOS
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

namespace FitneFesat.Game
{
    // Reklamlar (Google AdMob). Şimdilik tek yer: lobide, ekranın üstünde küçük şerit (320×50).
    //
    // - Yalnız Android ve iOS'ta çalışır; Windows denemesinde reklam yoktur, yer de ayrılmaz.
    // - Oyun reklama bağlı değildir: internet yoksa, onay verilmezse ya da reklam gelmezse hiçbir şey beklenmez.
    // - Açılışta önce kişisel veri onayı sorulur (Avrupa'da Google'ın onay penceresi); izin varsa reklam yüklenir.
    // - Kimlikler AdIds içinde; şimdilik Google'ın deneme kimlikleri.
    public static class Ads
    {
        // Reklamlar açık mı. İlk mağaza sürümü (1.0.0) reklamsız çıkar: kitaplık başlatılmaz, onay ve
        // izleme (ATT) penceresi açılmaz, Info.plist'e izleme izni metni yazılmaz. AdMob hesabı açılıp
        // gerçek kimlikler AdIds'e yazılınca true yapılır (TASARIM.md, Reklam).
        public static readonly bool Enabled = false;

        // Şerit gösterilirken ekranın üstünden ayrılan yükseklik (piksel). Arayüz bunu SafeArea ile düşer.
        public static float TopReservePixels { get; private set; }

        // Ayrılan yer değişince (şerit geldi ya da gizlendi) arayüz yeniden yerleşir.
        public static event Action Changed;

        // Gizlilik seçenekleri düğmesi gösterilmeli mi (Avrupa'da onayı değiştirme hakkı).
        public static bool PrivacyOptionsRequired
        {
            get
            {
#if UNITY_ANDROID || UNITY_IOS
                return Enabled && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

#if UNITY_ANDROID || UNITY_IOS
        const int BannerWidthDp = 320;
        const int BannerHeightDp = 50;

        static bool started;
        static bool ready;
        static bool wantBanner;
        static BannerView banner;
        static bool bannerLoaded;
        static Rect placedFor;

        // Açılışta bir kez: onay, sonra reklam kitaplığının başlatılması.
        public static void Start()
        {
            if (started || !Enabled) return;
            started = true;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            // Onay ve başlatma geri çağrıları başka iş parçacığından gelebilir; Unity tarafı ana döngüde yapılır.
            ConsentInformation.Update(request, updateError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (updateError != null) Debug.Log("[Reklam] Onay bilgisi alınamadı: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (formError != null) Debug.Log("[Reklam] Onay penceresi: " + formError.Message);
                    if (!ConsentInformation.CanRequestAds()) return;
                    MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        ready = true;
                        if (wantBanner) CreateBanner();
                    }));
                }));
            }));
        }

        public static void ShowLobbyBanner()
        {
            if (!Enabled) return;
            wantBanner = true;
            if (!ready) return;
            if (banner == null) CreateBanner();
            else
            {
                Place();
                banner.Show();
                SetReserve(bannerLoaded);
            }
        }

        public static void HideBanner()
        {
            wantBanner = false;
            banner?.Hide();
            SetReserve(false);
        }

        public static void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.Log("[Reklam] Gizlilik seçenekleri: " + error.Message);
            });
        }

        // Güvenli alan değişirse (ekran dönmesi yok ama bölünmüş pencere olabilir) şerit yeniden konur.
        public static void Tick()
        {
            if (banner != null && wantBanner && Screen.safeArea != placedFor) Place();
        }

        static void CreateBanner()
        {
            var pos = Position();
            banner = new BannerView(AdIds.LobbyBanner, AdSize.Banner, pos.x, pos.y);
            banner.OnBannerAdLoaded += () =>
            {
                bannerLoaded = true;
                if (wantBanner) SetReserve(true);
                else banner?.Hide();
            };
            banner.OnBannerAdLoadFailed += error =>
            {
                Debug.Log("[Reklam] Şerit yüklenemedi: " + error.GetMessage());
            };
            placedFor = Screen.safeArea;
            banner.LoadAd(new AdRequest());
            if (!wantBanner) banner.Hide();
        }

        // Şerit güvenli alanın en üstünde, yatayda ortada durur (konum dp cinsindendir).
        static Vector2Int Position()
        {
            float scale = Mathf.Max(0.5f, MobileAds.Utils.GetDeviceScale());
            float topInsetPx = Screen.height - Screen.safeArea.yMax;
            int x = Mathf.Max(0, Mathf.RoundToInt((Screen.width / scale - BannerWidthDp) / 2f));
            int y = Mathf.Max(0, Mathf.RoundToInt(topInsetPx / scale));
            return new Vector2Int(x, y);
        }

        static void Place()
        {
            if (banner == null) return;
            placedFor = Screen.safeArea;
            var pos = Position();
            banner.SetPosition(pos.x, pos.y);
            if (TopReservePixels > 0f) SetReserve(true);
        }

        static void SetReserve(bool on)
        {
            float px = 0f;
            if (on)
            {
                float scale = Mathf.Max(0.5f, MobileAds.Utils.GetDeviceScale());
                px = Mathf.Ceil((BannerHeightDp + 4) * scale);
            }
            if (Mathf.Approximately(px, TopReservePixels)) return;
            TopReservePixels = px;
            Changed?.Invoke();
        }
#else
        public static void Start() { }
        public static void ShowLobbyBanner() { }
        public static void HideBanner() { }
        public static void ShowPrivacyOptions() { }
        public static void Tick() { }
#endif
    }

    // AdMob kimlikleri. Şimdilik Google'ın deneme kimlikleri: deneme reklamı gösterir, para kazandırmaz.
    // AdMob hesabı açılınca gerçek reklam birimi kimlikleri buraya, uygulama kimlikleri ProjectSetup.AdMobAppIds'e yazılır.
    // Kimlikler gizli değildir (uygulamanın içinde açıkça durur).
    public static class AdIds
    {
#if UNITY_IOS
        public const string LobbyBanner = "ca-app-pub-3940256099942544/2934735716";
#else
        public const string LobbyBanner = "ca-app-pub-3940256099942544/6300978111";
#endif
    }
}
