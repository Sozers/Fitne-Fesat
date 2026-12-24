using System;
using System.Collections.Generic;
using System.Linq;
using FitneFesat.Core;
using FitneFesat.Net;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FitneFesat.Game
{
    // Uygulamanın tek sahnesindeki ana nesne: menü, lobi ve oyun ekranları, ağ bağlantısı.
    //
    // Deneme için komut satırı (Windows):
    //   -ad <isim>        oyuncu adı
    //   -oda-kur          açılışta oda kur
    //   -katil <adres>    açılışta bu adrese katıl (ör. 127.0.0.1)
    //   -pencere x,y      pencereyi ekranda bu konuma taşı
    //
    // Yalnız geliştirme sınaması için (oyunun parçası değildir):
    //   -otomatik         bu kopya seçimlerini rastgele yapar; oyun bitince kapanır
    //   -otomatik-basla N oda sahibi N oyuncu olunca oyunu kendisi başlatır
    //   -hizli            süreler kısalır (oda sahibinde)
    //   -ekran-goruntusu <klasör>  her ekran değişiminde görüntü kaydeder
    public class AppMain : MonoBehaviour
    {
        enum Page { Menu, Lobby, Game }

        public ArtLibrary art;

        Page page = Page.Menu;
        HostSession host;
        GameClient client;
        readonly RoomFinder finder = new RoomFinder();
        bool isHost;
        LobbyView lobby;
        PlayerView view;
        float viewAt;
        string viewKey = "";
        string message = "";
        bool dirty = true;
        string playerName = "";

        // Arayüz
        RectTransform root;
        RectTransform pageRoot;
        RectTransform overlayRoot;
        Image background;
        Image sceneArt;
        Image sceneShade;
        RectTransform timerFill;
        GameObject timerFrame;
        Text phaseText;
        Text timerText;
        RectTransform body;
        ScrollRect bodyScroll;
        RectTransform roomsBox;
        InputField nameInput;
        InputField addressInput;
        Text menuMessage;
        string roomsKey;
        float nextRoomsCheck;
        Page builtPage = (Page)(-1);

        // Geçişler: sayfa ya da aşama değişince ekran kararır, yeni ekran aydınlanarak gelir.
        Image curtain;
        bool transitioning;
        string shownKey;
        const float FadeOutSeconds = 0.18f;
        const float FadeInSeconds = 0.35f;
        Coroutine overlayFade;

        // Ölümü daha önce gösterilmiş oyuncular; yeni ölenlerin portresi canlandırılır.
        readonly HashSet<int> knownDead = new HashSet<int>();

        // Geliştirme sınaması
        bool autoPlay;
        bool joinByDiscovery;
        bool fast;
        int autoStartCount = 6;
        bool autoStarted;
        string autoActed = "";
        string loggedPhase = "";
        readonly System.Random autoRng = new System.Random(Environment.TickCount);
        string shotDir;
        int shotIndex;
        bool roleShotTaken;
        string renderedPhase = "";

        const string PrefName = "oyuncu_adi";
        const string PrefAddress = "son_adres";

        // ------------------------------------------------------------ Yaşam döngüsü

        void Awake()
        {
            if (art != null)
            {
                Ui.ButtonSprite = art.buttonWide;
                Ui.PanelSprite = art.panelVertical;
                Ui.ProgressSprite = art.progressFrame;
                Ui.BadgeSprite = art.badgeShield;
                Ui.BannerSprite = art.titleBanner;
                Ui.TitleFont = art.titleFont;
                Ui.BodyFont = art.bodyFont;
            }
            Application.targetFrameRate = 30;
            Application.runInBackground = true;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            playerName = PlayerPrefs.GetString(PrefName, "");
            Sfx.Init(gameObject);
            BuildCanvas();
            ShowStudioIntro();
        }

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            string argName = Arg(args, "-ad");
            if (!string.IsNullOrEmpty(argName)) playerName = argName;
            autoPlay = args.Contains("-otomatik");
            fast = args.Contains("-hizli");
            shotDir = Arg(args, "-ekran-goruntusu");
            if (int.TryParse(Arg(args, "-otomatik-basla"), out int n)) autoStartCount = n;

            string pos = Arg(args, "-pencere");
            if (!string.IsNullOrEmpty(pos))
            {
                var parts = pos.Split(',');
                if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                    UnityEngine.Screen.MoveMainWindowTo(UnityEngine.Screen.mainWindowDisplayInfo, new Vector2Int(x, y));
            }

            finder.Start();
            if (args.Contains("-oda-kur")) CreateRoom();
            else
            {
                // "-katil kesif": telefondaki gibi yerel ağda ilk bulunan odaya katıl; başka değer adrestir.
                string join = Arg(args, "-katil");
                if (join == "kesif") joinByDiscovery = true;
                else if (!string.IsNullOrEmpty(join)) JoinRoom(join, NetConfig.TcpPort, true);
            }
        }

        static string Arg(string[] args, string key)
        {
            int i = Array.IndexOf(args, key);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        void Update()
        {
            host?.Tick(Time.realtimeSinceStartup);
            ReadClient();

            if (page == Page.Menu && Time.realtimeSinceStartup >= nextRoomsCheck)
            {
                nextRoomsCheck = Time.realtimeSinceStartup + 0.5f;
                RefreshRooms();
                if (joinByDiscovery)
                {
                    var found = finder.Rooms().FirstOrDefault();
                    if (found != null)
                    {
                        joinByDiscovery = false;
                        Debug.Log($"[Fitne&Fesat] {playerName} odayı ağda buldu: {found.Name} ({found.Address}:{found.Port})");
                        JoinRoom(found.Address, found.Port, true);
                    }
                }
            }

            if (dirty && !transitioning)
            {
                if (shownKey != null && ScreenKey() != shownKey && curtain != null)
                {
                    StartCoroutine(Transition());
                }
                else
                {
                    dirty = false;
                    Render();
                    shownKey = ScreenKey();
                    Shot();
                }
            }

            UpdateTimer();
            Ads.Tick();

            // Android'de geri tuşu Esc olarak gelir.
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !transitioning) HandleBack();
        }

        // Ekranın kimliği: sayfa ve oyundaysa tur ile aşama. Değişince geçiş yapılır;
        // aynı ekrandaki güncellemeler (yeni oyuncu, oy sayısı) geçişsiz çizilir.
        string ScreenKey()
        {
            return page == Page.Game && view != null ? $"oyun-{view.round}-{view.phase}" : page.ToString();
        }

        System.Collections.IEnumerator Transition()
        {
            transitioning = true;
            curtain.gameObject.SetActive(true);
            yield return FadeCurtain(0f, 1f, FadeOutSeconds);
            dirty = false;
            Render();
            shownKey = ScreenKey();
            yield return FadeCurtain(1f, 0f, FadeInSeconds);
            curtain.gameObject.SetActive(false);
            transitioning = false;
            Shot();
        }

        System.Collections.IEnumerator FadeCurtain(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetCurtain(Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            SetCurtain(to);
        }

        void SetCurtain(float alpha)
        {
            var c = curtain.color;
            curtain.color = new Color(c.r, c.g, c.b, alpha);
        }

        void OnApplicationQuit()
        {
            Shutdown();
        }

        void OnDestroy()
        {
            Shutdown();
        }

        void Shutdown()
        {
            client?.Close();
            client = null;
            host?.Stop();
            host = null;
            finder.Stop();
        }

        // ------------------------------------------------------------ Ağ

        void CreateRoom()
        {
            if (!SaveName()) return;
            try
            {
                host = new HostSession();
                if (fast)
                {
                    host.Balance.FirstDaySeconds = 9f;   // Ekran görüntüsü sırası (rol kartı, roller, not) için yeterli süre.
                    host.Balance.NightSeconds = 3f;
                    host.Balance.MorningSeconds = 1f;
                    host.Balance.DiscussionSeconds = 2f;
                    host.Balance.VotingSeconds = 3f;
                    host.Balance.DefenseSeconds = 1.5f;
                    host.Balance.JudgementSeconds = 2.5f;
                    host.Balance.LastWordsSeconds = 1.5f;
                    host.Balance.ExecutionSeconds = 2f;
                    host.Balance.VotingResumeMinSeconds = 2f;
                }
                host.Start($"{playerName} odası");
                ConnectClient("127.0.0.1", host.Port, host.Token);
            }
            catch (Exception e)
            {
                host?.Stop();
                host = null;
                ShowMenu("Oda kurulamadı: " + e.Message);
            }
        }

        void JoinRoom(string address, int port, bool fromArgs = false)
        {
            if (!fromArgs && !SaveName()) return;
            if (string.IsNullOrWhiteSpace(playerName)) playerName = "Oyuncu";
            try
            {
                ConnectClient(address.Trim(), port, "");
                PlayerPrefs.SetString(PrefAddress, address.Trim());
            }
            catch (Exception e)
            {
                ShowMenu(e.Message);
            }
        }

        void ConnectClient(string address, int port, string token)
        {
            client = new GameClient();
            client.Connect(address, port);
            client.Send(PacketTypes.Hello, new Hello { name = playerName, token = token });
            finder.Stop();
            message = "";
        }

        bool SaveName()
        {
            if (nameInput != null) playerName = nameInput.text.Trim();
            if (string.IsNullOrEmpty(playerName))
            {
                ShowMenu("Önce adını yaz.");
                return false;
            }
            PlayerPrefs.SetString(PrefName, playerName);
            return true;
        }

        void Leave(string why = "")
        {
            client?.Close();
            client = null;
            host?.Stop();
            host = null;
            lobby = null;
            view = null;
            isHost = false;
            notes.Clear();
            renderedPhase = "";
            tab = Tab.Kasaba;
            finder.Start();
            ShowMenu(why);
        }

        void ReadClient()
        {
            if (client == null) return;
            while (client.TryReceive(out var p))
            {
                switch (p.t)
                {
                    case PacketTypes.Welcome:
                        isHost = JsonUtility.FromJson<Welcome>(p.body).isHost;
                        break;
                    case PacketTypes.Lobby:
                        lobby = JsonUtility.FromJson<LobbyView>(p.body);
                        view = null;
                        knownDead.Clear();
                        notes.Clear();
                        renderedPhase = "";
                        tab = Tab.Kasaba;
                        page = Page.Lobby;
                        dirty = true;
                        if (autoPlay && isHost && !autoStarted && lobby.players.Count >= autoStartCount)
                        {
                            autoStarted = true;
                            Send(Commands.Start);
                        }
                        break;
                    case PacketTypes.View:
                        var v = JsonUtility.FromJson<PlayerView>(p.body);
                        float left = v.secondsLeft;
                        v.secondsLeft = 0;
                        string key = JsonUtility.ToJson(v);
                        v.secondsLeft = left;
                        viewAt = Time.realtimeSinceStartup;
                        if (view == null || view.phase != v.phase || view.round != v.round)
                        {
                            Buzz(v.phase);
                            // Aşama sesleri yalnız oda sahibinin telefonunda (anlatıcı gibi).
                            var cue = Sfx.CueFor(v.phase, v.round);
                            if (isHost && cue.HasValue) Sfx.Play(cue.Value);
                        }
                        view = v;
                        LogPhase();
                        if (autoPlay)
                        {
                            // Tepki süresi kopyadan kopyaya değişir; sonra gelenler öncekilerin oylarını görür.
                            if (!IsInvoking(nameof(AutoAct))) Invoke(nameof(AutoAct), 0.3f + (float)autoRng.NextDouble() * 1.8f);
                        }
                        if (key != viewKey || page != Page.Game)
                        {
                            viewKey = key;
                            page = Page.Game;
                            dirty = true;
                        }
                        break;
                    case PacketTypes.Error:
                        string text = JsonUtility.FromJson<ErrorMessage>(p.body).text;
                        if (lobby == null && view == null) { Leave(text); return; }
                        message = text;
                        dirty = true;
                        break;
                }
            }
            if (client != null && !client.Connected) Leave("Oda ile bağlantı koptu.");
        }

        void LogPhase()
        {
            string key = view.phaseTitle + (view.over ? " " + view.resultTitle : "");
            if (key == loggedPhase) return;
            loggedPhase = key;
            Debug.Log($"[Fitne&Fesat] {playerName} ({view.myRoleName}, {(view.alive ? "sağ" : "ölü")}): {view.phaseTitle}");
            foreach (var line in view.morningPrivate) Debug.Log($"[Fitne&Fesat] {playerName} not: {line}");
            if (view.over)
            {
                Debug.Log($"[Fitne&Fesat] OYUN BİTTİ: {view.resultTitle} Kazananlar: {string.Join(", ", view.winners)}");
                foreach (var line in view.publicLog) Debug.Log($"[Fitne&Fesat] günlük: {line}");
            }
        }

        // Geliştirme sınaması: rastgele seçim yapan kopya. Oyunun parçası değildir.
        void AutoAct()
        {
            var v = view;
            if (v == null) return;   // Bu arada lobiye dönülmüş olabilir.
            T Pick<T>(List<T> list) => list[autoRng.Next(list.Count)];
            // Beraatten sonra oylama yeniden açılır; kalan yargılama hakkı anahtarı ayırır.
            string key = $"{v.round}-{v.phase}-{v.trialsLeft}";

            if (v.over)
            {
                if (autoActed != "over")
                {
                    autoActed = "over";
                    Invoke(nameof(AutoQuit), 3f);
                }
                return;
            }

            if (v.phase == (int)Phase.Night)
            {
                if (v.alive && !v.confirmed && autoActed != key)
                {
                    autoActed = key;
                    Debug.Log($"[Fitne&Fesat] {playerName} otomatik gece: {v.promptMode} seçenek {v.options.Count}");
                    switch (v.promptMode)
                    {
                        case PromptModes.Target: if (v.options.Count > 0) Send(Commands.NightTarget, Pick(v.options)); break;
                        case PromptModes.Claim: Send(Commands.Claim, autoRng.Next(v.choices2.Count)); break;
                        case PromptModes.Execute: Send(Commands.Execute, autoRng.Next(2)); break;
                    }
                    Send(Commands.Confirm);
                }
                return;
            }

            if (!v.alive || autoActed == key) return;
            if (v.phase == (int)Phase.Discussion)
            {
                autoActed = key;
                if (v.canReveal && autoRng.Next(3) == 0) Send(Commands.Reveal);
                if (v.canJail && v.jailOptions.Count > 0) Send(Commands.Jail, Pick(v.jailOptions));
            }
            else if (v.phase == (int)Phase.Voting)
            {
                autoActed = key;
                // Kalabalığa uyar: çoğunlukla en çok oy alana, yoksa rastgele birine; böylece yargılamalar da sınanır.
                if (v.voteOptions.Count > 0 && autoRng.Next(10) < 8)
                {
                    var leader = v.players.Where(p => v.voteOptions.Contains(p.id) && p.votes > 0).OrderByDescending(p => p.votes).FirstOrDefault();
                    Send(Commands.Vote, leader != null && autoRng.Next(10) < 8 ? leader.id : Pick(v.voteOptions));
                }
            }
            else if (v.phase == (int)Phase.Judgement && v.canJudge)
            {
                autoActed = key;
                int roll = autoRng.Next(10);
                if (roll < 6) Send(Commands.Judge, 1);
                else if (roll < 9) Send(Commands.Judge, 0);
            }
        }

        // Geliştirme: ekran değişince bir sonraki karede görüntü kaydet.
        void Shot()
        {
            if (string.IsNullOrEmpty(shotDir)) return;
            if (!IsInvoking(nameof(TakeShot))) Invoke(nameof(TakeShot), 0.4f);
        }

        void TakeShot()
        {
            System.IO.Directory.CreateDirectory(shotDir);
            string label = page == Page.Game && view != null ? view.phaseTitle : page.ToString();
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) label = label.Replace(c, '_');
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shotDir, $"{playerName}_{shotIndex++:00}_{label.Replace(' ', '_')}.png"));
            if (page == Page.Game && view != null && !roleShotTaken)
            {
                roleShotTaken = true;
                StartCoroutine(ShotSequence());
            }
        }

        // Bir kez: açık ve kapalı rol kartı, Roller sekmesi, not penceresi.
        System.Collections.IEnumerator ShotSequence()
        {
            tab = Tab.Rolum;
            revealForShot = true;
            Render();
            yield return Snap("Rol_karti");
            revealForShot = false;
            Render();
            yield return Snap("Rol_kapali");
            tab = Tab.Roller;
            Render();
            yield return Snap("Roller");
            tab = Tab.Kasaba;
            var other = view?.players.FirstOrDefault(p => !p.you);
            if (other != null) notes[other.id] = "Şüpheli";
            Render();
            if (other != null)
            {
                OpenNotes(other.id);
                yield return Snap("Not");
            }
            Ui.Clear(overlayRoot);
            dirty = true;
        }

        // Kare bitince o anki ekranı kaydeder; ardından ekran değişse de kayıt doğru kalır.
        System.Collections.IEnumerator Snap(string label)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(shotDir, $"{playerName}_{shotIndex++:00}_{label}.png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        void CloseOverlay()
        {
            Ui.Clear(overlayRoot);
        }

        void AutoQuit()
        {
            Application.Quit();
        }

        void Send(string kind, int a = -1, int b = -1)
        {
            client?.Send(PacketTypes.Command, new Command { kind = kind, a = a, b = b });
        }

        // ------------------------------------------------------------ Arayüz iskeleti

        void BuildCanvas()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                DontDestroyOnLoad(es);
            }

            var canvasGo = new GameObject("Tuval", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root = (RectTransform)canvasGo.transform;
            background = Ui.Panel(root, Ui.Gece, "Zemin");
            Ui.Fill(background.rectTransform);

            // Gece sahnesi: menü görseli, koyu bir örtüyle. Gündüz gizlenir.
            if (art != null && art.menuBackground != null)
            {
                sceneArt = Ui.Panel(root, Color.white, "SahneResmi");
                sceneArt.sprite = art.menuBackground;
                var fitter = sceneArt.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = art.menuBackground.rect.width / art.menuBackground.rect.height;
            }
            sceneShade = Ui.Panel(root, new Color(0.05f, 0.07f, 0.15f, 0.8f), "SahneOrtusu");
            Ui.Fill(sceneShade.rectTransform);

            // Sayfa ve pencereler telefonun güvenli alanında durur (çentik, kamera deliği, ev çubuğu dışında);
            // arka plan bütün ekranı kaplar.
            pageRoot = Ui.Rect("Sayfa", root);
            Ui.Fill(pageRoot);
            pageRoot.gameObject.AddComponent<SafeArea>();
            overlayRoot = Ui.Rect("Ustkatman", root);
            Ui.Fill(overlayRoot);
            overlayRoot.gameObject.AddComponent<SafeArea>();

            // Lobideki reklam şeridinin arkası: şerit gelince güvenli alanın üstünde koyu bir bant.
            var adStrip = Ui.Panel(root, new Color(0.02f, 0.03f, 0.06f, 1f), "ReklamZemini");
            adStrip.enabled = false;
            adStrip.gameObject.AddComponent<SafeArea>().adStrip = true;

            // Geçiş perdesi her şeyin üstündedir; açıkken dokunuşları da tutar.
            curtain = Ui.Panel(root, new Color(Ui.Gece.r, Ui.Gece.g, Ui.Gece.b, 0f), "Perde");
            Ui.Fill(curtain.rectTransform);
            curtain.raycastTarget = true;
            curtain.gameObject.SetActive(false);
        }

        void ShowMenu(string why)
        {
            page = Page.Menu;
            message = why ?? "";
            builtPage = (Page)(-1);
            dirty = true;
        }

        void Render()
        {
            if (page != builtPage)
            {
                Ui.Clear(pageRoot);
                Ui.Clear(overlayRoot);
                phaseText = null;
                timerText = null;
                body = null;
                builtPage = page;
                // Reklam şeridi yalnız lobide.
                if (page == Page.Lobby) Ads.ShowLobbyBanner();
                else Ads.HideBanner();
                if (page == Page.Menu) BuildMenu();
                else if (page == Page.Lobby) BuildBodyPage();
                else BuildGamePage();
            }

            if (page == Page.Menu)
            {
                menuMessage.text = message;
                roomsKey = null;
                RefreshRooms();
            }
            else if (page == Page.Lobby) RenderLobby();
            else RenderGame();
        }

        // ------------------------------------------------------------ Açılış: stüdyo logosu
        //
        // Mysterious Cengaver kartı açılışta ekranı kaplar; yaklaşık 1,7 saniye sonra menüye karışarak kaybolur.
        // Dokununca hemen geçilir. Reklam onayı (gerekirse) karttan sonra sorulur.

        const float IntroSeconds = 1.7f;
        const float IntroFadeSeconds = 0.55f;

        void ShowStudioIntro()
        {
            if (art == null || art.studioLogo == null)
            {
                Ads.Start();
                return;
            }
            StartCoroutine(StudioIntro());
        }

        System.Collections.IEnumerator StudioIntro()
        {
            var layer = Ui.Panel(root, Ui.Gece, "Giris");
            Ui.Fill(layer.rectTransform);
            layer.raycastTarget = true;
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            bool skip = false;
            var tap = layer.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => skip = true);

            // Beyaz, köşeleri yuvarlak kart; içinde logo.
            var card = Ui.Panel(layer.transform, Color.white, "Kart");
            card.sprite = RoundedSprite();
            card.type = Image.Type.Sliced;
            card.raycastTarget = false;
            var crt = card.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.54f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(620, 775);
            var cardShadow = card.gameObject.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0, 0, 0, 0.6f);
            cardShadow.effectDistance = new Vector2(0, -18);
            var logo = Ui.Panel(card.transform, Color.white, "Logo");
            logo.sprite = art.studioLogo;
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            Ui.Fill(logo.rectTransform, 22, 22, 22, 22);
            var cardGroup = card.gameObject.AddComponent<CanvasGroup>();

            var text = Ui.Label(layer.transform, "S U N A R", 34, new Color32(0xD8, 0xC7, 0x99, 0xFF), TextAnchor.MiddleCenter, FontStyle.Bold);
            text.raycastTarget = false;
            var trt = text.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.54f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(600, 60);
            var textGroup = text.gameObject.AddComponent<CanvasGroup>();

            // Kart aşağıdan hafifçe yükselerek belirir, yazı biraz sonra gelir.
            const float riseSeconds = 0.8f;
            bool introShot = false;
            for (float t = 0f; t < IntroSeconds && !skip; t += Time.unscaledDeltaTime)
            {
                // Geliştirme sınaması: kart tam görünürken ekran görüntüsü (Snap yarım saniye bekleyip çeker).
                if (!introShot && t > 0.6f && !string.IsNullOrEmpty(shotDir))
                {
                    introShot = true;
                    StartCoroutine(Snap("Giris"));
                }
                float k = EaseOut(Mathf.Clamp01(t / riseSeconds));
                cardGroup.alpha = k;
                crt.anchoredPosition = new Vector2(0, -24f * (1f - k));
                crt.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, k);
                float kt = EaseOut(Mathf.Clamp01((t - 0.3f) / riseSeconds));
                textGroup.alpha = kt;
                trt.anchoredPosition = new Vector2(0, -410f - 24f * (1f - kt));
                yield return null;
            }

            layer.raycastTarget = false;
            tap.enabled = false;
            for (float t = 0f; t < IntroFadeSeconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / IntroFadeSeconds;
                yield return null;
            }
            Destroy(layer.gameObject);
            Ads.Start();
        }

        static float EaseOut(float x)
        {
            return 1f - Mathf.Pow(1f - x, 3f);
        }

        // Kodla çizilen, köşeleri yuvarlak beyaz kare; 9 dilimli büyütülür.
        static Sprite RoundedSprite()
        {
            const int size = 96;
            const float radius = 36f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        // ------------------------------------------------------------ Zemin

        // Gece ve menüde koyulaştırılmış gece sahnesi, gündüz düz parşömen.
        // Koyulaştırma resmin rengiyle yapılır (doğrusal renk uzayında yarı saydam örtü zayıf kalır).
        void SetBackdrop(bool scene, float brightness, Color baseColor)
        {
            background.color = baseColor;
            sceneShade.gameObject.SetActive(false);
            if (sceneArt == null) return;
            sceneArt.gameObject.SetActive(scene);
            // Arayüz renkleri doğrusal uzaya çevrilmeden çarpılır; gözle görülen parlaklığa göre üs alınır.
            float k = Mathf.Pow(brightness, 2.2f);
            sceneArt.color = new Color(k, k, Mathf.Min(1f, k * 1.6f));
        }

        // Başlık şeridi (atlas) üzerinde yazı; şerit yoksa yalnız yazı.
        Text Banner(Transform parent, string text, int size, float height)
        {
            if (Ui.BannerSprite == null)
                return Ui.Label(parent, text, size + 10, Ui.Altin, TextAnchor.MiddleCenter, FontStyle.Bold);
            var banner = Ui.Picture(parent, Ui.BannerSprite, height);
            var label = Ui.Label(banner.transform, text, size, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            FitInside(banner, height, label, 0.52f, 0.6f, 0.5f, size);
            return label;
        }

        // Resmin içine yazı: resim yüksekliğe göre en-boy oranını koruyarak çizildiği için
        // yazı alanı çizilen genişliğe göre ortalanır (rel: çizilen boyuta oran, centerY: alttan oran).
        static void FitInside(Image picture, float height, Text label, float relWidth, float relHeight, float centerY, int maxSize)
        {
            float aspect = picture.sprite != null ? picture.sprite.rect.width / picture.sprite.rect.height : 1f;
            float drawnWidth = height * aspect;
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, centerY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(drawnWidth * relWidth, height * relHeight);
            rt.anchoredPosition = Vector2.zero;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = maxSize;
        }

        void Icon(Transform parent, Sprite sprite, float height)
        {
            if (sprite != null) Ui.Picture(parent, sprite, height);
        }

        // ------------------------------------------------------------ Menü

        void BuildMenu()
        {
            SetBackdrop(true, 0.5f, Ui.Gece);

            Ui.Scroll(pageRoot, out var col, 24, 60);
            Ui.Fill((RectTransform)col.parent.parent);

            Ui.Space(col, 80);
            Banner(col, "Fitne & Fesat", 96, 300);
            Ui.Label(col, "Aynı odada, yüz yüze; herkes kendi telefonundan.", 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);
            Ui.Space(col, 40);

            Ui.Label(col, "Adın", 44, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            nameInput = Ui.Input(col, "Adını yaz", playerName);
            nameInput.characterLimit = 16;

            Ui.Button(col, "Oda kur", CreateRoom, Ui.Look.Primary, 56, 160);
            Ui.Space(col, 30);

            Ui.Label(col, "Yakındaki odalar", 44, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            roomsBox = Ui.Column(col, 16);
            Ui.Space(col, 30);

            Ui.Label(col, "Ya da oda sahibinin adresini yaz", 40, Ui.Krem);
            addressInput = Ui.Input(col, "ör. 192.168.1.20", PlayerPrefs.GetString(PrefAddress, ""));
            Ui.Button(col, "Adrese bağlan", () => JoinRoom(addressInput.text, NetConfig.TcpPort), Ui.Look.Normal, 46, 130);

            menuMessage = Ui.Label(col, message, 42, new Color32(0xFF, 0xB4, 0xA8, 0xFF), TextAnchor.MiddleCenter);
            Ui.Space(col, 20);
            SoundToggle(col, "Anlatıcı sesleri");
            Ui.Label(col, "Oda kurarsan aşama sesleri (gece gongu, sabah çanı, divan davulu) senin telefonundan çalar.", 30, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);
            // Avrupa'da reklam onayını değiştirme hakkı (Google'ın onay penceresi gerekli gördüyse).
            if (Ads.PrivacyOptionsRequired)
            {
                Ui.Space(col, 20);
                Ui.Button(col, "Gizlilik seçenekleri", Ads.ShowPrivacyOptions, Ui.Look.Normal, 38, 120);
            }
        }

        void RefreshRooms()
        {
            if (roomsBox == null) return;
            var rooms = finder.Rooms().OrderBy(r => r.Name).ToList();
            string key = string.Join(";", rooms.Select(r => $"{r.Name}@{r.Address}:{r.Port}"));
            if (key == roomsKey) return;
            roomsKey = key;
            Ui.Clear(roomsBox);
            if (rooms.Count == 0)
            {
                Ui.Label(roomsBox, "Aranıyor… Aynı Wi-Fi ağında olun.", 40, Ui.Krem, TextAnchor.MiddleLeft, FontStyle.Italic);
                return;
            }
            foreach (var r in rooms)
            {
                var room = r;
                Ui.Button(roomsBox, $"{room.Name}  <size=32>({room.Address})</size>", () => JoinRoom(room.Address, room.Port), Ui.Look.Normal, 46, 140);
            }
        }

        // ------------------------------------------------------------ Lobi

        void BuildBodyPage()
        {
            SetBackdrop(true, 0.3f, Ui.Gece);
            BuildFrame(false, false);
        }

        // Lobi: oyuncular, roller; "Oyunu başlat" ve "Odadan çık" altta sabit.
        void RenderLobby()
        {
            if (lobby == null) return;
            Ui.Clear(body);
            Ui.Space(body, 20);
            Banner(body, lobby.room, 70, 240);
            if (isHost)
                Ui.Label(body, $"Oda adresi: <b>{lobby.hostAddress}</b>\nArkadaşların aynı Wi-Fi ağında odayı listede görür ya da bu adresi yazar.", 36, Ui.Krem, TextAnchor.MiddleCenter);

            int count = lobby.players.Count;
            Ui.Label(body, $"Oyuncular: {count}  <size=32>(en az {lobby.minPlayers}, en çok {lobby.maxPlayers})</size>", 46, Ui.Altin, TextAnchor.MiddleCenter, FontStyle.Bold);
            var items = lobby.players.Select(p => (p.name + (p.isHost ? "  <size=28><color=#9E2B25>oda sahibi</color></size>" : ""),
                (Action)(() => { }), p.name == playerName ? Ui.Look.Primary : Ui.Look.Normal)).ToList();
            ButtonRows(body, items, 2, 116, 40);

            Ui.Button(body, "Bütün rolleri tanı", ShowRoleCodex, Ui.Look.Normal, 42, 126);
            if (!isHost) Ui.Label(body, "Oda sahibinin oyunu başlatması bekleniyor…", 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);

            string msg = !string.IsNullOrEmpty(message) ? message : lobby.message;
            if (!string.IsNullOrEmpty(msg)) Ui.Label(body, msg, 38, new Color32(0xFF, 0xB4, 0xA8, 0xFF), TextAnchor.MiddleCenter);

            ActionButton(isHost ? "Odayı kapat" : "Odadan çık", () => Confirm(isHost ? "Odayı kapat?" : "Odadan çık?",
                isHost ? "Odadaki herkesin bağlantısı kopar." : "İstersen yeniden katılabilirsin.", "Evet", () => Leave(), art != null ? art.tezhipKapi : null), Ui.Look.Danger);
            if (isHost) SoundToggle(body, "Anlatıcı sesleri");
            if (isHost)
            {
                bool ok = count >= lobby.minPlayers && count <= lobby.maxPlayers;
                ActionButton(ok ? "Oyunu başlat" : $"{lobby.minPlayers - count} kişi daha", () => Send(Commands.Start), ok ? Ui.Look.Confirm : Ui.Look.Muted, ok);
            }
            FlushActions();
        }

        // ------------------------------------------------------------ Oyun ekranının iskeleti
        //
        // Telefona göre düzen (TASARIM.md 13. bölüm):
        //   üstte ince bilgi şeridi (aşama, süre, süre çubuğu),
        //   ortada kaydırılan içerik (yönerge ve oyuncu ızgarası),
        //   altta başparmağın eriştiği sabit eylem çubuğu ve sekmeler (Kasaba, Rolüm, Günlük, Roller).

        enum Tab { Kasaba, Rolum, Gunluk, Roller }

        const float TopHeight = 190f;
        const float TabHeight = 150f;
        const float ActionHeight = 176f;

        Tab tab = Tab.Kasaba;
        RectTransform actionBar;
        RectTransform tabBar;
        bool frameHasTop;
        bool frameHasTabs;
        bool revealForShot;
        readonly List<(string label, Action act, Ui.Look look, bool enabled)> actions = new List<(string, Action, Ui.Look, bool)>();

        // Oyuncuların kendi notları (yalnız bu telefonda; oyun bitince silinir).
        readonly Dictionary<int, string> notes = new Dictionary<int, string>();

        void BuildFrame(bool withTop, bool withTabs)
        {
            frameHasTop = withTop;
            frameHasTabs = withTabs;

            if (withTop)
            {
                var header = Ui.Panel(pageRoot, new Color(0, 0, 0, 0.35f), "Baslik");
                var hrt = header.rectTransform;
                hrt.anchorMin = new Vector2(0, 1);
                hrt.anchorMax = new Vector2(1, 1);
                hrt.pivot = new Vector2(0.5f, 1);
                hrt.sizeDelta = new Vector2(0, TopHeight);
                hrt.anchoredPosition = Vector2.zero;

                phaseText = Ui.Label(header.transform, "", 52, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
                Place(phaseText.rectTransform, 36, 8, 300, 116);
                phaseText.resizeTextForBestFit = true;
                phaseText.resizeTextMinSize = 28;
                phaseText.resizeTextMaxSize = 52;
                phaseText.verticalOverflow = VerticalWrapMode.Truncate;

                timerText = Ui.Label(header.transform, "", 76, Ui.Krem, TextAnchor.MiddleRight, FontStyle.Bold);
                Place(timerText.rectTransform, 760, 8, 36, 116);

                var frame = Ui.Panel(header.transform, Ui.Krem, "SureCercevesi");
                if (Ui.ProgressSprite != null)
                {
                    Ui.Skin(frame, Ui.ProgressSprite, 52);
                    frame.color = Color.white;
                }
                Place(frame.rectTransform, 36, 126, 36, 52);
                timerFrame = frame.gameObject;
                var inner = Ui.Rect("SureIc", frame.transform);
                Ui.Fill(inner, 38, 11, 38, 11);
                var fill = Ui.Panel(inner, new Color(0.62f, 0.17f, 0.15f, 0.8f), "SureDolgu");
                timerFill = fill.rectTransform;
                timerFill.anchorMin = Vector2.zero;
                timerFill.anchorMax = Vector2.one;
                timerFill.offsetMin = Vector2.zero;
                timerFill.offsetMax = Vector2.zero;
            }

            bodyScroll = Ui.Scroll(pageRoot, out body, 26, 40);

            actionBar = Ui.Rect("EylemCubugu", pageRoot);
            var abg = actionBar.gameObject.AddComponent<Image>();
            abg.color = new Color(0, 0, 0, 0.28f);
            var layout = actionBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.padding = new RectOffset(32, 32, 18, 18);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            if (withTabs)
            {
                tabBar = Ui.Rect("Sekmeler", pageRoot);
                var tbg = tabBar.gameObject.AddComponent<Image>();
                tbg.color = new Color(0.03f, 0.04f, 0.09f, 0.92f);
                var tl = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
                tl.spacing = 12;
                tl.padding = new RectOffset(18, 18, 16, 16);
                tl.childControlWidth = true;
                tl.childControlHeight = true;
                tl.childForceExpandWidth = true;
                tl.childForceExpandHeight = true;
                var trt = tabBar;
                trt.anchorMin = new Vector2(0, 0);
                trt.anchorMax = new Vector2(1, 0);
                trt.pivot = new Vector2(0.5f, 0);
                trt.sizeDelta = new Vector2(0, TabHeight);
                trt.anchoredPosition = Vector2.zero;
            }
            else tabBar = null;
        }

        // Eylem çubuğuna düğme ekler; RenderGame/RenderLobby sonunda FlushActions ile çizilir.
        void ActionButton(string label, Action act, Ui.Look look, bool enabled = true)
        {
            actions.Add((label, act, look, enabled));
        }

        void FlushActions()
        {
            Ui.Clear(actionBar);
            bool any = actions.Count > 0;
            actionBar.gameObject.SetActive(any);
            foreach (var a in actions)
            {
                var act = a.act;
                Ui.Button(actionBar, a.label, act == null ? null : new UnityEngine.Events.UnityAction(act), a.look, actions.Count > 2 ? 38 : 46, ActionHeight - 36, a.enabled);
            }
            actions.Clear();

            float bottom = frameHasTabs ? TabHeight : 0f;
            actionBar.anchorMin = new Vector2(0, 0);
            actionBar.anchorMax = new Vector2(1, 0);
            actionBar.pivot = new Vector2(0.5f, 0);
            actionBar.sizeDelta = new Vector2(0, ActionHeight);
            actionBar.anchoredPosition = new Vector2(0, bottom);
            Ui.Fill((RectTransform)bodyScroll.transform, 0, frameHasTop ? TopHeight : 0f, 0, bottom + (any ? ActionHeight : 0f));
        }

        void BuildTabs()
        {
            if (tabBar == null) return;
            Ui.Clear(tabBar);
            // Sekme: üstte simge, altta kısa ad.
            void TabButton(string label, Tab t, Sprite icon)
            {
                var b = Ui.Button(tabBar, label, () => { if (tab != t) { tab = t; dirty = true; } }, tab == t ? Ui.Look.Selected : Ui.Look.Normal, 30, TabHeight - 32);
                if (icon == null) return;
                var trt = Ui.ButtonText(b).rectTransform;
                trt.anchorMin = new Vector2(0, 0.04f);
                trt.anchorMax = new Vector2(1, 0.42f);
                trt.offsetMin = new Vector2(10, 0);
                trt.offsetMax = new Vector2(-10, 0);
                var ic = Ui.Panel(b.transform, Color.white, "Simge");
                ic.sprite = icon;
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                var irt = ic.rectTransform;
                irt.anchorMin = new Vector2(0.2f, 0.42f);
                irt.anchorMax = new Vector2(0.8f, 0.94f);
                irt.offsetMin = irt.offsetMax = Vector2.zero;
            }
            TabButton("Kasaba", Tab.Kasaba, art != null ? art.tezhipAtes : null);
            TabButton("Rolüm", Tab.Rolum, art != null ? art.iconKeys : null);
            TabButton("Günlük", Tab.Gunluk, art != null ? art.tezhipMektup : null);
            TabButton("Roller", Tab.Roller, art != null ? art.tezhipHalka : null);
        }

        void BuildGamePage()
        {
            BuildFrame(true, true);
        }

        // Üst kenara göre konum: soldan, üstten, sağdan boşluk ve yükseklik.
        static void Place(RectTransform rt, float left, float top, float right, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
        }

        void UpdateTimer()
        {
            if (page != Page.Game || timerText == null || view == null) return;
            float left = Mathf.Max(0f, view.secondsLeft - (Time.realtimeSinceStartup - viewAt));
            timerText.text = view.over ? "" : Ui.Clock(left);
            // Oyun bitince boş çerçeve kalmasın.
            if (timerFrame != null && timerFrame.activeSelf == view.over) timerFrame.SetActive(!view.over);
            if (timerFill != null)
            {
                float ratio = view.over || view.phaseSeconds <= 0f ? 0f : Mathf.Clamp01(left / view.phaseSeconds);
                timerFill.anchorMax = new Vector2(ratio, 1f);
            }
        }

        // Telefonda aşama değişince kısa titreşim: gece, oylama, hüküm ve oyun sonu.
        static void Buzz(int phase)
        {
#if UNITY_ANDROID || UNITY_IOS
            if (phase == (int)Phase.Night || phase == (int)Phase.Voting || phase == (int)Phase.Judgement || phase == (int)Phase.GameOver)
                Handheld.Vibrate();
#endif
        }

        // Android geri tuşu (Windows'ta Esc): önce açık pencere kapanır, sonra Kasaba sekmesine dönülür,
        // oyunda ya da lobideyse çıkış onayı sorulur, menüde uygulama kapanır.
        void HandleBack()
        {
            if (overlayRoot.childCount > 0)
            {
                Ui.Clear(overlayRoot);
                return;
            }
            if (page == Page.Game && tab != Tab.Kasaba)
            {
                tab = Tab.Kasaba;
                dirty = true;
                return;
            }
            if (page == Page.Game || page == Page.Lobby)
            {
                Confirm(page == Page.Lobby && isHost ? "Odayı kapat?" : "Oyundan çık?",
                    isHost ? "Oda sahibisin; çıkarsan oyun herkes için biter." : "Aynı adla yeniden katılabilirsin.",
                    "Çık", () => Leave(), art != null ? art.tezhipKapi : null);
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.Quit();
#endif
        }

        bool Night => view != null && view.phase == (int)Phase.Night;
        bool Day => view != null && view.phase != (int)Phase.Night && view.phase != (int)Phase.GameOver;
        Color TextColor => Day ? Ui.Murekkep : Ui.Krem;
        Color SoftColor => Day ? new Color(0.36f, 0.3f, 0.24f) : new Color(0.8f, 0.76f, 0.66f);
        Color AccentColor => Day ? Ui.Kirmizi : Ui.Altin;

        string NameOf(int id)
        {
            var e = view.players.FirstOrDefault(p => p.id == id);
            return e != null ? e.name : "?";
        }

        void RenderGame()
        {
            if (view == null) return;
            // Aşama değişince Kasaba sekmesine dönülür ve sayfa başa kayar; aynı aşamada kaydırma yeri korunur.
            // Oyunun ilk ekranında oyuncu rolünü görsün diye Rolüm sekmesi açılır.
            string phaseKey = $"{view.round}-{view.phase}";
            bool newPhase = phaseKey != renderedPhase;
            if (newPhase) tab = renderedPhase == "" && view.round == 1 && !view.over ? Tab.Rolum : Tab.Kasaba;
            float scroll = bodyScroll != null && !newPhase ? bodyScroll.verticalNormalizedPosition : 1f;
            renderedPhase = phaseKey;

            if (Day) SetBackdrop(false, 0f, Ui.Parsomen);
            else SetBackdrop(true, 0.28f, Ui.Gece);
            phaseText.text = view.phaseTitle;
            phaseText.color = AccentColor;
            timerText.color = TextColor;

            Ui.Clear(body);
            BuildTabs();

            switch (tab)
            {
                case Tab.Rolum: RenderRoleTab(); break;
                case Tab.Gunluk: RenderLogTab(); break;
                case Tab.Roller: BuildCodex(body, TextColor); break;
                default: RenderPhase(); break;
            }

            if (!string.IsNullOrEmpty(message))
                Ui.Label(body, message, 38, Ui.Kirmizi, TextAnchor.MiddleCenter);

            FlushActions();
            Canvas.ForceUpdateCanvases();
            if (bodyScroll != null) bodyScroll.verticalNormalizedPosition = scroll;
        }

        void RenderPhase()
        {
            if (!view.alive && !view.over)
                Ui.Label(body, "Öldün. Oyunu izliyorsun; tartışmada konuşma.", 36, Day ? Ui.Kirmizi : new Color32(0xFF, 0xB4, 0xA8, 0xFF), TextAnchor.MiddleCenter, FontStyle.Italic);

            switch ((Phase)view.phase)
            {
                case Phase.Night: RenderNight(); break;
                case Phase.Morning: RenderMorning(); break;
                case Phase.Discussion: RenderDiscussion(); break;
                case Phase.Voting: RenderVoting(); break;
                case Phase.Defense: RenderDefense(); break;
                case Phase.Judgement: RenderJudgement(); break;
                case Phase.LastWords: RenderLastWords(); break;
                case Phase.Execution: RenderExecution(); break;
                default: RenderGameOver(); break;
            }
        }

        // Ekranın yönergesi: ne yapılacağını söyleyen tek, büyük cümle.
        void Hint(string text, int size = 44)
        {
            Ui.Label(body, text, size, AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        void Note(string text, int size = 34)
        {
            Ui.Label(body, text, size, SoftColor, TextAnchor.MiddleCenter, FontStyle.Italic);
        }

        // Parşömen çerçeveli kutu; içeriği yüksekliğine göre büyür.
        RectTransform Box(Transform parent)
        {
            var img = Ui.Panel(parent, Ui.Krem, "Kutu");
            if (Ui.ButtonSprite != null) { Ui.Skin(img, Ui.ButtonSprite, 150); img.color = Color.white; }
            var l = img.gameObject.AddComponent<VerticalLayoutGroup>();
            l.padding = new RectOffset(70, 70, 44, 44);
            l.spacing = 12;
            l.childControlWidth = true;
            l.childControlHeight = true;
            l.childForceExpandWidth = true;
            l.childForceExpandHeight = false;
            return img.rectTransform;
        }

        // Ekranda yan yana düğmeler (seçenekler); her satırda en çok `columns` düğme.
        void ButtonRows(Transform parent, IList<(string label, Action act, Ui.Look look)> items, int columns, float height = 120, int size = 40)
        {
            for (int i = 0; i < items.Count; i += columns)
            {
                var row = Ui.Row(parent, 16, height);
                for (int k = 0; k < columns; k++)
                {
                    if (i + k < items.Count)
                    {
                        var it = items[i + k];
                        Ui.Button(row, it.label, () => it.act(), it.look, size, height);
                    }
                    else Ui.Rect("Bos", row).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                }
            }
        }

        // ------------------------------------------------------------ Aşamalar

        void RenderNight()
        {
            if (!view.alive)
            {
                Hint("Gece sürüyor");
                Note("Yaşayanlar seçimlerini yapıyor.");
                PlayerGrid(body, null, -1, null);
                return;
            }

            Sprite icon = null;
            if (art != null)
            {
                if (view.promptMode == PromptModes.Claim) icon = art.iconKeys;
                else if (view.promptMode == PromptModes.Execute) icon = art.iconScale;
                else if (view.myRole >= 0) icon = art.Icon((Role)view.myRole);
            }
            Icon(body, icon, 130);

            // promptText ilk satırı soru, kalanı ek bilgidir (Kumpas'ın seçimleri gibi).
            string prompt = view.promptText ?? "";
            int br = prompt.IndexOf('\n');
            Hint(br > 0 ? prompt.Substring(0, br) : prompt, 42);
            if (br > 0) Note(prompt.Substring(br + 1), 32);

            switch (view.promptMode)
            {
                case PromptModes.Target:
                    Note("Seçmek için oyuncuya dokun. Gece bitene kadar değiştirebilirsin.", 30);
                    PlayerGrid(body, view.options, view.selected, id => Send(Commands.NightTarget, id));
                    break;

                case PromptModes.Claim:
                    var items = new List<(string, Action, Ui.Look)>();
                    for (int i = 0; i < view.choices2.Count; i++)
                    {
                        int role = i;
                        items.Add((view.choices2[i], () => Send(Commands.Claim, role), view.selected2 == i ? Ui.Look.Selected : Ui.Look.Normal));
                    }
                    ButtonRows(body, items, 2, 116, 40);
                    break;

                case PromptModes.Execute:
                    var row = Ui.Row(body, 20, 150);
                    Ui.Button(row, "İnfaz et", () => Send(Commands.Execute, 1), view.executeOn ? Ui.Look.Danger : Ui.Look.Normal, 46, 150);
                    Ui.Button(row, "Bağışla", () => Send(Commands.Execute, 0), !view.executeOn ? Ui.Look.Selected : Ui.Look.Normal, 46, 150);
                    break;

                default:
                    PlayerGrid(body, null, -1, null);
                    break;
            }

            if (view.confirmed) ActionButton("Onaylandı. Ötekiler bekleniyor", null, Ui.Look.Muted, false);
            else ActionButton("Geceyi onayla", () => Send(Commands.Confirm), Ui.Look.Confirm);
        }

        void RenderMorning()
        {
            Banner(body, "Sabah oldu", 60, 180);
            var news = Box(body);
            if (art != null && view.morningPublic.Any(l => l.Contains("öldü"))) Icon(news, art.tezhipHancer, 110);
            foreach (var line in view.morningPublic) Ui.Label(news, line, 40, Ui.Murekkep, TextAnchor.MiddleCenter);
            if (view.morningPrivate.Count > 0)
            {
                var letter = Box(body);
                Icon(letter, art != null ? art.tezhipMektup : null, 90);
                Ui.Label(letter, "Yalnız sana", 38, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
                foreach (var line in view.morningPrivate) Ui.Label(letter, line, 38, Ui.Murekkep, TextAnchor.MiddleCenter);
            }
            Note("Tartışma birazdan başlıyor.");
            PlayerGrid(body, null, -1, null);
        }

        bool FirstDay => view != null && view.phase == (int)Phase.Discussion && view.round == 1;

        void RenderDiscussion()
        {
            if (FirstDay)
            {
                Icon(body, art != null ? art.tezhipAtes : null, 120);
                Hint("İlk gün: tanışın");
                Note("Bugün oylama yok; gece birazdan çökecek. Rolüne Rolüm sekmesinden bak.");
            }
            else
            {
                Icon(body, art != null ? art.tezhipAtes : null, 120);
                Hint("Yüz yüze tartışın!");
                Note("Süre bitince oylama başlar. Bir oyuncuya not düşmek için portresine dokun.");
                if (view.alive) DayActions();
            }
            PlayerGrid(body, null, -1, null);
        }

        void RenderVoting()
        {
            if (!string.IsNullOrEmpty(view.dayNotice))
                Ui.Label(body, view.dayNotice, 38, Ui.KasabaRengi, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (view.alive)
            {
                Hint("Divana çıkmasını istediğin kişiye dokun");
                Note($"Divana çıkmak için {view.votesNeeded} oy gerekir. Bugün kalan yargılama: {view.trialsLeft}.", 30);
                PlayerGrid(body, view.voteOptions, view.myVote, id => Send(Commands.Vote, id == view.myVote ? -1 : id), e => e.votes);
                ActionButton(view.myVote >= 0 ? "Oyumu geri çek" : "Çekimser kalıyorum", () => Send(Commands.Vote, -1), Ui.Look.Muted, view.myVote >= 0);
                DayActions();
            }
            else
            {
                Hint("Oylama sürüyor");
                Note($"Divana çıkmak için {view.votesNeeded} oy gerekir.", 30);
                PlayerGrid(body, null, -1, null, e => e.votes);
            }
        }

        string AccusedName => view.accused >= 0 ? NameOf(view.accused) : "?";
        bool IAmAccused => view.accused >= 0 && view.accused == view.you;

        void RenderDefense()
        {
            Banner(body, "Divan", 60, 180);
            BigPortrait(view.accused, 460, false);
            if (IAmAccused) Hint("Divandasın! Kendini yüksek sesle savun.");
            else Note($"{AccusedName} divana çıkarıldı. Savunmasını dinleyin; birazdan hüküm vereceksiniz.", 36);
            if (view.alive) DayActions();
        }

        void RenderJudgement()
        {
            Banner(body, "Hüküm", 60, 180);
            BigPortrait(view.accused, 380, false);
            if (view.canJudge)
            {
                Hint($"{AccusedName} suçlu mu?");
                Note("Hükmün gizlidir; süre bitene kadar değiştirebilirsin. Vermezsen çekimser sayılırsın.", 30);
                if (view.myVerdict >= 0)
                    Ui.Label(body, view.myVerdict == 1 ? "Hükmün: Suçlu" : "Hükmün: Masum", 40, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
                ActionButton("Suçlu", () => Send(Commands.Judge, view.myVerdict == 1 ? -1 : 1), view.myVerdict == 1 ? Ui.Look.Danger : Ui.Look.Normal);
                ActionButton("Masum", () => Send(Commands.Judge, view.myVerdict == 0 ? -1 : 0), view.myVerdict == 0 ? Ui.Look.Confirm : Ui.Look.Normal);
            }
            else if (IAmAccused) Hint("Kasaba hükmünü veriyor. Bekle.");
            else Note($"Kasaba {AccusedName} için hükmünü veriyor.", 36);
            if (view.alive) DayActions();
        }

        void RenderLastWords()
        {
            Banner(body, "Son sözler", 60, 180);
            BigPortrait(view.accused, 460, false);
            if (!string.IsNullOrEmpty(view.dayNotice))
                Ui.Label(body, view.dayNotice, 38, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (IAmAccused) Hint("Suçlu bulundun. Son sözlerini söyle.");
            else Note("Son sözleri dinleniyor…", 36);
            if (view.alive) DayActions();
        }

        void RenderExecution()
        {
            Banner(body, "İdam", 60, 180);
            BigPortrait(view.executed, 520, true);
            var e = view.players.FirstOrDefault(p => p.id == view.executed);
            if (e != null) Hint($"{e.name} idam edildi. Rolü: {e.role}.", 40);
            Note("Gece birazdan çökecek.");
        }

        void RenderGameOver()
        {
            // Sonuç başlığı şeride kısa hâliyle yazılır, açıklaması altına.
            string result = view.resultTitle ?? "";
            int colon = result.IndexOf(':');
            Banner(body, colon > 0 ? result.Substring(0, colon) : result, 62, 240);
            if (colon > 0) Note(result.Substring(colon + 1).Trim(), 40);
            if (view.winners.Count > 0)
                Ui.Label(body, "Kazananlar: " + string.Join(", ", view.winners), 42, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
            PlayerGrid(body, null, -1, null);
            Ui.Label(body, "Roller", 44, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            foreach (var line in view.finalRoles) Ui.Label(body, line, 38, Ui.Krem);

            if (isHost) ActionButton("Yeni oyun", () => Send(Commands.Restart), Ui.Look.Confirm);
            ActionButton("Ana menü", () => Leave(), Ui.Look.Danger);
        }

        // Ağa'nın açıklaması ve Kadı'nın zindan seçimi: gündüzün bütün aşamalarında eylem çubuğunda.
        void DayActions()
        {
            if (view.canReveal)
                ActionButton("Ağa olduğumu açıkla", () => Confirm("Kimliğini açıkla?",
                    "Herkes Ağa olduğunu öğrenir, oyun iki sayılır; ama Hekim artık seni koruyamaz. Geri alınamaz.",
                    "Açıkla", () => Send(Commands.Reveal), art != null ? art.iconScale : null), Ui.Look.Danger);

            if (view.canJail)
            {
                string label = view.jailSelected >= 0 ? $"Zindan: {NameOf(view.jailSelected)}" : "Zindana atacağını seç";
                ActionButton(label, OpenJailSheet, view.jailSelected >= 0 ? Ui.Look.Selected : Ui.Look.Primary);
            }
        }

        void OpenJailSheet()
        {
            OpenOverlay(out var col);
            Ui.Label(col, "Bu gece kimi zindana atacaksın?", 42, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, "Seçimin gizlidir; gündüz bitene kadar değiştirebilirsin.", 30, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
            PlayerGrid(col, view.jailOptions, view.jailSelected, id =>
            {
                Send(Commands.Jail, id == view.jailSelected ? -1 : id);
                Ui.Clear(overlayRoot);
            }, null, 3, 280f, false);
        }

        // ------------------------------------------------------------ Kasaba halkı (oyuncu ızgarası)

        static Role? RoleByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var r in RoleInfo.All)
                if (RoleInfo.Name(r) == name) return r;
            return null;
        }

        // Bütün aşamalarda aynı ızgara: seçim portreye dokunarak yapılır.
        //   selectable: seçilebilen oyuncular (null: yalnız gösterim; dokunuş not menüsünü açar)
        //   selected: seçili oyuncu (altın çerçeve), badge: karoda gösterilecek sayı (oy)
        // Rolü bilinmeyen herkes Ahali portresiyle görünür; ölen portre sepyaya döner, hançerler belirir.
        void PlayerGrid(Transform parent, IList<int> selectable, int selected, Action<int> onTap,
            Func<PlayerEntry, int> badge = null, int columns = 4, float cellHeight = 320f, bool notesOnTap = true)
        {
            var list = view.players;
            var newlyDead = new List<int>();
            Color nameBase = parent == body ? TextColor : Ui.Murekkep;

            for (int i = 0; i < list.Count; i += columns)
            {
                var row = Ui.Row(parent, 14, cellHeight);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                for (int k = 0; k < columns; k++)
                {
                    if (i + k >= list.Count)
                    {
                        Ui.Rect("Bos", row).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                        continue;
                    }
                    var e = list[i + k];
                    bool canPick = selectable != null && selectable.Contains(e.id);
                    Tile(row, e, canPick, e.id == selected, badge != null && e.alive ? badge(e) : 0, nameBase,
                        selectable != null && !canPick && e.alive, newlyDead,
                        canPick && onTap != null ? () => onTap(e.id) : (notesOnTap ? () => OpenNotes(e.id) : (Action)null),
                        () => OpenNotes(e.id));
                }
            }
            foreach (int id in newlyDead) knownDead.Add(id);
        }

        void Tile(Transform row, PlayerEntry e, bool canPick, bool isSelected, int badgeCount, Color nameBase, bool dim,
            List<int> newlyDead, Action tap, Action hold)
        {
            Role? known = KnownRole(e);
            Sprite sprite = PortraitSprite(known);

            var cell = Ui.Rect("Oyuncu", row);
            cell.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var hit = cell.gameObject.AddComponent<Image>();
            hit.color = isSelected ? new Color(0.83f, 0.69f, 0.22f, 0.85f) : new Color(0, 0, 0, 0);

            var pic = Ui.Panel(cell, Color.white, "Portre");
            pic.sprite = sprite;
            pic.preserveAspect = true;
            pic.raycastTarget = false;
            if (sprite == null) pic.color = new Color(1, 1, 1, 0.15f);
            var prt = pic.rectTransform;
            prt.anchorMin = new Vector2(0, 0.24f);
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(6, 0);
            prt.offsetMax = new Vector2(-6, -6);

            Color nameColor = isSelected ? Ui.Murekkep : e.alive ? nameBase : new Color(nameBase.r, nameBase.g, nameBase.b, 0.55f);
            var name = Ui.Label(cell, e.name, 32, nameColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Band(name, 0.115f, 0.24f, 32);

            string sub = isSelected ? "seçimin"
                : !e.alive ? e.role
                : e.you ? (known.HasValue ? RoleInfo.Name(known.Value) + " (sen)" : "sen")
                : known.HasValue ? RoleInfo.Name(known.Value) + (e.agaRevealed ? " (açıkladı)" : "")
                : "";
            if (!e.connected) sub = (sub.Length > 0 ? sub + " · " : "") + "bağlantı yok";
            if (sub.Length > 0)
            {
                Color subColor = isSelected ? Ui.Kirmizi : known.HasValue ? Ui.FactionColor(RoleInfo.FactionOf(known.Value)) : Ui.Gri;
                if (!Day && !isSelected && known.HasValue) subColor = Color.Lerp(subColor, Color.white, 0.55f);
                var subLabel = Ui.Label(cell, sub, 26, subColor, TextAnchor.MiddleCenter, isSelected ? FontStyle.Bold : FontStyle.Italic);
                Band(subLabel, 0f, 0.115f, 26);
            }

            // Oyuncunun kendi notu: portrenin üstünde küçük şerit.
            if (notes.TryGetValue(e.id, out var note))
            {
                var chip = Ui.Panel(cell, new Color(0.96f, 0.92f, 0.8f, 0.95f), "Not");
                chip.raycastTarget = false;
                var crt = chip.rectTransform;
                crt.anchorMin = new Vector2(0, 1);
                crt.anchorMax = new Vector2(1, 1);
                crt.pivot = new Vector2(0.5f, 1);
                crt.sizeDelta = new Vector2(-12, 46);
                crt.anchoredPosition = new Vector2(0, -6);
                var nt = Ui.Label(chip.transform, note, 26, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Fill(nt.rectTransform, 4, 0, 4, 0);
                nt.resizeTextForBestFit = true;
                nt.resizeTextMinSize = 14;
                nt.resizeTextMaxSize = 26;
            }

            // Oy sayısı: sağ üstte yuvarlak rozet.
            if (badgeCount > 0)
            {
                var b = Ui.Panel(cell, Ui.Kirmizi, "Oy");
                b.raycastTarget = false;
                if (art != null && art.buttonCircle != null) { b.sprite = art.buttonCircle; b.color = Color.white; b.preserveAspect = true; }
                var brt = b.rectTransform;
                brt.anchorMin = brt.anchorMax = new Vector2(1, 1);
                brt.pivot = new Vector2(1, 1);
                brt.sizeDelta = new Vector2(86, 86);
                brt.anchoredPosition = new Vector2(2, 2);
                var bt = Ui.Label(b.transform, badgeCount.ToString(), 40, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Fill(bt.rectTransform);
            }

            if (!e.alive)
            {
                bool animate = !knownDead.Contains(e.id);
                if (animate) newlyDead.Add(e.id);
                AddDeathMark(pic, sprite, new Vector2(140, 160), animate);
                StrikeThrough(name, 236f);
            }
            else if (e.id == view.accused)
            {
                // Divandaki oyuncunun portresi kızıl çerçeveyle belirtilir.
                var outline = pic.gameObject.AddComponent<Outline>();
                outline.effectColor = Ui.KumpasRengi;
                outline.effectDistance = new Vector2(6, -6);
            }

            if (dim)
            {
                var g = cell.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0.42f;
            }

            if (tap != null || hold != null)
            {
                cell.gameObject.AddComponent<PressAndHold>().Setup(tap, hold);
                if (canPick) cell.gameObject.AddComponent<PressScale>();
            }
            else hit.raycastTarget = false;
        }

        // Oyuncuya kendi notunu düşme: uzun basınca ya da seçim yokken dokununca açılır. Yalnız bu telefonda tutulur.
        void OpenNotes(int id)
        {
            var e = view?.players.FirstOrDefault(p => p.id == id);
            if (e == null) return;
            OpenOverlay(out var col);
            Ui.Label(col, $"{e.name} için notun", 46, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, "Yalnız sen görürsün. Portresinin üstünde yazar.", 30, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);

            void SetNote(string text)
            {
                if (string.IsNullOrEmpty(text)) notes.Remove(id); else notes[id] = text;
                Ui.Clear(overlayRoot);
                dirty = true;
            }

            var quick = new List<(string, Action, Ui.Look)>();
            foreach (var t in new[] { "Şüpheli", "Güvenilir", "Kumpas olabilir", "Yalan söylüyor" })
            {
                string text = t;
                quick.Add((text, () => SetNote(text), notes.TryGetValue(id, out var cur) && cur == text ? Ui.Look.Selected : Ui.Look.Normal));
            }
            ButtonRows(col, quick, 2, 116, 36);

            Ui.Label(col, "Söylediği rol", 38, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            var roles = new List<(string, Action, Ui.Look)>();
            foreach (var r in RoleInfo.All)
            {
                string text = RoleInfo.Name(r) + "?";
                roles.Add((RoleInfo.Name(r), () => SetNote(text), notes.TryGetValue(id, out var cur) && cur == text ? Ui.Look.Selected : Ui.Look.Normal));
            }
            ButtonRows(col, roles, 2, 108, 34);
            if (notes.ContainsKey(id)) Ui.Button(col, "Notu sil", () => SetNote(null), Ui.Look.Danger, 38, 116);
        }

        // Oyuncunun bu telefonda bilinen rolü: ölü, kendisi, Kumpas arkadaşı, açıklanmış Ağa.
        Role? KnownRole(PlayerEntry e)
        {
            return !e.alive ? RoleByName(e.role)
                : e.you ? (view.myRole >= 0 ? (Role?)view.myRole : null)
                : e.teammate ? RoleByName(e.role)
                : e.agaRevealed ? Role.Aga
                : (Role?)null;
        }

        // Rolü bilinmeyen herkes Ahali portresiyle görünür.
        Sprite PortraitSprite(Role? known)
        {
            if (art == null) return null;
            var sprite = art.Portrait(known ?? Role.Ahali);
            return sprite != null ? sprite : art.Portrait(Role.Ahali);
        }

        // Ölüm işareti: sepya portre, portrenin kendi şeklinde kızıl örtü, çapraz iki hançer.
        void AddDeathMark(Image pic, Sprite sprite, Vector2 bladeSize, bool animate)
        {
            var shade = Ui.Panel(pic.transform, Color.clear, "Ortu");
            shade.sprite = sprite;
            shade.preserveAspect = true;
            shade.raycastTarget = false;
            Ui.Fill(shade.rectTransform);

            var blades = Ui.Rect("Hancerler", pic.transform);
            blades.anchorMin = blades.anchorMax = new Vector2(0.5f, 0.5f);
            blades.sizeDelta = bladeSize;
            for (int k = 0; k < 2; k++)
            {
                var blade = Ui.Panel(blades, new Color(1f, 0.72f, 0.66f, 1f), "Hancer");
                blade.sprite = art != null ? art.iconKama : null;
                blade.preserveAspect = true;
                blade.raycastTarget = false;
                Ui.Fill(blade.rectTransform);
                blade.rectTransform.localEulerAngles = new Vector3(0, 0, k == 0 ? 35f : -35f);
            }
            pic.gameObject.AddComponent<DeathMark>().Setup(pic, shade, blades, animate);
        }

        // Adın üstündeki çizgi, yazının genişliği kadar.
        static void StrikeThrough(Text name, float maxWidth)
        {
            var strike = Ui.Panel(name.transform, new Color(0.5f, 0.1f, 0.08f, 0.9f), "Cizgi");
            strike.raycastTarget = false;
            var srt = strike.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(Mathf.Min(name.preferredWidth + 12f, maxWidth), Mathf.Max(4f, name.fontSize / 9f));
        }

        // Divandaki ya da idam edilen oyuncunun büyük portresi ve adı.
        Image BigPortrait(int id, float height, bool deathMark)
        {
            var e = view.players.FirstOrDefault(p => p.id == id);
            if (e == null) return null;
            var known = KnownRole(e);
            var sprite = PortraitSprite(known);
            var pic = Ui.Picture(body, sprite, height);
            var name = Ui.Label(body, e.name + (e.you ? " (sen)" : ""), 56, TextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (deathMark)
            {
                bool animate = !knownDead.Contains(e.id);
                knownDead.Add(e.id);
                AddDeathMark(pic, sprite, new Vector2(height * 0.45f, height * 0.5f), animate);
                StrikeThrough(name, 900f);
            }
            if (known.HasValue && (deathMark || e.you || e.teammate || e.agaRevealed))
                Ui.Label(body, RoleInfo.Name(known.Value), 44, Ui.FactionColor(RoleInfo.FactionOf(known.Value)), TextAnchor.MiddleCenter, FontStyle.Italic);
            if (notes.TryGetValue(e.id, out var note))
                Ui.Label(body, "Notun: " + note, 34, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Italic);
            return pic;
        }

        // Hücrenin alt şeridine tek satır yazı; sığmazsa küçülür.
        static void Band(Text label, float bottom, float top, int maxSize)
        {
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0, bottom);
            rt.anchorMax = new Vector2(1, top);
            rt.offsetMin = new Vector2(4, 0);
            rt.offsetMax = new Vector2(-4, 0);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = maxSize;
        }

        // ------------------------------------------------------------ Sekmeler

        // Rol kartı kapalı durur; basılı tutulunca açılır. Yüz yüze oyunda yanındakiler görmesin diye.
        void RenderRoleTab()
        {
            var card = Ui.Panel(body, Ui.Krem, "RolKarti");
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 1180;
            float side = 60, top = 60, bottom = 60;
            if (Ui.PanelSprite != null)
            {
                card.sprite = Ui.PanelSprite;
                card.type = Image.Type.Sliced;
                card.pixelsPerUnitMultiplier = 0.8f;
                card.color = Color.white;
                side = 110; top = 175; bottom = 175;
            }

            var cover = Ui.Column(card.transform, 24, 0, "Ortu");
            Ui.Fill(cover, side, top, side, bottom);
            cover.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Ui.Space(cover, 60);
            Icon(cover, art != null ? art.iconKeys : null, 220);
            Ui.Label(cover, "Rolünü görmek için\nbasılı tut", 56, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(cover, "Yanındakiler görmesin diye kartın kapalı durur. Parmağını kaldırınca kapanır.", 32, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);

            var secret = Ui.Column(card.transform, 14, 0, "Rol");
            Ui.Fill(secret, side, top - 40, side, bottom - 40);
            var portrait = Ui.Picture(secret, art != null ? art.Portrait(view.myRole) : null, 470);
            var name = Ui.Label(portrait.transform, view.myRoleName, 56, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            FitInside(portrait, 470, name, 0.5f, 0.085f, 0.08f, 56);
            Ui.Label(secret, view.myFaction, 40, Ui.FactionColor(view.myRole >= 0 ? RoleInfo.FactionOf((Role)view.myRole) : Faction.Kasaba), TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(secret, view.myDescription, 32, Ui.Murekkep, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(view.myExtra)) Ui.Label(secret, view.myExtra, 32, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);

            var hold = card.gameObject.AddComponent<HoldToReveal>();
            hold.Setup(secret.gameObject, cover.gameObject);
            if (revealForShot) hold.Reveal(true);

            Ui.Label(body, "Bu oyundaki roller", 40, AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(body, string.Join(", ", view.rolesInGame), 34, TextColor, TextAnchor.MiddleCenter);
        }

        void RenderLogTab()
        {
            Hint("Yalnız sana", 44);
            if (view.myLog.Count == 0) Note("Henüz bir şey yok.");
            foreach (var line in view.myLog) Ui.Label(body, "• " + line, 36, TextColor);
            Ui.Space(body, 20);
            Hint("Herkesin bildikleri", 44);
            if (view.publicLog.Count == 0) Note("Henüz bir şey yok.");
            foreach (var line in view.publicLog) Ui.Label(body, "• " + line, 36, TextColor);
            if (isHost)
            {
                Ui.Space(body, 20);
                SoundToggle(body, "Anlatıcı sesleri");
            }
        }

        // Ses aç/kapa; seçim telefonda saklanır. Sesler yalnız oda sahibinin telefonunda çalar.
        void SoundToggle(Transform parent, string what)
        {
            Button button = null;
            button = Ui.Button(parent, $"{what}: {(Sfx.Enabled ? "açık" : "kapalı")}", () =>
            {
                Sfx.Enabled = !Sfx.Enabled;
                Ui.ButtonText(button).text = $"{what}: {(Sfx.Enabled ? "açık" : "kapalı")}";
                if (Sfx.Enabled) Sfx.Play(Sfx.Cue.Morning);
            }, Ui.Look.Normal, 38, 120);
        }

        // ------------------------------------------------------------ Üst katmanlar

        // Tezhipli dikey pano; içerik kaydırılabilir sütundur. Kapat düğmesi panonun altındadır.
        // Pano belirerek açılır.
        void OpenOverlay(out RectTransform col, string closeLabel = "Kapat")
        {
            Ui.Clear(overlayRoot);
            var group = overlayRoot.GetComponent<CanvasGroup>();
            if (group == null) group = overlayRoot.gameObject.AddComponent<CanvasGroup>();
            if (overlayFade != null) StopCoroutine(overlayFade);
            overlayFade = StartCoroutine(FadeOverlay(group));
            var shade = Ui.Panel(overlayRoot, new Color(0.02f, 0.03f, 0.08f, 0.82f), "Karartma");
            Ui.Fill(shade.rectTransform);

            var card = Ui.Panel(overlayRoot, Ui.Krem, "Kart");
            Ui.Fill(card.rectTransform, 24, 40, 24, 210);
            float padSide = 60, padTop = 60, padBottom = 60;
            if (Ui.PanelSprite != null)
            {
                card.sprite = Ui.PanelSprite;
                card.type = Image.Type.Sliced;
                card.pixelsPerUnitMultiplier = 0.8f;
                card.color = Color.white;
                padSide = 100; padTop = 150; padBottom = 160;
            }
            var scroll = Ui.Scroll(card.transform, out col, 22, 0);
            Ui.Fill((RectTransform)scroll.transform, padSide, padTop, padSide, padBottom);

            var close = Ui.Button(overlayRoot, closeLabel, () => Ui.Clear(overlayRoot), Ui.Look.Primary, 48, 150);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = new Vector2(0, 0);
            crt.anchorMax = new Vector2(1, 0);
            crt.pivot = new Vector2(0.5f, 0);
            crt.sizeDelta = new Vector2(-140, 150);
            crt.anchoredPosition = new Vector2(0, 36);
        }

        // Geri alınamayan işlemler için onay penceresi.
        void Confirm(string title, string text, string okLabel, Action onOk, Sprite icon = null)
        {
            OpenOverlay(out var col, "Vazgeç");
            Ui.Space(col, icon != null ? 30 : 80);
            Icon(col, icon, 170);
            Ui.Label(col, title, 54, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, text, 38, Ui.Murekkep, TextAnchor.MiddleCenter);
            Ui.Space(col, 30);
            Ui.Button(col, okLabel, () => { Ui.Clear(overlayRoot); onOk(); }, Ui.Look.Danger, 48, 150);
        }

        System.Collections.IEnumerator FadeOverlay(CanvasGroup group)
        {
            const float seconds = 0.2f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / seconds;
                yield return null;
            }
            group.alpha = 1f;
        }

        // Roller ansiklopedisi (lobide pencere olarak).
        void ShowRoleCodex()
        {
            OpenOverlay(out var col, "Anladım");
            BuildCodex(col, Ui.Murekkep);
        }

        // Oyundaki bütün roller taraflarına göre; portre, ad, taraf ve yetenek.
        // Oyun sırasında bu oyunda bulunan roller işaretlenir.
        void BuildCodex(Transform col, Color textColor)
        {
            Ui.Label(col, "Roller ansiklopedisi", 50, textColor == Ui.Krem ? Ui.Altin : Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, "Kimin hangi rolde olduğunu yalnız kendisi bilir. Ölenin rolü herkese açıklanır.", 30, textColor, TextAnchor.MiddleCenter, FontStyle.Italic);

            var inGame = view != null ? new HashSet<string>(view.rolesInGame.Select(r => r.Split('×')[0].Trim())) : null;
            foreach (Faction faction in Enum.GetValues(typeof(Faction)))
            {
                Ui.Space(col, 16);
                var header = Ui.Panel(col, Ui.FactionColor(faction), "TarafBasligi");
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
                var title = Ui.Label(header.transform, RoleInfo.FactionName(faction), 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Fill(title.rectTransform);

                foreach (var role in RoleInfo.All.Where(r => RoleInfo.FactionOf(r) == faction))
                    CodexEntry(col, role, inGame != null && inGame.Contains(RoleInfo.Name(role)), textColor);
            }
        }

        void CodexEntry(Transform parent, Role role, bool inThisGame, Color textColor)
        {
            var row = Ui.Rect("Rol", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.padding = new RectOffset(0, 0, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperLeft;

            var pic = Ui.Picture(row, art != null ? art.Portrait(role) : null, 230);
            var ple = pic.GetComponent<LayoutElement>();
            ple.preferredWidth = 180;
            ple.minWidth = 180;

            var text = Ui.Column(row, 6, 0, "Aciklama");
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Color color = Ui.FactionColor(RoleInfo.FactionOf(role));
            if (textColor == Ui.Krem) color = Color.Lerp(color, Color.white, 0.55f);
            string mark = inThisGame ? $"  <size=26><color={Ui.Hex(textColor == Ui.Krem ? Ui.Altin : Ui.Kirmizi)}>• bu oyunda</color></size>" : "";
            Ui.Label(text, RoleInfo.Name(role) + mark, 42, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(text, RoleInfo.Description(role), 30, textColor);
        }
    }
}
