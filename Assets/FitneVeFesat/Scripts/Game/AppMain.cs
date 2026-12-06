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
        int dayAnswerSelected = -1;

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
            }
            Application.targetFrameRate = 30;
            Application.runInBackground = true;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            playerName = PlayerPrefs.GetString(PrefName, "");
            BuildCanvas();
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
                    host.Balance.FirstDaySeconds = 2f;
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
                            dayAnswerSelected = -1;
                            Buzz(v.phase);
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
                        case PromptModes.Muneccim:
                            Send(Commands.Muneccim, Pick(v.options), autoRng.Next(v.choices2.Count));
                            break;
                    }
                    Send(Commands.Confirm);
                }
                else if (!v.alive && v.promptMode == PromptModes.Answer && !v.confirmed && v.options.Count > 0)
                {
                    Send(Commands.Answer, Pick(v.options), autoRng.Next(2));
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
                ShowRoleCard();
                Invoke(nameof(TakeRoleShot), 0.5f);
            }
        }

        void TakeRoleShot()
        {
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shotDir, $"{playerName}_{shotIndex++:00}_Rol_karti.png"));
            Invoke(nameof(OpenCodexForShot), 0.3f);
        }

        void OpenCodexForShot()
        {
            ShowRoleCodex();
            Invoke(nameof(TakeCodexShot), 0.6f);
        }

        void TakeCodexShot()
        {
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(shotDir, $"{playerName}_{shotIndex++:00}_Roller.png"));
            Invoke(nameof(CloseOverlay), 0.3f);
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

            pageRoot = Ui.Rect("Sayfa", root);
            Ui.Fill(pageRoot);
            overlayRoot = Ui.Rect("Ustkatman", root);
            Ui.Fill(overlayRoot);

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
            bodyScroll = Ui.Scroll(pageRoot, out body, 24, 48);
            Ui.Fill((RectTransform)bodyScroll.transform);
        }

        void RenderLobby()
        {
            if (lobby == null) return;
            Ui.Clear(body);
            Ui.Space(body, 30);
            Banner(body, lobby.room, 70, 260);
            if (isHost)
                Ui.Label(body, $"Oda adresi: <b>{lobby.hostAddress}</b>\nArkadaşların aynı Wi-Fi ağında odayı listede görür ya da bu adresi yazar.", 38, Ui.Krem, TextAnchor.MiddleCenter);
            Ui.Space(body, 10);

            int count = lobby.players.Count;
            Ui.Label(body, $"Oyuncular ({count}/{lobby.maxPlayers})", 48, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            foreach (var p in lobby.players)
            {
                string line = p.name + (p.isHost ? "  <color=#9E2B25>(oda sahibi)</color>" : "") + (p.name == playerName ? "  <i>(sen)</i>" : "");
                Ui.Button(body, line, null, p.name == playerName ? Ui.Look.Primary : Ui.Look.Normal, 46, 120);
            }
            Ui.Space(body, 20);
            Ui.Label(body, "Roller", 48, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Button(body, "Bütün rolleri tanı", ShowRoleCodex, Ui.Look.Normal, 44, 130);
            Ui.Space(body, 20);

            if (isHost)
            {
                bool ok = count >= lobby.minPlayers && count <= lobby.maxPlayers;
                Ui.Button(body, ok ? "Oyunu başlat" : $"En az {lobby.minPlayers} oyuncu gerekli", () => Send(Commands.Start),
                    ok ? Ui.Look.Confirm : Ui.Look.Muted, 54, 170, ok);
            }
            else
            {
                Ui.Label(body, "Oda sahibinin oyunu başlatması bekleniyor…", 42, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);
            }

            string msg = !string.IsNullOrEmpty(message) ? message : lobby.message;
            if (!string.IsNullOrEmpty(msg)) Ui.Label(body, msg, 40, new Color32(0xFF, 0xB4, 0xA8, 0xFF), TextAnchor.MiddleCenter);

            Ui.Space(body, 40);
            Ui.Button(body, isHost ? "Odayı kapat" : "Odadan çık", () => Leave(), Ui.Look.Danger, 44, 130);
        }

        // ------------------------------------------------------------ Oyun

        const float HeaderHeight = 340f;

        void BuildGamePage()
        {
            var header = Ui.Panel(pageRoot, new Color(0, 0, 0, 0.35f), "Baslik");
            var hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0, 1);
            hrt.anchorMax = new Vector2(1, 1);
            hrt.pivot = new Vector2(0.5f, 1);
            hrt.sizeDelta = new Vector2(0, HeaderHeight);
            hrt.anchoredPosition = Vector2.zero;

            phaseText = Ui.Label(header.transform, "", 58, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(phaseText.rectTransform, 40, 10, 330, 130);

            timerText = Ui.Label(header.transform, "", 80, Ui.Krem, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(timerText.rectTransform, 750, 10, 40, 130);

            // Kalan süre çubuğu: atlas çerçevesi, içinde azalan dolgu.
            var frame = Ui.Panel(header.transform, Ui.Krem, "SureCercevesi");
            if (Ui.ProgressSprite != null)
            {
                Ui.Skin(frame, Ui.ProgressSprite, 64);
                frame.color = Color.white;
            }
            Place(frame.rectTransform, 40, 140, 40, 64);
            timerFrame = frame.gameObject;
            var inner = Ui.Rect("SureIc", frame.transform);
            Ui.Fill(inner, 46, 13, 46, 13);
            var fill = Ui.Panel(inner, new Color(0.62f, 0.17f, 0.15f, 0.8f), "SureDolgu");
            timerFill = fill.rectTransform;
            timerFill.anchorMin = Vector2.zero;
            timerFill.anchorMax = Vector2.one;
            timerFill.offsetMin = Vector2.zero;
            timerFill.offsetMax = Vector2.zero;

            var buttons = Ui.Row(header.transform, 24, 110);
            Place(buttons, 40, 216, 40, 110);
            Ui.Button(buttons, "Rolüm", ShowRoleCard, Ui.Look.Primary, 44, 110);
            Ui.Button(buttons, "Günlük", ShowLog, Ui.Look.Normal, 44, 110);

            bodyScroll = Ui.Scroll(pageRoot, out body, 24, 48);
            Ui.Fill((RectTransform)bodyScroll.transform, 0, HeaderHeight, 0, 0);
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

        bool Night => view != null && view.phase == (int)Phase.Night;
        bool Day => view != null && view.phase != (int)Phase.Night && view.phase != (int)Phase.GameOver;
        Color TextColor => Day ? Ui.Murekkep : Ui.Krem;
        Color AccentColor => Day ? Ui.Kirmizi : Ui.Altin;

        string NameOf(int id)
        {
            var e = view.players.FirstOrDefault(p => p.id == id);
            return e != null ? e.name : "?";
        }

        void RenderGame()
        {
            if (view == null) return;
            // Aşama değişince sayfa başa döner; aynı aşamada kaydırma yeri korunur.
            string phaseKey = $"{view.round}-{view.phase}";
            float scroll = bodyScroll != null && phaseKey == renderedPhase ? bodyScroll.verticalNormalizedPosition : 1f;
            renderedPhase = phaseKey;

            if (Day) SetBackdrop(false, 0f, Ui.Parsomen);
            else SetBackdrop(true, 0.28f, Ui.Gece);
            phaseText.text = view.phaseTitle;
            phaseText.color = AccentColor;
            timerText.color = TextColor;

            Ui.Clear(body);
            if (!view.alive && !view.over)
                Ui.Label(body, "Öldün. Oyunu izliyorsun; tartışmada konuşma.", 38, Day ? Ui.Kirmizi : new Color32(0xFF, 0xB4, 0xA8, 0xFF), TextAnchor.MiddleCenter, FontStyle.Italic);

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

            if (!string.IsNullOrEmpty(message))
                Ui.Label(body, message, 38, Ui.Kirmizi, TextAnchor.MiddleCenter);

            Canvas.ForceUpdateCanvases();
            if (bodyScroll != null) bodyScroll.verticalNormalizedPosition = scroll;
        }

        Button PlayerButton(Transform parent, int id, string extra, bool selected, Action onClick, bool interactable = true)
        {
            string label = NameOf(id) + (string.IsNullOrEmpty(extra) ? "" : $"  <size=34>{extra}</size>");
            return Ui.Button(parent, label, onClick == null ? null : new UnityEngine.Events.UnityAction(onClick),
                selected ? Ui.Look.Selected : Ui.Look.Normal, 46, 130, interactable);
        }

        void RenderNight()
        {
            if (!view.alive)
            {
                if (view.promptMode == PromptModes.Answer)
                {
                    Ui.Label(body, view.promptText, 46, Ui.Krem);
                    bool verdict = view.choices2.Count > 0;
                    foreach (int id in view.options)
                    {
                        int target = id;
                        PlayerButton(body, id, "", view.selected == id, () =>
                        {
                            dayAnswerSelected = target;
                            Send(Commands.Answer, target, verdict ? Math.Max(0, view.selected2) : -1);
                        });
                    }
                    if (verdict)
                    {
                        var row = Ui.Row(body, 20, 130);
                        for (int i = 0; i < view.choices2.Count; i++)
                        {
                            int choice = i;
                            int chosen = view.selected >= 0 ? view.selected : dayAnswerSelected;
                            Ui.Button(row, view.choices2[i], () => { if (chosen >= 0) Send(Commands.Answer, chosen, choice); },
                                view.selected2 == i ? Ui.Look.Selected : Ui.Look.Normal, 44, 130);
                        }
                    }
                    if (view.confirmed) Ui.Label(body, "Yanıtın iletildi. Gece bitene kadar değiştirebilirsin.", 38, Ui.Altin, TextAnchor.MiddleCenter, FontStyle.Italic);
                }
                else
                {
                    Ui.Label(body, "Gece sürüyor. Yaşayanlar seçimlerini yapıyor…", 44, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);
                }
                return;
            }

            Ui.Label(body, "Gece çöktü. Kimse konuşmasın; herkes telefonuna baksın.", 36, Ui.Altin, TextAnchor.MiddleCenter, FontStyle.Italic);

            Sprite icon = null;
            if (art != null)
            {
                if (view.promptMode == PromptModes.Claim) icon = art.iconKeys;
                else if (view.promptMode == PromptModes.Execute) icon = art.iconScale;
                else if (view.myRole >= 0) icon = art.Icon((Role)view.myRole);
            }
            Icon(body, icon, 180);
            Ui.Label(body, view.promptText, 46, Ui.Krem, TextAnchor.MiddleCenter);

            switch (view.promptMode)
            {
                case PromptModes.Target:
                    foreach (int id in view.options)
                    {
                        int target = id;
                        var e = view.players.First(p => p.id == id);
                        string extra = e.teammate ? $"<color=#9E2B25>[{e.role}]</color>" : (e.you ? "(sen)" : "");
                        PlayerButton(body, id, extra, view.selected == id, () => Send(Commands.NightTarget, target));
                    }
                    break;

                case PromptModes.Claim:
                    var grid = Ui.Grid(body, 2, 120);
                    for (int i = 0; i < view.choices2.Count; i++)
                    {
                        int role = i;
                        Ui.Button(grid, view.choices2[i], () => Send(Commands.Claim, role), view.selected2 == i ? Ui.Look.Selected : Ui.Look.Normal, 42, 120);
                    }
                    break;

                case PromptModes.Execute:
                    var row = Ui.Row(body, 20, 140);
                    Ui.Button(row, "İnfaz et", () => Send(Commands.Execute, 1), view.executeOn ? Ui.Look.Danger : Ui.Look.Normal, 46, 140);
                    Ui.Button(row, "Bağışla", () => Send(Commands.Execute, 0), !view.executeOn ? Ui.Look.Selected : Ui.Look.Normal, 46, 140);
                    break;

                case PromptModes.Muneccim:
                    Ui.Label(body, "Ölüler", 42, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
                    foreach (int id in view.options)
                    {
                        int dead = id;
                        var e = view.players.First(p => p.id == id);
                        PlayerButton(body, id, $"({e.role})", view.selected == id, () => Send(Commands.Muneccim, dead, -1));
                    }
                    Ui.Label(body, "Soru", 42, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
                    for (int i = 0; i < view.choices2.Count; i++)
                    {
                        int q = i;
                        Ui.Button(body, view.choices2[i], () => Send(Commands.Muneccim, -1, q), view.selected2 == i ? Ui.Look.Selected : Ui.Look.Normal, 40, 120);
                    }
                    break;
            }

            Ui.Space(body, 20);
            if (view.confirmed)
                Ui.Button(body, "Onaylandı ✓  Ötekiler bekleniyor", null, Ui.Look.Muted, 44, 150, false);
            else
                Ui.Button(body, "Geceyi onayla", () => Send(Commands.Confirm), Ui.Look.Confirm, 50, 160);
        }

        void RenderMorning()
        {
            Banner(body, "Sabah oldu", 64, 220);
            foreach (var line in view.morningPublic) Ui.Label(body, "• " + line, 46, Ui.Murekkep);
            if (view.morningPrivate.Count > 0)
            {
                Ui.Space(body, 20);
                Ui.Label(body, "Yalnız sana", 44, Ui.Kirmizi, TextAnchor.MiddleLeft, FontStyle.Bold);
                foreach (var line in view.morningPrivate) Ui.Label(body, "• " + line, 44, Ui.Murekkep);
            }
            Ui.Space(body, 20);
            Ui.Label(body, "Notlarını oku; tartışma birazdan başlıyor.", 36, Ui.Gri, TextAnchor.MiddleCenter, FontStyle.Italic);
            Ui.Space(body, 10);
            RenderTown();
        }

        // ------------------------------------------------------------ Kasaba halkı

        static Role? RoleByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var r in RoleInfo.All)
                if (RoleInfo.Name(r) == name) return r;
            return null;
        }

        // Oyuncu ızgarası. Rolü bilinmeyen herkes Ahali portresiyle görünür; oyuncu kendi rolünü,
        // Kumpas üyeleri birbirini, herkes kimliğini açıklamış Ağa'yı görür.
        // Ölenin gerçek rolü açılır: portre sepyaya döner, kızıl örtü ve çapraz hançerler gelir, adının üstü çizilir.
        // O ekranda ilk kez görülen ölüm canlandırılır.
        void RenderTown()
        {
            Ui.Label(body, "Kasaba halkı", 44, Ui.Kirmizi, TextAnchor.MiddleLeft, FontStyle.Bold);
            var grid = Ui.Grid(body, 4, 340, 16);
            var newlyDead = new List<int>();

            foreach (var e in view.players)
            {
                Role? known = KnownRole(e);
                Sprite sprite = PortraitSprite(known);

                var cell = Ui.Rect("Oyuncu", grid);
                var pic = Ui.Panel(cell, Color.white, "Portre");
                pic.sprite = sprite;
                pic.preserveAspect = true;
                if (sprite == null) pic.color = new Color(1, 1, 1, 0.15f);
                var prt = pic.rectTransform;
                prt.anchorMin = new Vector2(0, 0.25f);
                prt.anchorMax = Vector2.one;
                prt.offsetMin = prt.offsetMax = Vector2.zero;

                Color nameColor = e.alive ? Ui.Murekkep : new Color(0.42f, 0.33f, 0.25f);
                var name = Ui.Label(cell, e.name, 30, nameColor, TextAnchor.MiddleCenter, e.you ? FontStyle.Bold : FontStyle.Normal);
                Band(name, 0.12f, 0.25f, 30);

                string sub = !e.alive ? e.role
                    : e.you ? (known.HasValue ? RoleInfo.Name(known.Value) + " (sen)" : "sen")
                    : known.HasValue ? RoleInfo.Name(known.Value) + (e.agaRevealed ? " (açıkladı)" : "")
                    : "";
                if (!e.connected) sub = (sub.Length > 0 ? sub + " · " : "") + "bağlantı yok";
                if (sub.Length > 0)
                {
                    Color subColor = known.HasValue ? Ui.FactionColor(RoleInfo.FactionOf(known.Value)) : Ui.Gri;
                    var subLabel = Ui.Label(cell, sub, 24, subColor, TextAnchor.MiddleCenter, FontStyle.Italic);
                    Band(subLabel, 0f, 0.12f, 24);
                }

                if (!e.alive)
                {
                    bool animate = !knownDead.Contains(e.id);
                    if (animate) newlyDead.Add(e.id);
                    AddDeathMark(pic, sprite, new Vector2(150, 170), animate);
                    StrikeThrough(name, 236f);
                }
                else if (e.id == view.accused)
                {
                    // Divandaki oyuncunun hücresi kızıl çerçeveyle belirtilir.
                    var outline = pic.gameObject.AddComponent<Outline>();
                    outline.effectColor = Ui.KumpasRengi;
                    outline.effectDistance = new Vector2(5, -5);
                }
            }
            foreach (int id in newlyDead) knownDead.Add(id);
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

        // Rolü bilinmeyen herkes Ahali portresiyle görünür. Portresi henüz olmayan rol (Müneccim) de öyle.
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
            Ui.Fill(shade.rectTransform);

            var blades = Ui.Rect("Hancerler", pic.transform);
            blades.anchorMin = blades.anchorMax = new Vector2(0.5f, 0.5f);
            blades.sizeDelta = bladeSize;
            for (int k = 0; k < 2; k++)
            {
                var blade = Ui.Panel(blades, new Color(1f, 0.72f, 0.66f, 1f), "Hancer");
                blade.sprite = art != null ? art.iconKama : null;
                blade.preserveAspect = true;
                Ui.Fill(blade.rectTransform);
                blade.rectTransform.localEulerAngles = new Vector3(0, 0, k == 0 ? 35f : -35f);
            }
            pic.gameObject.AddComponent<DeathMark>().Setup(pic, shade, blades, animate);
        }

        // Adın üstündeki çizgi, yazının genişliği kadar.
        static void StrikeThrough(Text name, float maxWidth)
        {
            var strike = Ui.Panel(name.transform, new Color(0.5f, 0.1f, 0.08f, 0.9f), "Cizgi");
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
            var name = Ui.Label(body, e.name + (e.you ? " (sen)" : ""), 56, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (deathMark)
            {
                bool animate = !knownDead.Contains(e.id);
                knownDead.Add(e.id);
                AddDeathMark(pic, sprite, new Vector2(height * 0.45f, height * 0.5f), animate);
                StrikeThrough(name, 900f);
            }
            if (known.HasValue && (deathMark || e.you || e.teammate || e.agaRevealed))
                Ui.Label(body, RoleInfo.Name(known.Value), 44, Ui.FactionColor(RoleInfo.FactionOf(known.Value)), TextAnchor.MiddleCenter, FontStyle.Italic);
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

        void RenderDayActions()
        {
            if (view.canReveal)
            {
                Icon(body, art != null ? art.iconScale : null, 140);
                Ui.Button(body, "Kimliğimi açıkla: Ben Ağa'yım", () => Send(Commands.Reveal), Ui.Look.Danger, 46, 150);
            }

            if (view.canJail)
            {
                Icon(body, art != null ? art.iconKeys : null, 140);
                Ui.Label(body, "Bu gece kimi zindana atacaksın? (Gizli; yalnız sen görürsün)", 40, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
                foreach (int id in view.jailOptions)
                {
                    int target = id;
                    bool sel = view.jailSelected == id;
                    PlayerButton(body, id, "", sel, () => Send(Commands.Jail, sel ? -1 : target));
                }
            }
        }

        bool FirstDay => view != null && view.phase == (int)Phase.Discussion && view.round == 1;

        void RenderDiscussion()
        {
            if (FirstDay)
            {
                Banner(body, "İlk gün", 64, 220);
                Ui.Label(body, "Tanışın, ilk şüphelerinizi paylaşın. Bugün oylama yok; gece birazdan çökecek.", 38, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
                Ui.Label(body, "Rolüne bakmayı unutma: üstteki \"Rolüm\" düğmesi.", 34, Ui.Gri, TextAnchor.MiddleCenter, FontStyle.Italic);
            }
            else
            {
                Banner(body, "Yüz yüze tartışın!", 60, 220);
                Ui.Label(body, "Kimden şüpheleniyorsunuz? Süre bitince oylama başlar.", 38, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
                if (view.alive) RenderDayActions();
            }
            Ui.Space(body, 10);
            RenderTown();
        }

        void RenderVoting()
        {
            if (!string.IsNullOrEmpty(view.dayNotice))
                Ui.Label(body, view.dayNotice, 40, Ui.KasabaRengi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(body, $"Divana çıkarmak için {view.votesNeeded} oy gerekli (toplam oy gücü {view.votePowerTotal}).", 40, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(body, $"Bugün kalan yargılama: {view.trialsLeft}", 34, Ui.Gri, TextAnchor.MiddleCenter, FontStyle.Italic);
            if (view.alive)
            {
                Ui.Label(body, "Divana çıkmasını istediğin kişiyi seç. Biri yeterli oyu alınca yargılama hemen başlar.", 34, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
                foreach (int id in view.voteOptions)
                {
                    int target = id;
                    var e = view.players.First(p => p.id == id);
                    PlayerButton(body, id, $"<color=#9E2B25>{e.votes} oy</color>", view.myVote == id, () => Send(Commands.Vote, target));
                }
                Ui.Button(body, view.myVote >= 0 ? "Oyumu geri çek (çekimser)" : "Çekimserim", () => Send(Commands.Vote, -1), Ui.Look.Muted, 42, 130);
                RenderDayActions();
            }
            else
            {
                foreach (var e in view.players.Where(p => p.alive))
                    Ui.Label(body, $"{e.name}: {e.votes} oy", 44, Ui.Murekkep);
            }
        }

        string AccusedName => view.accused >= 0 ? NameOf(view.accused) : "?";
        bool IAmAccused => view.accused >= 0 && view.accused == view.you;

        void RenderDefense()
        {
            Banner(body, "Divan", 64, 220);
            BigPortrait(view.accused, 480, false);
            if (IAmAccused)
                Ui.Label(body, "Divandasın! Kendini yüksek sesle savun; herkes seni dinliyor.", 42, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            else
                Ui.Label(body, $"{AccusedName} divana çıkarıldı. Savunmasını dinleyin; birazdan hüküm vereceksiniz.", 38, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
            if (view.alive) RenderDayActions();
        }

        void RenderJudgement()
        {
            Banner(body, "Hüküm", 64, 220);
            BigPortrait(view.accused, 380, false);
            if (view.canJudge)
            {
                Ui.Label(body, $"{AccusedName} suçlu mu? Hükmün gizlidir; süre bitene kadar değiştirebilirsin.", 38, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
                var row = Ui.Row(body, 20, 150);
                Ui.Button(row, "Suçlu", () => Send(Commands.Judge, view.myVerdict == 1 ? -1 : 1), view.myVerdict == 1 ? Ui.Look.Danger : Ui.Look.Normal, 50, 150);
                Ui.Button(row, "Masum", () => Send(Commands.Judge, view.myVerdict == 0 ? -1 : 0), view.myVerdict == 0 ? Ui.Look.Confirm : Ui.Look.Normal, 50, 150);
                Ui.Label(body, view.myVerdict == 1 ? "Hükmün: Suçlu" : view.myVerdict == 0 ? "Hükmün: Masum" : "Henüz hüküm vermedin (çekimser sayılırsın).",
                    36, view.myVerdict >= 0 ? Ui.Kirmizi : Ui.Gri, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else if (IAmAccused)
                Ui.Label(body, "Kasaba hükmünü veriyor. Bekle.", 42, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            else
                Ui.Label(body, $"Kasaba {AccusedName} için hükmünü veriyor.", 38, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
            if (view.alive) RenderDayActions();
        }

        void RenderLastWords()
        {
            Banner(body, "Son sözler", 64, 220);
            BigPortrait(view.accused, 480, false);
            if (!string.IsNullOrEmpty(view.dayNotice))
                Ui.Label(body, view.dayNotice, 40, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(body, IAmAccused ? "Suçlu bulundun. Son sözlerini söyle." : "Son sözleri dinleniyor…", 40, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
            if (view.alive) RenderDayActions();
        }

        void RenderExecution()
        {
            Banner(body, "İdam", 64, 220);
            BigPortrait(view.executed, 560, true);
            var e = view.players.FirstOrDefault(p => p.id == view.executed);
            if (e != null)
                Ui.Label(body, $"{e.name} idam edildi. Rolü: {e.role}.", 42, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(body, "Gece birazdan çökecek.", 36, Ui.Gri, TextAnchor.MiddleCenter, FontStyle.Italic);
        }

        void RenderGameOver()
        {
            Ui.Space(body, 10);
            // Sonuç başlığı şeride kısa hâliyle yazılır, açıklaması altına.
            string result = view.resultTitle ?? "";
            int colon = result.IndexOf(':');
            Banner(body, colon > 0 ? result.Substring(0, colon) : result, 62, 260);
            if (colon > 0) Ui.Label(body, result.Substring(colon + 1).Trim(), 44, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);
            if (view.winners.Count > 0)
                Ui.Label(body, "Kazananlar: " + string.Join(", ", view.winners), 44, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Space(body, 20);
            Ui.Label(body, "Roller", 46, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            foreach (var line in view.finalRoles) Ui.Label(body, line, 42, Ui.Krem);
            Ui.Space(body, 30);
            if (isHost) Ui.Button(body, "Yeni oyun (lobiye dön)", () => Send(Commands.Restart), Ui.Look.Confirm, 50, 160);
            else Ui.Label(body, "Oda sahibi yeni oyun başlatabilir.", 38, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);
            Ui.Button(body, "Ana menü", () => Leave(), Ui.Look.Danger, 44, 130);
            Ui.Space(body, 20);
            Ui.Label(body, "Olanlar", 46, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            foreach (var line in view.publicLog) Ui.Label(body, "• " + line, 38, Ui.Krem);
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
            Ui.Fill(card.rectTransform, 30, 50, 30, 220);
            float padSide = 60, padTop = 60, padBottom = 60;
            if (Ui.PanelSprite != null)
            {
                card.sprite = Ui.PanelSprite;
                card.type = Image.Type.Sliced;
                card.pixelsPerUnitMultiplier = 0.8f;
                card.color = Color.white;
                padSide = 105; padTop = 150; padBottom = 170;
            }
            var scroll = Ui.Scroll(card.transform, out col, 22, 0);
            Ui.Fill((RectTransform)scroll.transform, padSide, padTop, padSide, padBottom);

            var close = Ui.Button(overlayRoot, closeLabel, () => Ui.Clear(overlayRoot), Ui.Look.Primary, 48, 150);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = new Vector2(0, 0);
            crt.anchorMax = new Vector2(1, 0);
            crt.pivot = new Vector2(0.5f, 0);
            crt.sizeDelta = new Vector2(-160, 150);
            crt.anchoredPosition = new Vector2(0, 40);
        }

        void ShowRoleCard()
        {
            if (view == null) return;
            OpenOverlay(out var col);

            // Portre; rol adı portrenin altındaki boş kartuşa yazılır.
            var portrait = Ui.Picture(col, art != null ? art.Portrait(view.myRole) : null, 660);
            var name = Ui.Label(portrait.transform, view.myRoleName, 56, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            FitInside(portrait, 660, name, 0.5f, 0.085f, 0.08f, 56);

            // Taraf rozeti
            if (Ui.BadgeSprite != null)
            {
                var badge = Ui.Picture(col, Ui.BadgeSprite, 170);
                var faction = Ui.Label(badge.transform, view.myFaction, 32, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
                FitInside(badge, 170, faction, 0.72f, 0.4f, 0.55f, 32);
            }
            else Ui.Label(col, view.myFaction, 46, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);

            Ui.Label(col, view.myDescription, 40, Ui.Murekkep);
            if (!string.IsNullOrEmpty(view.myExtra)) Ui.Label(col, view.myExtra, 40, Ui.Kirmizi, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Space(col, 10);
            Ui.Label(col, "Bu oyundaki roller", 40, Ui.Murekkep, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(col, string.Join(", ", view.rolesInGame), 38, Ui.Murekkep);
            Ui.Space(col, 10);
            Ui.Button(col, "Bütün roller", ShowRoleCodex, Ui.Look.Normal, 42, 130);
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

        // Roller ansiklopedisi: oyundaki bütün roller taraflarına göre; portre, ad, taraf ve yetenek.
        // Oyun sırasında açılırsa bu oyunda bulunan roller işaretlenir.
        void ShowRoleCodex()
        {
            OpenOverlay(out var col, "Anladım");
            Ui.Label(col, "Roller ansiklopedisi", 52, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, "Kimin hangi rolde olduğunu yalnız kendisi bilir. Ölenin rolü herkese açıklanır.", 32, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);

            var inGame = view != null ? new HashSet<string>(view.rolesInGame) : null;
            foreach (Faction faction in Enum.GetValues(typeof(Faction)))
            {
                Ui.Space(col, 16);
                var header = Ui.Panel(col, Ui.FactionColor(faction), "TarafBasligi");
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
                var title = Ui.Label(header.transform, RoleInfo.FactionName(faction), 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Fill(title.rectTransform);

                foreach (var role in RoleInfo.All.Where(r => RoleInfo.FactionOf(r) == faction))
                    CodexEntry(col, role, inGame != null && inGame.Contains(RoleInfo.Name(role)));
            }
        }

        void CodexEntry(Transform parent, Role role, bool inThisGame)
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

            var pic = Ui.Picture(row, art != null ? art.Portrait(role) : null, 250);
            var ple = pic.GetComponent<LayoutElement>();
            ple.preferredWidth = 190;
            ple.minWidth = 190;

            var text = Ui.Column(row, 6, 0, "Aciklama");
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Color color = Ui.FactionColor(RoleInfo.FactionOf(role));
            string mark = inThisGame ? $"  <size=26><color={Ui.Hex(Ui.Kirmizi)}>• bu oyunda</color></size>" : "";
            Ui.Label(text, RoleInfo.Name(role) + mark, 42, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(text, RoleInfo.Description(role), 30, Ui.Murekkep);
        }

        void ShowLog()
        {
            if (view == null) return;
            OpenOverlay(out var col);
            Ui.Label(col, "Yalnız sana", 48, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (view.myLog.Count == 0) Ui.Label(col, "Henüz bir şey yok.", 40, Ui.Gri);
            foreach (var line in view.myLog) Ui.Label(col, "• " + line, 38, Ui.Murekkep);
            Ui.Space(col, 20);
            Ui.Label(col, "Herkesin bildikleri", 48, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            if (view.publicLog.Count == 0) Ui.Label(col, "Henüz bir şey yok.", 40, Ui.Gri);
            foreach (var line in view.publicLog) Ui.Label(col, "• " + line, 38, Ui.Murekkep);
        }
    }
}
