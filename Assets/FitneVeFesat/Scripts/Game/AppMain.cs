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
    //   -ayar-deneme      (-oda-kur ve -ekran-goruntusu ile) oda ayarları penceresini kaydeder, sonra kapanır
    //   -basit            (oda sahibinde) bu oda Basit modda oynanır; kayıtlı ayarlar değişmez
    public class AppMain : MonoBehaviour
    {
        enum Page { Menu, Play, Settings, Lobby, Game }

        public ArtLibrary art;

        Page page = Page.Menu;
        HostSession host;
        readonly EndOfGameAds endAds = new EndOfGameAds();
        public IEndAdProvider AdProvider { private get; set; }
        GameClient client;
        ReturnTicket returnTicket;
        Hello pendingHello;
        string joiningAddress;
        float joinDeadline;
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
        PortraitBackdrop sceneArt;
        Image sceneShade;
        RectTransform timerFill;
        GameObject timerFrame;
        Text phaseText;
        Image phaseIcon;
        Text timerText;
        GameObject timerDial;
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
        // Açılış kartları bitip menü belirirken müzik başlar.
        bool introDone;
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
        int shotWidth;
        int shotIndex;
        bool roleShotTaken;
        bool settingsShots;
        bool simpleRoom;
        string renderedPhase = "";

        const string PrefName = "oyuncu_adi";
        const string PrefAddress = "son_adres";
        const string PrefKeepAwake = "ekran_acik_kalsin";
        const string PrefVibration = "titresim";
        const string PrefRoomSettings = "oda_ayarlari";

        // Oda ayarları: oda sahibi düzenler (bu telefonda saklanır), ötekiler lobide görür.
        RoomSettings mySettings;
        GameObject settingsPanel;

        // ------------------------------------------------------------ Yaşam döngüsü

        void Awake()
        {
            Ui.Art = art;
            Application.targetFrameRate = 30;
            Application.runInBackground = true;
            ApplyPreferences();
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            playerName = PlayerPrefs.GetString(PrefName, "");
            returnTicket = new ReturnTicket(Application.isMobilePlatform ? Application.temporaryCachePath : null);
            Sfx.Init(gameObject);
            Music.Init(gameObject);
            BuildCanvas();
            ShowStudioIntro();
        }

        void Start()
        {
            if (!Application.isEditor && Application.platform != RuntimePlatform.WindowsPlayer) return;
            var args = Environment.GetCommandLineArgs();
            string argName = Arg(args, "-ad");
            if (!string.IsNullOrEmpty(argName)) playerName = argName;
            autoPlay = args.Contains("-otomatik");
            fast = args.Contains("-hizli");
            settingsShots = args.Contains("-ayar-deneme");
            simpleRoom = args.Contains("-basit");
            shotDir = Arg(args, "-ekran-goruntusu");
            if (int.TryParse(Arg(args, "-gorsel-genislik"), out int width)) shotWidth = Mathf.Clamp(width, 0, 1440);
            if (args.Contains("-menu-deneme") && !string.IsNullOrEmpty(shotDir))
            {
                StartCoroutine(MenuShots());
                return;
            }
            if (int.TryParse(Arg(args, "-otomatik-basla"), out int n)) autoStartCount = n;

            string pos = Arg(args, "-pencere");
            if (!string.IsNullOrEmpty(pos))
            {
                var parts = pos.Split(',');
                if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                    UnityEngine.Screen.MoveMainWindowTo(UnityEngine.Screen.mainWindowDisplayInfo, new Vector2Int(x, y));
            }

            if (args.Contains("-oda-kur")) CreateRoom();
            else
            {
                // "-katil kesif": telefondaki gibi yerel ağda ilk bulunan odaya katıl; başka değer adrestir.
                string join = Arg(args, "-katil");
                if (join == "kesif")
                {
                    joinByDiscovery = true;
                    OpenPage(Page.Play);
                }
                else if (RoomAddress.Parse(join, out var address, out var port)) JoinRoom(address, port, true);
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
            Music.Want(WantedMusic());

            if (page == Page.Play && Time.realtimeSinceStartup >= nextRoomsCheck)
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
            if (client != null || !SaveName()) return;
            try
            {
                host = new HostSession();
                mySettings = LoadRoomSettings();
                host.Settings = mySettings.Copy();
                if (simpleRoom) host.Settings.mode = (int)RoomSettings.Mode.Basit;
                if (fast)
                    host.Tune = b =>
                    {
                        b.FirstDaySeconds = 9f;   // Ekran görüntüsü sırası (rol kartı, roller, not) için yeterli süre.
                        b.NightSeconds = 3f;
                        b.MorningSeconds = 1f;
                        b.DiscussionSeconds = 2f;
                        b.VotingSeconds = 3f;
                        b.DefenseSeconds = 1.5f;
                        b.JudgementSeconds = 2.5f;
                        b.LastWordsSeconds = 1.5f;
                        b.ExecutionSeconds = 2f;
                        b.VotingResumeMinSeconds = 2f;
                    };
                host.Start($"{playerName} odası");
                ConnectClient("127.0.0.1", host.Port, host.Token);
            }
            catch (Exception e)
            {
                host?.Stop();
                host = null;
                PlayError("Oda kurulamadı. " + e.Message);
            }
        }

        void JoinRoom(string address, int port, bool fromArgs = false)
        {
            if (client != null || (!fromArgs && !SaveName())) return;
            if (string.IsNullOrWhiteSpace(playerName)) playerName = "Oyuncu";
            try
            {
                ConnectClient(address.Trim(), port, "");
            }
            catch (Exception e)
            {
                PlayError(e.Message);
            }
        }

        void ConnectClient(string address, int port, string token)
        {
            var connection = new GameClient();
            connection.BeginConnect(address, port);
            client = connection;
            joiningAddress = port == NetConfig.TcpPort ? address : $"{address}:{port}";
            pendingHello = new Hello
            {
                name = playerName, token = token,
                ticket = host == null ? returnTicket.For(joiningAddress, playerName) : ""
            };
            joinDeadline = Time.realtimeSinceStartup + 4f;
            finder.Stop();
            message = "Odaya bağlanılıyor…";
            if (menuMessage != null) menuMessage.text = message;
        }

        void WelcomePlayer(Welcome welcome)
        {
            isHost = welcome.isHost;
            playerName = welcome.name;
            if (host == null) returnTicket.Save(joiningAddress, playerName, welcome.ticket);
            if (!autoPlay)
            {
                PlayerPrefs.SetString(PrefName, playerName);
                if (host == null) PlayerPrefs.SetString(PrefAddress, joiningAddress);
                PlayerPrefs.Save();
            }
        }

        bool SaveName()
        {
            if (nameInput != null) playerName = nameInput.text.Trim();
            if (string.IsNullOrEmpty(playerName))
            {
                PlayError("Önce adını yaz.");
                return false;
            }
            if (!RoomSeats.ValidName(playerName))
            {
                PlayError("Adını en fazla 16 karakterle, <, > ve | kullanmadan yaz.");
                return false;
            }
            return true;
        }

        void Leave(string why = "")
        {
            if (host == null && (view?.over == true || (lobby != null && view == null && why == "")))
                returnTicket.Clear();
            pendingHello = null;
            joiningAddress = null;
            endAds.Reset();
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
            OpenPage(string.IsNullOrEmpty(why) ? Page.Menu : Page.Play, why);
        }

        void ReadClient()
        {
            if (client == null) return;
            if (client.Connecting)
            {
                try
                {
                    if (client.TryFinishConnect())
                    {
                        client.Send(PacketTypes.Hello, pendingHello);
                        pendingHello = null;
                        joinDeadline = Time.realtimeSinceStartup + 5f;
                    }
                    else
                    {
                        if (Time.realtimeSinceStartup >= joinDeadline) Leave("Bağlantı süresi doldu. Oda adresini ve Wi-Fi bağlantını kontrol et.");
                        return;
                    }
                }
                catch (Exception)
                {
                    Leave("Odaya bağlanılamadı. Oda adresini ve Wi-Fi bağlantını kontrol et.");
                    return;
                }
            }
            while (client.TryReceive(out var p))
            {
                switch (p.t)
                {
                    case PacketTypes.Welcome:
                        WelcomePlayer(JsonUtility.FromJson<Welcome>(p.body));
                        break;
                    case PacketTypes.Lobby:
                        joiningAddress = null;
                        message = "";
                        endAds.Reset();
                        lobby = JsonUtility.FromJson<LobbyView>(p.body);
                        lobby.settings = lobby.settings != null ? lobby.settings.Sanitized() : RoomSettings.Default();
                        // Oda sahibi olmayanların açık ayar penceresi yeni ayarlarla yenilenir.
                        if (!isHost && settingsPanel != null && page == Page.Lobby) ShowRoomSettings(true);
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
                        joiningAddress = null;
                        message = "";
                        var v = JsonUtility.FromJson<PlayerView>(p.body);
                        float left = v.secondsLeft;
                        v.secondsLeft = 0;
                        string key = JsonUtility.ToJson(v);
                        v.secondsLeft = left;
                        viewAt = Time.realtimeSinceStartup;
                        if (view == null || view.phase != v.phase || view.round != v.round)
                        {
                            SignalPhase(v.phase);
                            // Aşama sesleri yalnız oda sahibinin telefonunda (anlatıcı gibi).
                            var cue = Sfx.CueFor(v.phase, v.round);
                            if (isHost && cue.HasValue) Sfx.Play(cue.Value);
                        }
                        view = v;
                        if (autoPlay)
                        {
                            LogPhase();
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
            if (!client.Connected) Leave("Oda ile bağlantı koptu. Aynı adla tekrar bağlanabilirsin.");
            else if (joiningAddress != null && Time.realtimeSinceStartup >= joinDeadline)
                Leave("Odadan yanıt gelmedi. Aynı oyun sürümünü kullandığınızı kontrol edin.");
        }

        void LogPhase()
        {
            string key = view.phaseTitle + (view.over ? " " + view.resultTitle : "");
            if (key == loggedPhase) return;
            loggedPhase = key;
            Debug.Log($"[Fitne&Fesat] {playerName} ({view.myRoleName}, {(view.alive ? "sağ" : "ölü")}): {view.phaseTitle}");
            foreach (var line in view.morningPrivate) Debug.Log($"[Fitne&Fesat] {playerName} not: {line.text}");
            if (view.over)
            {
                Debug.Log($"[Fitne&Fesat] OYUN BİTTİ: {view.resultTitle} Kazananlar: {string.Join(", ", view.winners)}");
                foreach (var line in view.publicLog) Debug.Log($"[Fitne&Fesat] günlük: {line.text}");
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
            SaveShot(label.Replace(' ', '_'));
            if (settingsShots && page == Page.Lobby && isHost)
            {
                settingsShots = false;
                StartCoroutine(SettingsShots());
            }
            if (page == Page.Game && view != null && !roleShotTaken)
            {
                roleShotTaken = true;
                StartCoroutine(ShotSequence());
            }
        }

        // Windows ekran sınaması. Odaya bağlanmadan menüyü ve alt sayfaları kaydeder.
        System.Collections.IEnumerator MenuShots()
        {
            System.IO.Directory.CreateDirectory(shotDir);
            // Açılış (stüdyo kartı ve amblem) yaklaşık 3 saniye sürer; menü ondan sonra görünür.
            yield return new WaitForSecondsRealtime(4f);
            yield return Snap("Ana_menu");
            foreach (var next in new[] { Page.Play, Page.Settings })
            {
                OpenPage(next);
                yield return new WaitForSecondsRealtime(.8f);
                yield return Snap(next.ToString());
            }
            ShowHowTo();
            yield return Snap("Nasil_oynanir");
            ShowRoleCodex();
            yield return Snap("Roller");
            ShowModes();
            yield return Snap("Modlar");
            ShowCredits();
            yield return Snap("Kunye");
            Application.Quit();
        }
        // Oda ayarları penceresi: üst, orta, alt; ardından birkaç değişiklik ve varsayılana dönüş.
        // Bu telefondaki kayıtlı ayarlar sonunda varsayılana döner.
        System.Collections.IEnumerator SettingsShots()
        {
            yield return new WaitForSecondsRealtime(4f);   // Açılış bitsin.
            ShowRoomSettings();
            yield return Snap("Ayar_1_sureler");
            foreach (var (at, name) in new[] { (.5f, "Ayar_2_roller"), (0f, "Ayar_3_kurallar") })
            {
                var scroll = overlayRoot.GetComponentInChildren<ScrollRect>();
                if (scroll != null) scroll.verticalNormalizedPosition = at;
                yield return Snap(name);
            }
            ChangeSettings(x =>
            {
                x.UsePreset(2);
                x.StepSeconds(RoomSettings.Timer.Tartisma, 1);
                x.SetOn(Role.Zorba, false);
                x.SetOn(Role.Maskara, false);
                x.StepRule(RoomSettings.Rule.Yargilama, -1);
            });
            yield return Snap("Ayar_4_degisti_alt");
            ChangeSettings(x => { x.mode = (int)RoomSettings.Mode.Basit; x.StepKillers(1); x.StepKillers(1); });
            var mid = overlayRoot.GetComponentInChildren<ScrollRect>();
            if (mid != null) mid.verticalNormalizedPosition = 1f;
            yield return Snap("Ayar_4b_basit_ust");
            if (mid != null) mid.verticalNormalizedPosition = 0f;
            yield return Snap("Ayar_4c_basit_alt");
            var top = overlayRoot.GetComponentInChildren<ScrollRect>();
            if (top != null) top.verticalNormalizedPosition = 1f;
            yield return Snap("Ayar_5_degisti_ust");
            CloseOverlay();
            yield return Snap("Ayar_6_lobi_ozet");
            ChangeSettings(x =>
            {
                var d = RoomSettings.Default();
                x.mode = d.mode;
                x.killers = d.killers;
                x.seconds = d.seconds;
                x.rules = d.rules;
                x.offRoles.Clear();
            });
            CloseOverlay();
            yield return new WaitForSecondsRealtime(.5f);
            Application.Quit();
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
            SaveShot(label);
        }

        // Gizli Windows pencerelerinde ekran tamponu boş olabilir. Sınama görüntüsünü kameradan al.
        void SaveShot(string label)
        {
            var camera = Camera.main;
            var canvas = root.GetComponent<Canvas>();
            var previous = RenderTexture.active;
            // Mağaza önizlemesini de Unity çizer. Windows penceresi masaüstüne sığacak kadar küçük kalabilir.
            int width = Mathf.Max(Screen.width, shotWidth);
            int height = Mathf.RoundToInt(Screen.height * (float)width / Screen.width);
            var target = RenderTexture.GetTemporary(width, height, 24);
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                tex.Apply();
                string file = $"{playerName}_{shotIndex++:00}_{label}.png";
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(shotDir, file), tex.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(tex);
            }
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
            scaler.matchWidthOrHeight = 0f;

            root = (RectTransform)canvasGo.transform;
            background = Ui.Panel(root, Ui.Gece, "Zemin");
            Ui.Fill(background.rectTransform);

            var backdrop = Ui.Panel(root, Color.white, "SahneResmi");
            Ui.Fill(backdrop.rectTransform);
            sceneArt = backdrop.gameObject.AddComponent<PortraitBackdrop>();
            sceneShade = Ui.Panel(root, Color.clear, "SahneOrtusu");
            sceneShade.raycastTarget = false;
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

        void OpenPage(Page next, string why = "")
        {
            if (joiningAddress != null && next == Page.Menu)
            {
                Leave();
                return;
            }
            if (next == Page.Play)
            {
                finder.Start();
                nextRoomsCheck = 0;
            }
            else finder.Stop();
            page = next;
            message = why ?? "";
            dirty = true;
        }

        void PlayError(string why)
        {
            OpenPage(Page.Play, why);
            if (menuMessage != null) menuMessage.text = message;
        }

        void Render()
        {
            if (page != builtPage)
            {
                Ui.Clear(pageRoot);
                Ui.Clear(overlayRoot);
                phaseText = timerText = menuMessage = null;
                roomsBox = body = null;
                nameInput = addressInput = null;
                builtPage = page;
                // Reklam şeridi yalnız lobide.
                if (page == Page.Lobby) Ads.ShowLobbyBanner();
                else Ads.HideBanner();
                switch (page)
                {
                    case Page.Menu: BuildMenu(); break;
                    case Page.Play: BuildPlay(); break;
                    case Page.Settings: BuildSettings(); break;
                    case Page.Lobby: BuildBodyPage(); break;
                    case Page.Game: BuildGamePage(); break;
                }
            }
            if (page == Page.Play)
            {
                menuMessage.text = message;
                RefreshRooms();
            }
            else if (page == Page.Lobby) RenderLobby();
            else if (page == Page.Game) RenderGame();
        }

        // ------------------------------------------------------------ Açılış: stüdyo logosu
        //
        // Önce Mysterious Cengaver kartı (yaklaşık 1,7 sn), sonra oyunun amblemi (yaklaşık 1,2 sn), ardından
        // menüye karışarak kaybolur. Dokununca hemen geçilir. Reklam onayı (gerekirse) açılıştan sonra sorulur.
        // Unity'nin kendi açılış ekranı kapalıdır (MobileArt.ConfigureLaunch).

        const float IntroSeconds = 1.7f;
        const float IntroCrossSeconds = 0.45f;
        const float IntroEmblemSeconds = 1.2f;
        const float IntroFadeSeconds = 0.55f;

        void ShowStudioIntro()
        {
            if (art == null || art.studioLogo == null)
            {
                introDone = true;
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

            // Oyunun amblemi kartın arkasında bekler, kart kaybolurken belirir.
            CanvasGroup emblemGroup = null;
            if (art.gameSplash != null)
            {
                var emblem = Ui.Panel(layer.transform, Color.white, "Amblem");
                emblem.sprite = art.gameSplash;
                emblem.raycastTarget = false;
                var fitter = emblem.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = art.gameSplash.rect.width / art.gameSplash.rect.height;
                emblemGroup = emblem.gameObject.AddComponent<CanvasGroup>();
                emblemGroup.alpha = 0f;
            }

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

            if (emblemGroup != null && !skip)
            {
                for (float t = 0f; t < IntroCrossSeconds && !skip; t += Time.unscaledDeltaTime)
                {
                    float k = t / IntroCrossSeconds;
                    cardGroup.alpha = textGroup.alpha = 1f - k;
                    emblemGroup.alpha = k;
                    yield return null;
                }
                cardGroup.alpha = textGroup.alpha = 0f;
                emblemGroup.alpha = 1f;
                if (!string.IsNullOrEmpty(shotDir)) StartCoroutine(Snap("Amblem"));
                for (float t = 0f; t < IntroEmblemSeconds && !skip; t += Time.unscaledDeltaTime) yield return null;
            }

            layer.raycastTarget = false;
            tap.enabled = false;
            introDone = true;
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

        // Kodla çizilen, kenarları yavaşça saydamlaşan beyaz kare; yazı şeridinin zemini (9 dilimli).
        static Sprite softSprite;
        static Sprite SoftSprite()
        {
            if (softSprite != null) return softSprite;
            const int size = 128;
            const float feather = 48f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, feather - (x + 0.5f), (x + 0.5f) - (size - feather));
                    float dy = Mathf.Max(0f, feather - (y + 0.5f), (y + 0.5f) - (size - feather));
                    float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / feather);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)((1f - t * t * (3f - 2f * t)) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            softSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(feather, feather, feather, feather));
            return softSprite;
        }

        static readonly Color NightBand = new Color(.01f, .02f, .06f, .78f);
        static readonly Color DayBand = new Color(.985f, .95f, .86f, .82f);

        // Resmin üstündeki yazının arkasına kenarları yumuşak bir şerit koyar: yazı rahat okunur,
        // şeridin dışında resim görünmeye devam eder. Şerit yazının biraz dışına taşar.
        Text BandLabel(Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style, bool dark)
        {
            return Ui.Label(BandBox(parent, dark), text, size, color, align, style);
        }

        // Şeritli kutu: içine konan satırlar (sabah haberleri, günlük) tek bir şeridin üstünde durur.
        RectTransform BandBox(Transform parent, bool dark)
        {
            var box = Ui.Rect("Serit", parent);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var band = Ui.Panel(box, dark ? NightBand : DayBand, "SeritZemini");
            band.sprite = SoftSprite();
            band.type = Image.Type.Sliced;
            band.raycastTarget = false;
            band.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = band.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-36, -12);
            rt.offsetMax = new Vector2(36, 12);
            return box;
        }

        // ------------------------------------------------------------ Zemin

        void SetBackdrop(Sprite sprite, Color veil)
        {
            sceneArt.Set(sprite);
            sceneShade.color = veil;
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
            // Çerçeve de düğmeler gibi güvenli alanda kalır. Yalnızca boş gökyüzü uzar.
            SetBackdrop(null, Color.clear);
            var picture = Ui.Panel(pageRoot, Color.white, "MenuMeydani");
            Ui.Fill(picture.rectTransform);
            var sprite = art.menuBackground;
            picture.gameObject.AddComponent<PortraitBackdrop>().Set(sprite);

            // Başlığı bulutlarla martılar arasına, düğmeleri ayakların altına yerleştir.
            float pixelsToCanvas = 1080f / Mathf.Max(1, Screen.width);
            Rect safe = Screen.safeArea;
            float unit = sprite == null ? 1f : pixelsToCanvas * Mathf.Min(
                safe.width / sprite.rect.width, safe.height / sprite.rect.height);
            float size = unit * (948f / 1080f);
            var logo = Ui.Decoration(pageRoot, art.titleFrame, .5f, .5f, .5f, .5f);
            logo.rectTransform.sizeDelta = new Vector2(686, 392) * size;
            logo.rectTransform.anchoredPosition = new Vector2(0, 525f * unit);
            var title = Ui.Label(logo.transform, "Fitne & Fesat", 86, Ui.KumpasRengi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Region(title.rectTransform, .209f, .33f, .791f, .58f);
            Ui.Fit(title, 42, 84);

            var bar = Ui.Rect("MenuTuslari", pageRoot);
            bar.anchorMin = new Vector2(.126f, 0);
            bar.anchorMax = new Vector2(.874f, 0);
            bar.pivot = new Vector2(.5f, 0);
            bar.sizeDelta = new Vector2(0, 132f * size);
            bar.anchoredPosition = new Vector2(0, 14f * size);
            var play = Ui.Button(bar, "Oyna", () => OpenPage(Page.Play), Ui.Look.Confirm, 68, 158);
            Ui.Region((RectTransform)play.transform, .185f, 0, .815f, 1);
            RoundButton(bar, 0, "Nasıl oynanır", art.iconHowto, ShowHowTo);
            RoundButton(bar, .84f, "Ayarlar", art.iconSettings, () => OpenPage(Page.Settings));
        }

        void RoundButton(Transform parent, float x, string name, Sprite icon, UnityEngine.Events.UnityAction action)
        {
            var ring = Ui.Decoration(parent, art.buttonCircle, x, 0, x + .16f, 1);
            ring.name = name;
            ring.raycastTarget = true;
            Ui.Decoration(ring.transform, icon, .095f, .095f, .905f, .905f);
            var button = ring.gameObject.AddComponent<Button>();
            button.targetGraphic = ring;
            button.onClick.AddListener(action);
            ring.gameObject.AddComponent<PressScale>();
        }

        RectTransform Submenu(string title)
        {
            SetBackdrop(art.nightBackground, NightVeil);
            var scroll = Ui.Scroll(pageRoot, out var col, 25, 62);
            Ui.Fill((RectTransform)scroll.transform, 0, 0, 0, 210);
            Banner(col, title, 76, 240);
            var back = Ui.Button(pageRoot, "Ana menü", () => OpenPage(Page.Menu), Ui.Look.Normal, 48, 142, icon: art.iconBack);
            var rt = (RectTransform)back.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, 0);
            rt.sizeDelta = new Vector2(676, 142);
            rt.anchoredPosition = new Vector2(0, 129);
            return col;
        }

        void BuildPlay()
        {
            var col = Submenu("Oyna");
            roomsKey = null;
            Heading(col, "Oyuncu adın", art.iconName);
            nameInput = Ui.Input(col, "Adını yaz", playerName);
            nameInput.characterLimit = 16;
            nameInput.onValueChanged.AddListener(value => playerName = value.Trim());
            Ui.Button(col, "Oda kur", CreateRoom, Ui.Look.Confirm, 54, 155, icon: art.iconHost);
            menuMessage = Ui.Label(col, message, 38, new Color32(255, 205, 174, 255), TextAnchor.MiddleCenter);
            Heading(col, "Yakındaki odalar", art.iconLobby);
            roomsBox = Ui.Column(col, 16);
            var manual = Ui.Column(col, 16);
            Ui.Button(col, "IP adresiyle katıl", () => manual.gameObject.SetActive(!manual.gameObject.activeSelf),
                Ui.Look.Normal, 46, 134, icon: art.iconJoin);
            manual.SetAsLastSibling();
            Ui.Label(manual, "Oda sahibinin IP adresi", 38, Ui.Krem);
            addressInput = Ui.Input(manual, "Örn. 192.168.1.20", PlayerPrefs.GetString(PrefAddress, ""));
            Ui.Button(manual, "Bağlan", () =>
            {
                string address = addressInput.text.Trim();
                if (address.Length == 0) PlayError("Oda sahibinin IP adresini yaz.");
                else if (RoomAddress.Parse(address, out var ip, out var port)) JoinRoom(ip, port);
                else PlayError("Oda sahibinin ekranındaki IP adresini ve varsa bağlantı noktasını yaz.");
            }, Ui.Look.Confirm, 46, 134);
            manual.gameObject.SetActive(false);
        }

        void Heading(Transform col, string title, Sprite icon)
        {
            var row = Ui.Row(col, 12, 84);
            var glyph = Ui.Picture(row, icon, 84).GetComponent<LayoutElement>();
            glyph.minWidth = glyph.preferredWidth = 84;
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var text = Ui.Label(row, title, 44, Ui.Altin, TextAnchor.MiddleLeft, FontStyle.Bold);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        void BuildSettings()
        {
            var col = Submenu("Ayarlar");
            Heading(col, "Oyun dili", art.iconRules);
            Ui.Label(col, "Türkçe", 48, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Space(col, 16);
            Heading(col, "Ses ve ekran", art.iconSettings);
            void Toggle(string key, string label, Sprite on, Sprite off)
            {
                bool active = Enabled(key);
                Ui.Button(col, label + (active ? "  ·  Açık" : "  ·  Kapalı"), () =>
                {
                    PlayerPrefs.SetInt(key, active ? 0 : 1);
                    PlayerPrefs.Save();
                    ApplyPreferences();
                    builtPage = (Page)(-1);
                    dirty = true;
                }, Ui.Look.Normal, 43, 142, icon: active ? on : off);
            }
            SoundToggle(col, "Aşama sesi");
            MusicControls(col);
            Ui.Label(col, "Oyun sırasında aşama sesleri ve müzik yalnızca oda sahibinin telefonunda çalar.", 34, Ui.Krem, TextAnchor.MiddleCenter);
            Toggle(PrefVibration, "Titreşim", art.iconReady, art.iconNotReady);
            Toggle(PrefKeepAwake, "Ekranı açık tut", art.iconReady, art.iconNotReady);
            Ui.Space(col, 16);
            Ui.Button(col, "Nasıl oynanır?", ShowHowTo, Ui.Look.Primary, 46, 140, icon: art.iconHowto);
            Ui.Button(col, "Künye", ShowCredits, Ui.Look.Normal, 40, 128);
            // Avrupa'da reklam onayını değiştirme hakkı (Google'ın onay penceresi gerekli gördüyse).
            if (Ads.PrivacyOptionsRequired)
                Ui.Button(col, "Reklam gizlilik seçenekleri", Ads.ShowPrivacyOptions, Ui.Look.Normal, 40, 128);
            if (PlayerPrefs.HasKey(PrefName) || PlayerPrefs.HasKey(PrefAddress))
                Ui.Button(col, "Kayıtlı ad ve IP'yi sil", () =>
                    Confirm("Kaydı sil?", "Bu telefondaki ad, son oda adresi ve oyuna dönüş bileti silinecek.", "Sil", () =>
                    {
                        playerName = "";
                        PlayerPrefs.DeleteKey(PrefName);
                        PlayerPrefs.DeleteKey(PrefAddress);
                        returnTicket.Clear();
                        PlayerPrefs.Save();
                        builtPage = (Page)(-1);
                        dirty = true;
                    }), Ui.Look.Normal, 40, 128);
        }

        // Müziğin ve yazı tiplerinin kaynakları. Kanun kaydının lisansı (CC BY-SA) künye ister.
        void ShowCredits()
        {
            OpenOverlay(out var col);
            Ui.Label(col, "Künye", 54, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            void Entry(string title, string text)
            {
                Ui.Label(col, title, 40, Ui.KumpasRengi, TextAnchor.MiddleLeft, FontStyle.Bold);
                Ui.Label(col, text, 34, Ui.Murekkep);
            }
            Entry("Yapım", "Mysterious Cengaver Studios");
            Entry("Müzik · Menü ve gündüz", "\"Turkish Kanun Sample\" (kanun), Ariel Qassis. CC BY-SA 2.5 lisansıyla kullanılmıştır: creativecommons.org/licenses/by-sa/2.5. Kaynak: Wikimedia Commons, File:TurkishKanunSample.ogg");
            Entry("Müzik · Gece", "\"Düyek (60 bpm)\" (bendir ile Düyek usûlü), Anomyq. CC0 (kamu malı). Kaynak: Wikimedia Commons");
            Entry("Yazı tipleri", "El Messiri ve Alegreya, SIL Open Font License 1.1");
        }

        void ShowHowTo()
        {
            OpenOverlay(out var col, "Anladım");
            Icon(col, art.iconRules, 132);
            Ui.Label(col, "Nasıl oynanır?", 54, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            GuideLinks(col);
            void Step(string title, string text)
            {
                Ui.Label(col, title, 40, Ui.KumpasRengi, TextAnchor.MiddleLeft, FontStyle.Bold);
                Ui.Label(col, text, 36, Ui.Murekkep);
            }
            Step("Odaya katıl", "6–15 kişi aynı Wi-Fi ağına bağlanın. Oyna bölümünde adınızı yazın. Biriniz oda kursun, diğerleri listeden bu odaya katılsın.");
            Step("Rolünü öğren", "Rolüm sekmesindeki karta basılı tut. Parmağını kaldırınca kart kapanır. İlk gün tanışın, oylama yapılmaz.");
            Step("Gece", "Ekranını gizli tut. Rolünün izin verdiği seçimi yap ve geceyi onayla. Özel yeteneğin yoksa yalnızca onayla.");
            Step("Gündüz", "Sabah haberlerini oku, yüz yüze tartış ve şüphelendiğin oyuncuya oy ver. Çoğunlukla divana çıkan kişiyi dinle ve gizlice hükmünü ver.");
            Step("Amacın", "Kasaba, Kumpas ve Yamyam birbirini saf dışı bırakmaya çalışır. Diğer tarafsız rollerin kendi kazanma koşulları var. Ölürsen konuşmadan oyunu izle.");
        }

        void GuideLinks(Transform parent)
        {
            var links = Ui.Row(parent, 14, 112);
            Ui.Button(links, "Roller", ShowRoleCodex, Ui.Look.Normal, 40, 112);
            Ui.Button(links, "Oyun modları", ShowModes, Ui.Look.Normal, 40, 112);
        }

        void ShowModes()
        {
            OpenOverlay(out var col);
            Ui.Label(col, "Oyun modları", 52, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, "Oda sahibi lobide Oda ayarları menüsünden modu seçer.", 34, Ui.Murekkep);
            void Section(string title, string body)
            {
                Ui.Label(col, title, 41, Ui.KumpasRengi, TextAnchor.MiddleLeft, FontStyle.Bold);
                Ui.Label(col, body, 35, Ui.Murekkep);
            }
            Section("Basit · İlk oyun için", "Yalnızca Ahali ve Fedailer var. Ahali gündüz katilleri bulup divana çıkarmaya çalışır. Fedailer gece tek bir hedefe saldırır. Kıdemli Fedai hedefi seçer, diğerleri öneride bulunur.");
            Section("Normal · Özel roller", "Kasaba bilgi toplar ve birbirini korur. Kumpas gizlice saldırır. Tarafsızlar kendi hedeflerinin peşindedir. Örneğin Subaşı birini araştırabilir, Müfteri ise masum birini şüpheli gösterebilir.");
            Section("Süre seçimi", "Her iki modda da Hızlı, Klasik veya Rahat seçebilirsin. Tartışmaya daha çok zaman ayırmak için Rahat seç. Aşama sürelerini tek tek de değiştirebilirsin.");
            Ui.Button(col, "Rolleri incele", ShowRoleCodex, Ui.Look.Normal, 40, 112);
        }

        static bool Enabled(string key) => PlayerPrefs.GetInt(key, 1) == 1;

        // Menüde her telefon kendi müziğini çalar. Lobide ve oyunda yalnız oda sahibi çalar:
        // gece Düyek, gündüz kanun; oyun sonunda müzik susar.
        MusicTrack WantedMusic()
        {
            if (!introDone || autoPlay) return MusicTrack.None;
            switch (page)
            {
                case Page.Lobby: return isHost ? MusicTrack.Menu : MusicTrack.None;
                case Page.Game:
                    if (!isHost || view == null) return MusicTrack.None;
                    if (view.phase == (int)Phase.Night) return MusicTrack.Night;
                    if (view.phase == (int)Phase.GameOver) return MusicTrack.None;
                    return MusicTrack.Day;
                default: return MusicTrack.Menu;
            }
        }

        static void ApplyPreferences()
        {
            Screen.sleepTimeout = Enabled(PrefKeepAwake) ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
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
                Ui.Label(roomsBox, "Henüz oda bulunamadı. Arkadaşlarınla aynı Wi-Fi ağına bağlan.", 40, Ui.Krem, TextAnchor.MiddleLeft, FontStyle.Italic);
                return;
            }
            foreach (var r in rooms)
            {
                var room = r;
                Ui.Button(roomsBox, room.Name, () => JoinRoom(room.Address, room.Port), Ui.Look.Normal, 46, 140, icon: art.iconJoin);
            }
        }

        // ------------------------------------------------------------ Lobi

        void BuildBodyPage()
        {
            SetBackdrop(art.nightBackground, NightVeil);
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
                BandLabel(body, $"Oda adresi  <b>{lobby.hostAddress}</b>\nAynı Wi-Fi ağındaki arkadaşların Oyna bölümünden katılabilir.", 38, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Normal, true);

            int count = lobby.players.Count;
            Ui.Label(body, $"{count} oyuncu  <size=34>({lobby.minPlayers}–{lobby.maxPlayers} kişi)</size>", 46, Ui.Altin, TextAnchor.MiddleCenter, FontStyle.Bold);
            for (int i = 0; i < count; i += 2)
            {
                var row = Ui.Row(body, 14, 112);
                for (int k = 0; k < 2; k++)
                {
                    if (i + k >= count)
                    {
                        Ui.Rect("Bos", row).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                        continue;
                    }
                    var p = lobby.players[i + k];
                    var glyph = p.isHost ? art.iconOwner : p.name == playerName ? art.iconYou :
                        p.connected ? art.iconNetOn : art.iconNetOff;
                    PlayerPlate(row, art.plate, glyph, p.name, 112);
                }
            }

            var rs = ShownSettings;
            Ui.Space(body, 8);
            string rolesLine = rs.IsSimple
                ? $"<b>Basit mod</b>: Ahali ve {(rs.killers == 0 ? "oyuncu sayısına göre" : rs.killers.ToString())} katil" +
                  (count >= lobby.minPlayers ? $" (şu an {Distribution.SimpleKillers(Math.Min(count, lobby.maxPlayers), rs.killers)})" : "")
                : $"Roller: {rs.OptionalOnCount}/{RoomSettings.OptionalRoles.Length} özel rol açık";
            Ui.Label(body, $"Süreler: <b>{rs.PresetName()}</b>  ·  Tartışma {rs.Seconds(RoomSettings.Timer.Tartisma)} sn  ·  Gece {rs.Seconds(RoomSettings.Timer.Gece)} sn\n" +
                rolesLine + (rs.RulesAreDefault ? "" : "  ·  Kurallar değişti"),
                34, Ui.Krem, TextAnchor.MiddleCenter);
            Ui.Button(body, isHost ? "Oda ayarları" : "Oda ayarlarını gör", () => ShowRoomSettings(), Ui.Look.Primary, 42, 126, icon: art.iconSettings);
            GuideLinks(body);
            if (!isHost) Ui.Label(body, "Oda sahibinin oyunu başlatması bekleniyor…", 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Italic);

            string msg = !string.IsNullOrEmpty(message) ? message : lobby.message;
            if (!string.IsNullOrEmpty(msg)) Ui.Label(body, msg, 38, new Color32(0xFF, 0xB4, 0xA8, 0xFF), TextAnchor.MiddleCenter);

            ActionButton(isHost ? "Odayı kapat" : "Odadan çık", () => Confirm(isHost ? "Odayı kapat?" : "Odadan çık?",
                isHost ? "Odadaki herkesin bağlantısı kopar." : "İstersen yeniden katılabilirsin.", "Evet", () => Leave()), Ui.Look.Danger, icon: art.iconExit);
            if (isHost)
            {
                SoundToggle(body, "Aşama sesi");
                MusicControls(body, withLevel: false);
            }
            if (isHost)
            {
                bool ok = count >= lobby.minPlayers && count <= lobby.maxPlayers;
                ActionButton(ok ? "Oyunu başlat" : $"{lobby.minPlayers - count} kişi daha", () => Send(Commands.Start), ok ? Ui.Look.Confirm : Ui.Look.Muted, ok);
            }
            FlushActions();
        }

        void PlayerPlate(Transform parent, Sprite sprite, Sprite icon, string caption, float height)
        {
            var img = Ui.Panel(parent, Color.white, "OyuncuPlakasi");
            Ui.Skin(img, sprite, height);
            img.raycastTarget = false;
            var bounds = img.gameObject.AddComponent<LayoutElement>();
            bounds.minWidth = bounds.preferredWidth = 0;
            bounds.flexibleWidth = 1;
            bounds.minHeight = bounds.preferredHeight = height;
            var symbol = Ui.Decoration(img.transform, icon, 0, .5f, 0, .5f).rectTransform;
            symbol.sizeDelta = Vector2.one * height * .73f;
            symbol.anchoredPosition = new Vector2(height * .75f, 0);
            var label = Ui.Label(img.transform, caption, 40, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.supportRichText = false;
            Ui.Fit(label, 22, 40);
            Ui.Fill(label.rectTransform, height * 1.14f, height * .16f, height * .67f, height * .16f);
        }

        // ------------------------------------------------------------ Oyun ekranının iskeleti
        //
        // Telefona göre düzen (TASARIM.md 13. bölüm):
        //   üstte ince bilgi şeridi (aşama, süre, süre çubuğu),
        //   ortada kaydırılan içerik (yönerge ve oyuncu ızgarası),
        //   altta başparmağın eriştiği sabit eylem çubuğu ve sekmeler (Kasaba, Rolüm, Günlük, Roller).

        enum Tab { Kasaba, Rolum, Gunluk, Roller }

        const float TopHeight = 190f;
        const float TabHeight = 177f;
        const float ActionHeight = 176f;

        Tab tab = Tab.Kasaba;
        RectTransform actionBar;
        RectTransform tabBar;
        bool frameHasTop;
        bool frameHasTabs;
        bool revealForShot;
        readonly List<(string label, Action act, Ui.Look look, bool enabled, Sprite icon)> actions =
            new List<(string, Action, Ui.Look, bool, Sprite)>();

        // Oyuncuların kendi notları (yalnız bu telefonda; oyun bitince silinir).
        readonly Dictionary<int, string> notes = new Dictionary<int, string>();
        readonly List<LayoutElement> gridRows = new List<LayoutElement>();
        // Portreli ekranlarda yazıları ekranın altına (resimdeki meydana) iten boşluk; bkz. PushDown.
        LayoutElement pushDown;

        void BuildFrame(bool withTop, bool withTabs)
        {
            frameHasTop = withTop;
            frameHasTabs = withTabs;

            if (withTop)
            {
                var header = Ui.Panel(pageRoot, new Color(.01f, .025f, .075f, .94f), "Baslik");
                Place(header.rectTransform, 0, 0, 0, TopHeight);
                phaseText = Ui.Label(header.transform, "", 54, Ui.Krem, TextAnchor.MiddleLeft, FontStyle.Bold);
                phaseIcon = Ui.Decoration(header.transform, art.phaseDay, .032f, .38f, .113f, .92f);
                Place(phaseText.rectTransform, 134, 6, 342, 115);
                Ui.Fit(phaseText, 32, 54);
                var dial = Ui.Decoration(header.transform, art.timerRing, .826f, .306f, .96f, 1f);
                timerDial = dial.gameObject;
                Ui.Decoration(dial.transform, art.iconTime, .12f, .12f, .88f, .88f);
                timerText = Ui.Label(header.transform, "", 60, Ui.Altin, TextAnchor.MiddleRight, FontStyle.Bold);
                Place(timerText.rectTransform, 714, 6, 190, 115);
                Ui.Fit(timerText, 36, 60);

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
            Ui.Skin(abg, art.bottomBand, ActionHeight);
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
                Ui.Skin(tbg, art.bottomBand, TabHeight);
                var tl = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
                tl.spacing = 12;
                tl.padding = new RectOffset(20, 20, 25, 9);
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
        void ActionButton(string label, Action act, Ui.Look look, bool enabled = true, Sprite icon = null)
        {
            actions.Add((label, act, look, enabled, icon));
        }

        void FlushActions()
        {
            Ui.Clear(actionBar);
            bool any = actions.Count > 0;
            actionBar.gameObject.SetActive(any);
            foreach (var a in actions)
            {
                var act = a.act;
                Ui.Button(actionBar, a.label, act == null ? null : new UnityEngine.Events.UnityAction(act), a.look, actions.Count > 2 ? 38 : 46, ActionHeight - 36, a.enabled, a.icon);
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
                var b = Ui.Button(tabBar, label, () =>
                {
                    if (tab == t) return;
                    tab = t;
                    bodyScroll.verticalNormalizedPosition = 1;
                    dirty = true;
                }, tab == t ? Ui.Look.Selected : Ui.Look.Normal, 36, TabHeight - 34);
                b.transition = Selectable.Transition.ColorTint;
                Ui.Skin((Image)b.targetGraphic, art.smallButton, TabHeight - 34);
                if (icon == null) return;
                var trt = Ui.ButtonText(b).rectTransform;
                trt.anchorMin = new Vector2(0, .115f);
                trt.anchorMax = new Vector2(1, .47f);
                trt.offsetMin = new Vector2(10, 0);
                trt.offsetMax = new Vector2(-10, 0);
                Ui.Decoration(b.transform, icon, .2f, .47f, .8f, .89f);
            }
            TabButton("Kasaba", Tab.Kasaba, art.tabTown);
            TabButton("Rolüm", Tab.Rolum, art.tabRole);
            TabButton("Günlük", Tab.Gunluk, art.tabLog);
            TabButton("Roller", Tab.Roller, art.tabCodex);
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
            if (timerDial != null && timerDial.activeSelf == view.over) timerDial.SetActive(!view.over);
            if (timerFill != null)
            {
                float ratio = view.over || view.phaseSeconds <= 0f ? 0f : Mathf.Clamp01(left / view.phaseSeconds);
                timerFill.anchorMax = new Vector2(ratio, 1f);
            }
        }

        // Telefonda aşama değişince kısa titreşim: gece, oylama, hüküm ve oyun sonu.
        void SignalPhase(int phase)
        {
            if (!Enabled(PrefVibration)) return;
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
            if (page == Page.Play || page == Page.Settings)
            {
                OpenPage(Page.Menu);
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
                    isHost ? "Oda sahibisin; çıkarsan oyun herkes için biter." : "Bu cihazdan lobideki adınla yeniden katılabilirsin.",
                    "Çık", () => Leave(), art != null ? art.tezhipKapi : null);
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.Quit();
#endif
        }

        static readonly Color NightVeil = new Color(.01f, .02f, .055f, .927f);
        bool Day => view != null && view.phase != (int)Phase.Night && view.phase != (int)Phase.GameOver;
        Color TextColor => Day ? Ui.Murekkep : Ui.Krem;
        Color SoftColor => Day ? new Color(.26f, .2f, .14f) : new Color(.95f, .9f, .78f);
        Color AccentColor => Day ? Ui.Kirmizi : new Color32(255, 218, 128, 255);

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

            if (newPhase) CloseOverlay();
            Sprite scene = art.Background((Phase)view.phase, view.outcome);
            // Gündüz resmi hafifçe örtülür; yazılar kendi şeritleriyle okunur (BandLabel).
            var veil = Day ? new Color(.974f, .895f, .717f, .36f) : NightVeil;
            SetBackdrop(scene, veil);
            phaseText.text = view.phaseTitle;
            phaseIcon.sprite = view.over ? art.tezhipHalka : Day ? art.phaseDay : art.phaseNight;

            gridRows.Clear();
            pushDown = null;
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
            // Önce yönergelerin ve sabit çubukların gerçek yüksekliğini ölç, sonra satırlara yer ayır.
            if (gridRows.Count > 0)
            {
                float overflow = body.rect.height - bodyScroll.viewport.rect.height;
                if (overflow > 0)
                {
                    // Sonuçta ayrıntılı rol listesi aşağı kayabilir. Portreleri o liste için küçültme.
                    float height = Mathf.Max(view.over ? 300 : 210, gridRows[0].preferredHeight - overflow / gridRows.Count);
                    foreach (var row in gridRows) row.minHeight = row.preferredHeight = height;
                    Canvas.ForceUpdateCanvases();
                }
            }
            // Ekranda boş yer kaldıysa yazılar alta, meydanın üstüne iner; sığmayan ekranda boşluk sıfır kalır.
            if (pushDown != null && bodyScroll != null)
            {
                float free = bodyScroll.viewport.rect.height - body.rect.height;
                if (free > 0)
                {
                    pushDown.minHeight = pushDown.preferredHeight = free;
                    Canvas.ForceUpdateCanvases();
                }
            }
            if (bodyScroll != null) bodyScroll.verticalNormalizedPosition = scroll;
        }

        // Bundan sonra eklenen yazılar ekranın altına yaslanır (portre üstte, yönerge meydanda).
        void PushDown()
        {
            pushDown = Ui.Rect("AltaIt", body).gameObject.AddComponent<LayoutElement>();
            pushDown.minHeight = pushDown.preferredHeight = 0;
        }

        void RenderPhase()
        {
            if (!view.alive && !view.over)
                PlayerPlate(body, art.deadPlate, art.iconDeath, "Öldün. Sessizce oyunu izle.", 128);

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
            var label = BandLabel(body, text, size, AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold, !Day);
            if (!Day)
            {
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Color.black;
                shadow.effectDistance = new Vector2(0, -3);
            }
        }

        void Note(string text, int size = 34)
        {
            BandLabel(body, text, size, SoftColor, TextAnchor.MiddleCenter, FontStyle.Italic, !Day);
        }

        void NoticeRow(Transform parent, Notice notice, Color textColor, int size)
        {
            var row = Ui.Rect("Haber", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            var symbol = Ui.Picture(row, art.NoticeIcon(notice.kind), 86);
            var le = symbol.GetComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = 86;
            var label = Ui.Label(row, notice.text, size, textColor);
            label.supportRichText = false;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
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
            if (view.promptMode == PromptModes.Claim || view.promptMode == PromptModes.Execute)
            {
                var jail = Ui.Picture(body, art.jailedPlate, 144);
                Ui.Decoration(jail.transform, icon, .31f, .10f, .46f, .90f);
                Ui.Decoration(jail.transform, art.jailBars, .46f, .06f, .64f, .94f);
            }
            else Icon(body, icon, 126);

            // promptText ilk satırı soru, kalanı ek bilgidir (Kumpas'ın seçimleri gibi).
            string prompt = view.promptText ?? "";
            int br = prompt.IndexOf('\n');
            Hint(br > 0 ? prompt.Substring(0, br) : prompt, 42);
            if (br > 0) Note(prompt.Substring(br + 1), 32);

            switch (view.promptMode)
            {
                case PromptModes.Target:
                    Note("Oyuncuya dokun. Gece bitene kadar seçimini değiştirebilirsin.");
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

            if (view.confirmed) ActionButton("Diğer oyuncular bekleniyor", null, Ui.Look.Muted, false, art.iconReady);
            else ActionButton("Geceyi onayla", () => Send(Commands.Confirm), Ui.Look.Confirm, icon: art.iconNotReady);
        }

        void RenderMorning()
        {
            Banner(body, "Sabah oldu", 60, 180);
            if (view.morningPublic.Count > 0)
            {
                var news = BandBox(body, !Day);
                foreach (var line in view.morningPublic) NoticeRow(news, line, TextColor, 40);
            }
            if (view.morningPrivate.Count > 0)
            {
                Hint("Yalnız sana", 38);
                var mine = BandBox(body, !Day);
                foreach (var line in view.morningPrivate) NoticeRow(mine, line, TextColor, 38);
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
                Hint("İlk gün tanışın");
                Note("Bugün oylama yok. Gece başlamadan önce Rolüm sekmesinden kartına bak.");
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
                ActionButton(view.myVote >= 0 ? "Oyumu geri çek" : "Çekimser", () => Send(Commands.Vote, -1),
                    Ui.Look.Muted, view.myVote >= 0, view.myVote >= 0 ? null : art.iconAbstain);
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
            BigPortrait(view.accused, 560, false);
            PushDown();
            if (IAmAccused) Hint("Divandasın! Kendini yüksek sesle savun.");
            else Note($"{AccusedName} divana çıkarıldı. Savunmasını dinleyin; birazdan hüküm vereceksiniz.", 40);
            if (view.alive) DayActions();
        }

        void RenderJudgement()
        {
            Banner(body, "Hüküm", 60, 180);
            BigPortrait(view.accused, 520, false);
            PushDown();
            if (view.canJudge)
            {
                Hint($"{AccusedName} suçlu mu?", 48);
                Note("Hükmün gizlidir; süre bitene kadar değiştirebilirsin. Vermezsen çekimser sayılırsın.", 36);
                if (view.myVerdict >= 0)
                    BandLabel(body, view.myVerdict == 1 ? "Hükmün: Suçlu" : "Hükmün: Masum", 46, AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold, !Day);
                ActionButton("Suçlu", () => Send(Commands.Judge, view.myVerdict == 1 ? -1 : 1), view.myVerdict == 1 ? Ui.Look.Danger : Ui.Look.Normal);
                ActionButton("Masum", () => Send(Commands.Judge, view.myVerdict == 0 ? -1 : 0), view.myVerdict == 0 ? Ui.Look.Confirm : Ui.Look.Normal);
            }
            else if (IAmAccused) Hint("Kasaba hükmünü veriyor. Bekle.");
            else Note($"Kasaba {AccusedName} için hükmünü veriyor.", 40);
            if (view.alive) DayActions();
        }

        void RenderLastWords()
        {
            Banner(body, "Son sözler", 60, 180);
            BigPortrait(view.accused, 560, false);
            PushDown();
            if (!string.IsNullOrEmpty(view.dayNotice))
                BandLabel(body, view.dayNotice, 42, AccentColor, TextAnchor.MiddleCenter, FontStyle.Bold, !Day);
            if (IAmAccused) Hint("Suçlu bulundun. Son sözlerini söyle.");
            else Note("Son sözleri dinleniyor…", 40);
            if (view.alive) DayActions();
        }

        void RenderExecution()
        {
            Banner(body, "İdam", 60, 180);
            BigPortrait(view.executed, 560, true);
            PushDown();
            var e = view.players.FirstOrDefault(p => p.id == view.executed);
            if (e != null) Hint($"{e.name} idam edildi. Rolü: {e.role}.", 46);
            Note("Gece birazdan çökecek.", 40);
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
            ActionButton("Ana menü", () => Leave(), Ui.Look.Danger, icon: art.iconExit);
            endAds.OnResult(view, AdProvider, e => Debug.LogWarning("Sonuç reklamı atlandı: " + e.Message));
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
            if (parent == body && list.Count <= 6) { columns = 3; cellHeight = 374; }

            for (int i = 0; i < list.Count; i += columns)
            {
                var row = Ui.Row(parent, 14, cellHeight);
                if (parent == body) gridRows.Add(row.GetComponent<LayoutElement>());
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
                        () => OpenNotes(e.id), parent != body && !notesOnTap);
                }
            }
            foreach (int id in newlyDead) knownDead.Add(id);
        }

        void Tile(Transform row, PlayerEntry e, bool canPick, bool isSelected, int badgeCount, Color nameBase, bool dim,
            List<int> newlyDead, Action tap, Action hold, bool jailSelection)
        {
            Role? known = KnownRole(e);
            Sprite sprite = PortraitSprite(known);

            var cell = Ui.Rect("Oyuncu", row);
            cell.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var hit = cell.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            var pic = Ui.Panel(cell, Color.white, "Portre");
            pic.sprite = sprite;
            pic.preserveAspect = true;
            pic.raycastTarget = false;
            if (sprite == null) pic.color = new Color(1, 1, 1, 0.15f);
            var prt = pic.rectTransform;
            prt.anchorMin = new Vector2(0, 0.30f);
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(6, 0);
            prt.offsetMax = new Vector2(-6, -6);
            if (isSelected)
            {
                if (jailSelection) Ui.Decoration(prt, art.jailBars, .02f, .02f, .98f, .98f);
                Ui.Decoration(prt, art.selectFrame, -.035f, -.035f, 1.035f, 1.035f);
            }

            // Etiket, portreye dokunmayı veya uzun basmayı engellemez.
            bool darkTag = nameBase == Ui.Krem;
            var tag = Ui.Panel(cell, darkTag ? new Color32(15, 21, 43, 239) : new Color32(255, 241, 206, 241), "IsimZemini");
            tag.raycastTarget = false;
            Ui.Region(tag.rectTransform, .025f, .14f, .975f, .30f);
            var name = Ui.Label(cell, e.name, 34, nameBase, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.font = Ui.Font;
            name.supportRichText = false;
            Band(name, .14f, .30f, 34);

            string sub = isSelected ? "seçimin"
                : !e.alive ? e.role
                : e.you ? (known.HasValue ? RoleInfo.Name(known.Value) + " (sen)" : "sen")
                : known.HasValue ? RoleInfo.Name(known.Value) + (e.agaRevealed ? " (açıkladı)" : "")
                : "";
            if (!e.connected)
            {
                sub = (sub.Length > 0 ? sub + " · " : "") + "bağlantı yok";
                Ui.Decoration(cell, art.iconNetOff, 0, .24f, .41f, .52f);
            }
            if (sub.Length > 0)
            {
                tag.rectTransform.anchorMin = new Vector2(.025f, 0);
                Color subColor = isSelected ? Ui.Kirmizi : known.HasValue ? Ui.FactionColor(RoleInfo.FactionOf(known.Value)) : Ui.Murekkep;
                if (darkTag)
                    subColor = isSelected ? AccentColor : Color.Lerp(subColor, Color.white, .72f);
                var subLabel = Ui.Label(cell, sub, 30, subColor, TextAnchor.MiddleCenter, isSelected ? FontStyle.Bold : FontStyle.Normal);
                subLabel.font = Ui.Font;
                Band(subLabel, 0f, .14f, 30);
            }

            // Oyuncunun kendi notu: portrenin üstünde küçük şerit.
            if (notes.TryGetValue(e.id, out var note))
            {
                var chip = Ui.Panel(cell, Color.white, "Not");
                Ui.Skin(chip, art.noteRibbon, 46);
                chip.raycastTarget = false;
                var crt = chip.rectTransform;
                crt.anchorMin = new Vector2(0, 1);
                crt.anchorMax = new Vector2(1, 1);
                crt.pivot = new Vector2(0.5f, 1);
                crt.sizeDelta = new Vector2(badgeCount > 0 ? -80 : -12, 46);
                crt.anchoredPosition = new Vector2(0, -6);
                if (badgeCount > 0) crt.anchoredPosition = new Vector2(-35, -6);
                var nt = Ui.Label(chip.transform, note, 26, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Fill(nt.rectTransform, 24, 2, 24, 2);
                nt.resizeTextForBestFit = true;
                nt.resizeTextMinSize = 14;
                nt.resizeTextMaxSize = 26;
            }

            // Oy sayısı: sağ üstte yuvarlak rozet.
            if (badgeCount > 0)
            {
                var b = Ui.Panel(cell, Ui.Kirmizi, "Oy");
                b.raycastTarget = false;
                b.sprite = art.voteSeal;
                b.color = Color.white;
                b.preserveAspect = true;
                var brt = b.rectTransform;
                brt.anchorMin = brt.anchorMax = new Vector2(1, 1);
                brt.pivot = new Vector2(1, 1);
                brt.sizeDelta = new Vector2(86, 86);
                brt.anchoredPosition = new Vector2(2, 2);
                var bt = Ui.Label(b.transform, badgeCount.ToString(), 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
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

            // Seçilemeyen portrenin adını ve rolünü de okunur tut.
            if (dim) pic.color = new Color(1, 1, 1, .65f);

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
            return !e.alive || view.over ? RoleByName(e.role)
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
        static void StrikeThrough(Text name, float maxWidth, float raise = 0)
        {
            var strike = Ui.Panel(name.transform, new Color(0.5f, 0.1f, 0.08f, 0.9f), "Cizgi");
            strike.raycastTarget = false;
            var srt = strike.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(Mathf.Min(name.preferredWidth + 12f, maxWidth), Mathf.Max(4f, name.fontSize / 9f));
            srt.anchoredPosition = new Vector2(0, raise);
        }

        // Divandaki ya da idam edilen oyuncunun büyük portresi ve adı.
        Image BigPortrait(int id, float height, bool deathMark)
        {
            var e = view.players.FirstOrDefault(p => p.id == id);
            if (e == null) return null;
            var known = KnownRole(e);
            var sprite = PortraitSprite(known);
            var pic = Ui.Picture(body, sprite, height);
            if (deathMark)
            {
                bool animate = !knownDead.Contains(e.id);
                knownDead.Add(e.id);
                AddDeathMark(pic, sprite, new Vector2(height * 0.45f, height * 0.5f), animate);
            }

            // Ad, portrenin altındaki boş kartuşa yazılır. Bütün portreler kare ve kartuş hepsinde aynı yerde:
            // resmin alttan %3–%11'i, yatayda ortada. Resim kutunun ortasına çizildiği için konum yüksekliğe göre verilir.
            // Ölüm örtüsü kartuşu koyulaştırır; o zaman ad açık renkle yazılır.
            var name = Ui.Label(pic.transform, e.name + (e.you ? " (sen)" : ""), Mathf.Max(40, Mathf.RoundToInt(height * .075f)),
                deathMark ? Ui.Krem : Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.raycastTarget = false;
            name.supportRichText = false;
            var nrt = name.rectTransform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(.5f, 0);
            nrt.pivot = new Vector2(.5f, .5f);
            nrt.sizeDelta = new Vector2(height * .74f, height * .082f);
            // Otomatik sığdırma başlık yazı tipinin satır payı yüzünden adı çok küçültüyor; boyut elle seçilir:
            // harfler kartuş yüksekliğini doldurur, uzun ad kartuşun genişliğine sığana kadar küçülür.
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            name.resizeTextForBestFit = false;
            float maxWidth = height * .74f;
            if (name.preferredWidth > maxWidth)
                name.fontSize = Mathf.Max(16, Mathf.FloorToInt(name.fontSize * maxWidth / name.preferredWidth));
            // Kartuşun ortası resmin alttan %6,9'u. Başlık yazı tipi harfleri satır kutusunun üst yanına çizer
            // (ekran görüntüsünde ölçüldü: yazı boyunun ~%19'u kadar yukarıda); kutu o kadar aşağı indirilir.
            nrt.anchoredPosition = new Vector2(0, height * .069f - name.fontSize * .19f);
            if (deathMark) StrikeThrough(name, height * .74f, name.fontSize * .16f);

            // Bilinen rol ve oyuncunun kendi notu portrenin altında, okunaklı bir şeritte.
            bool showRole = known.HasValue && (deathMark || e.you || e.teammate || e.agaRevealed);
            bool hasNote = notes.TryGetValue(e.id, out var note);
            if (showRole || hasNote)
            {
                var box = BandBox(body, !Day);
                if (showRole)
                {
                    Color faction = Ui.FactionColor(RoleInfo.FactionOf(known.Value));
                    Ui.Label(box, RoleInfo.Name(known.Value), 46, Day ? faction : Color.Lerp(faction, Color.white, .72f),
                        TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                if (hasNote)
                    Ui.Label(box, "Notun: " + note, 38, AccentColor, TextAnchor.MiddleCenter, FontStyle.Italic);
            }
            return pic;
        }

        // Hücrenin alt şeridine tek satır yazı; sığmazsa küçülür.
        static void Band(Text label, float bottom, float top, int maxSize)
        {
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0, bottom);
            rt.anchorMax = new Vector2(1, top);
            rt.offsetMin = new Vector2(10, 0);
            rt.offsetMax = new Vector2(-10, 0);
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
            Hint("Rolünü görmek için karta basılı tut", 42);
            var slot = Ui.Rect("KartAlani", body);
            var layout = slot.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 1190;
            var card = Ui.Panel(slot, Color.clear, "RolKarti");
            var fit = card.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1024f / 1792f;

            // Kapak ve ön yüz aynı dokunma alanını paylaşır. Portre ve gizli metin yalnız ön yüzde.
            var cover = Ui.Decoration(card.transform, art.cardBack, .033f, -.024f, .967f, 1.024f);
            var secret = Ui.Rect("Rol", card.transform);
            Ui.Fill(secret);
            var portrait = Ui.Decoration(secret, art.Portrait(view.myRole), .122f, .457f, .878f, .904f);
            portrait.preserveAspect = false;
            Ui.Decoration(secret, art.cardFront, 0, 0, 1, 1);
            Faction faction = RoleInfo.FactionOf((Role)view.myRole);
            Ui.Decoration(secret, art.Badge(faction), .19f, .35f, .32f, .437f);
            var name = Ui.Label(secret, view.myRoleName, 54, Ui.KumpasRengi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Region(name.rectTransform, .31f, .354f, .80f, .43f);
            Ui.Fit(name, 30, 54);
            var team = Ui.Label(secret, view.myFaction, 34, Ui.FactionColor(faction), TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Region(team.rectTransform, .25f, .463f, .75f, .50f);
            Ui.Fit(team, 24, 34);
            string details = view.myDescription;
            if (!string.IsNullOrEmpty(view.myExtra)) details += "\n" + view.myExtra;
            var description = Ui.Label(secret, details, 34, Ui.Murekkep, TextAnchor.MiddleCenter);
            description.supportRichText = false;
            Ui.Region(description.rectTransform, .146f, .116f, .854f, .315f);
            Ui.Fit(description, 16, 34);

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
            else
            {
                var mine = BandBox(body, !Day);
                foreach (var line in view.myLog) NoticeRow(mine, line, TextColor, 36);
            }
            Ui.Space(body, 20);
            Hint("Herkesin bildikleri", 44);
            if (view.publicLog.Count == 0) Note("Henüz bir şey yok.");
            else
            {
                var all = BandBox(body, !Day);
                foreach (var line in view.publicLog) NoticeRow(all, line, TextColor, 36);
            }
            if (isHost)
            {
                Ui.Space(body, 20);
                SoundToggle(body, "Aşama sesi");
                MusicControls(body);
            }
        }

        // Ses aç/kapa; seçim telefonda saklanır. Sesler yalnız oda sahibinin telefonunda çalar.
        void SoundToggle(Transform parent, string what)
        {
            Button button = null;
            Image soundIcon = null;
            string Caption() => what + (Sfx.Enabled ? "  ·  Açık" : "  ·  Kapalı");
            button = Ui.Button(parent, Caption(), () =>
            {
                Sfx.Enabled = !Sfx.Enabled;
                Ui.ButtonText(button).text = Caption();
                soundIcon.sprite = Sfx.Enabled ? art.iconSoundOn : art.iconSoundOff;
            }, Ui.Look.Normal, 43, 142, icon: Sfx.Enabled ? art.iconSoundOn : art.iconSoundOff);
            soundIcon = button.transform.Find("Simge").GetComponent<Image>();
        }

        // Müzik aç/kapa ve ses seviyesi (Kısık, Orta, Yüksek); seçim telefonda saklanır.
        void MusicControls(Transform parent, bool withLevel = true)
        {
            Button toggle = null, level = null;
            Image musicIcon = null;
            string ToggleCaption() => "Müzik" + (Music.Enabled ? "  ·  Açık" : "  ·  Kapalı");
            string LevelCaption() => "Müzik sesi  ·  " + Music.LevelNames[Music.Level];
            toggle = Ui.Button(parent, ToggleCaption(), () =>
            {
                Music.Enabled = !Music.Enabled;
                Ui.ButtonText(toggle).text = ToggleCaption();
                musicIcon.sprite = Music.Enabled ? art.iconSoundOn : art.iconSoundOff;
                if (level != null) level.interactable = Music.Enabled;
            }, Ui.Look.Normal, 43, 142, icon: Music.Enabled ? art.iconSoundOn : art.iconSoundOff);
            musicIcon = toggle.transform.Find("Simge").GetComponent<Image>();
            if (!withLevel) return;
            level = Ui.Button(parent, LevelCaption(), () =>
            {
                Music.Level = (Music.Level + 1) % Music.LevelNames.Length;
                Ui.ButtonText(level).text = LevelCaption();
            }, Ui.Look.Normal, 40, 128);
            level.interactable = Music.Enabled;
        }

        // ------------------------------------------------------------ Üst katmanlar

        // Tezhipli dikey pano; içerik kaydırılabilir sütundur. Kapat düğmesi panonun altındadır.
        // Pano belirerek açılır.
        void OpenOverlay(out RectTransform col, string closeLabel = "Kapat", bool fade = true)
        {
            Ui.Clear(overlayRoot);
            var group = overlayRoot.GetComponent<CanvasGroup>();
            if (group == null) group = overlayRoot.gameObject.AddComponent<CanvasGroup>();
            if (overlayFade != null) StopCoroutine(overlayFade);
            if (fade) overlayFade = StartCoroutine(FadeOverlay(group));
            else group.alpha = 1f;
            var shade = Ui.Panel(overlayRoot, new Color(0.02f, 0.03f, 0.08f, 0.82f), "Karartma");
            Ui.Fill(shade.rectTransform);

            var card = Ui.Panel(overlayRoot, Ui.Krem, "Kart");
            Ui.Fill(card.rectTransform, 24, 40, 24, 210);
            float padSide = 60, padTop = 60, padBottom = 60;
            if (Ui.PanelSprite != null)
            {
                card.sprite = Ui.PanelSprite;
                card.type = Image.Type.Sliced;
                card.pixelsPerUnitMultiplier = 1.85f;
                card.color = Color.white;
                padSide = 143; padTop = 125; padBottom = 126;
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
            Ui.Clear(overlayRoot);
            if (overlayFade != null) StopCoroutine(overlayFade);
            var group = overlayRoot.GetComponent<CanvasGroup>();
            if (group == null) group = overlayRoot.gameObject.AddComponent<CanvasGroup>();
            overlayFade = StartCoroutine(FadeOverlay(group));
            Ui.Fill(Ui.Panel(overlayRoot, new Color(.02f, .03f, .08f, .8f), "Karartma").rectTransform);
            var dialog = Ui.Panel(overlayRoot, Color.white, "Onay");
            dialog.sprite = art.dialog;
            dialog.type = Image.Type.Sliced;
            dialog.pixelsPerUnitMultiplier = 1.65f;
            dialog.rectTransform.sizeDelta = new Vector2(972, 782);
            Ui.Decoration(dialog.transform, icon ?? art.iconRules, .38f, .67f, .62f, .83f);
            var heading = Ui.Label(dialog.transform, title, 52, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Region(heading.rectTransform, .1f, .55f, .9f, .67f);
            var messageText = Ui.Label(dialog.transform, text, 40, Ui.Murekkep, TextAnchor.MiddleCenter);
            Ui.Region(messageText.rectTransform, .12f, .32f, .88f, .55f);
            Ui.Fit(messageText, 28, 42);
            var cancel = Ui.Button(dialog.transform, "Vazgeç", CloseOverlay, Ui.Look.Normal, 42, 132);
            var ok = Ui.Button(dialog.transform, okLabel, () => { CloseOverlay(); onOk(); }, Ui.Look.Danger, 42, 132);
            Ui.Region((RectTransform)cancel.transform, .08f, .13f, .49f, .30f);
            Ui.Region((RectTransform)ok.transform, .51f, .13f, .92f, .30f);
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

        // ------------------------------------------------------------ Oda ayarları
        //
        // Oda sahibi lobide süreleri (önayar ya da tek tek), oyunda çıkabilecek rolleri ve bazı kuralları
        // değiştirir. Her değişiklik ev sahibine gönderilir, lobideki herkese gösterilir ve bu telefonda saklanır.

        RoomSettings ShownSettings => isHost && mySettings != null ? mySettings :
            lobby != null && lobby.settings != null ? lobby.settings : RoomSettings.Default();

        static RoomSettings LoadRoomSettings()
        {
            string json = PlayerPrefs.GetString(PrefRoomSettings, "");
            if (string.IsNullOrEmpty(json)) return RoomSettings.Default();
            try
            {
                var loaded = JsonUtility.FromJson<RoomSettings>(json);
                return loaded != null ? loaded.Sanitized() : RoomSettings.Default();
            }
            catch (Exception)
            {
                return RoomSettings.Default();
            }
        }

        void ChangeSettings(Action<RoomSettings> edit)
        {
            if (!isHost || page != Page.Lobby) return;
            if (mySettings == null) mySettings = LoadRoomSettings();
            edit(mySettings);
            mySettings = mySettings.Sanitized();
            PlayerPrefs.SetString(PrefRoomSettings, JsonUtility.ToJson(mySettings));
            PlayerPrefs.Save();
            client?.Send(PacketTypes.Settings, mySettings);
            ShowRoomSettings(true);
            dirty = true;
        }

        void ShowRoomSettings(bool keepScroll = false)
        {
            // Yeniden çizerken kaydırma yeri korunur; böylece art arda + / – basmak kolaydır.
            var oldScroll = keepScroll ? overlayRoot.GetComponentInChildren<ScrollRect>() : null;
            Vector2 scrollAt = oldScroll != null ? oldScroll.content.anchoredPosition : Vector2.zero;

            OpenOverlay(out var col, "Tamam", fade: oldScroll == null);
            settingsPanel = col.gameObject;
            var s = ShownSettings;
            bool edit = isHost && page == Page.Lobby;

            Icon(col, art.iconSettings, 120);
            Ui.Label(col, "Oda ayarları", 54, Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, edit ? "Değişiklikleri odadaki herkes görür. Ayarlar bu telefonda saklanır, sonraki odalarda da kullanılır."
                : "Ayarları oda sahibi değiştirir.", 30, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);

            // Oyun modu
            SettingsHeading(col, "Oyun modu");
            if (edit)
            {
                var modes = Ui.Row(col, 12, 112);
                for (int m = 0; m < RoomSettings.ModeNames.Length; m++)
                {
                    int chosen = m;
                    Ui.Button(modes, RoomSettings.ModeNames[m], () => ChangeSettings(x => x.mode = chosen),
                        s.mode == m ? Ui.Look.Selected : Ui.Look.Normal, 40, 112);
                }
            }
            else Ui.Label(col, RoomSettings.ModeNames[s.mode] + " mod", 40, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Label(col, RoomSettings.ModeHints[s.mode], 30, Ui.Murekkep, TextAnchor.MiddleCenter);

            // Süreler
            SettingsHeading(col, "Süreler");
            if (edit)
            {
                var presets = Ui.Row(col, 12, 112);
                int current = s.PresetIndex();
                for (int p = 0; p < RoomSettings.PresetNames.Length; p++)
                {
                    int preset = p;
                    Ui.Button(presets, RoomSettings.PresetNames[p], () => ChangeSettings(x => x.UsePreset(preset)),
                        current == p ? Ui.Look.Selected : Ui.Look.Normal, 40, 112);
                }
            }
            Ui.Label(col, s.PresetIndex() == RoomSettings.DefaultPreset
                ? "Klasik: türün bilinen çevrim içi oyunlarındaki sürelere yakın."
                : s.PresetIndex() < 0 ? "Özel süreler." : $"Önayar: {s.PresetName()}.", 28, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
            foreach (RoomSettings.Timer t in Enum.GetValues(typeof(RoomSettings.Timer)))
            {
                var timer = t;
                StepperRow(col, RoomSettings.TimerNames[(int)t], $"{s.Seconds(t)} sn", edit,
                    s.CanStep(t, -1), s.CanStep(t, 1),
                    () => ChangeSettings(x => x.StepSeconds(timer, -1)),
                    () => ChangeSettings(x => x.StepSeconds(timer, 1)));
            }
            Ui.Label(col, "Gece herkes onaylayınca erken biter. Oylamada çoğunluk sağlanınca savunma hemen başlar.", 28, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);

            // Roller
            SettingsHeading(col, "Roller");
            if (s.IsSimple)
            {
                Ui.Label(col, "Basit modda yalnız Ahali ve Fedai (katil) vardır. Subaşı, özel roller ve tarafsızlar çıkmaz.", 30, Ui.Murekkep, TextAnchor.MiddleCenter);
                StepperRow(col, "Katil sayısı", s.KillersText(), edit, s.CanStepKillers(-1), s.CanStepKillers(1),
                    () => ChangeSettings(x => x.StepKillers(-1)), () => ChangeSettings(x => x.StepKillers(1)));
                Ui.Label(col, "Otomatik: 6–9 kişide 2, 10–15 kişide 3. Katiller oyuncuların yarısına ulaşamaz (6–7 kişide en çok 2, 8–9 kişide en çok 3).",
                    28, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Italic);
            }
            else Ui.Label(col, $"Subaşı her oyunda bulunur. Ahali ve Fedai boş yerleri doldurur. Kapalı tarafsızların yeri Kasaba'ya geçer. " +
                $"{s.OptionalOnCount}/{RoomSettings.OptionalRoles.Length} özel rol açık.", 30, Ui.Murekkep, TextAnchor.MiddleCenter);
            foreach (Faction faction in Enum.GetValues(typeof(Faction)))
            {
                if (s.IsSimple) break;
                var roles = RoomSettings.OptionalRoles.Where(r => RoleInfo.FactionOf(r) == faction).ToList();
                if (roles.Count == 0) continue;
                Ui.Label(col, RoleInfo.FactionName(faction), 38, Ui.FactionColor(faction), TextAnchor.MiddleLeft, FontStyle.Bold);
                for (int i = 0; i < roles.Count; i += 2)
                {
                    var row = Ui.Row(col, 12, 104);
                    for (int k = 0; k < 2; k++)
                    {
                        if (i + k >= roles.Count)
                        {
                            Ui.Rect("Bos", row).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                            continue;
                        }
                        var role = roles[i + k];
                        bool on = s.IsOn(role);
                        var toggle = Ui.Button(row, on ? RoleInfo.Name(role) : RoleInfo.Name(role) + " (kapalı)", () => ChangeSettings(x => x.SetOn(role, !x.IsOn(role))),
                            on ? Ui.Look.Normal : Ui.Look.Muted, 36, 104, edit, on ? art.iconReady : art.iconNotReady);
                        if (!on) toggle.gameObject.AddComponent<CanvasGroup>().alpha = .5f;   // Kapalı rol soluk görünür.
                    }
                }
            }

            // Kurallar
            SettingsHeading(col, "Kurallar");
            foreach (RoomSettings.Rule r in Enum.GetValues(typeof(RoomSettings.Rule)))
            {
                if (!RoomSettings.RuleApplies(r, s.IsSimple)) continue;
                var rule = r;
                StepperRow(col, RoomSettings.RuleNames[(int)r], s.Value(r).ToString(), edit,
                    s.CanStep(r, -1), s.CanStep(r, 1),
                    () => ChangeSettings(x => x.StepRule(rule, -1)),
                    () => ChangeSettings(x => x.StepRule(rule, 1)));
            }

            if (edit)
            {
                Ui.Space(col, 12);
                Ui.Button(col, "Varsayılanlara dön", () => ChangeSettings(x =>
                {
                    var d = RoomSettings.Default();
                    x.mode = d.mode;
                    x.killers = d.killers;
                    x.seconds = d.seconds;
                    x.rules = d.rules;
                    x.offRoles.Clear();
                }), Ui.Look.Normal, 40, 120);
            }

            if (oldScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                var scroll = overlayRoot.GetComponentInChildren<ScrollRect>();
                if (scroll != null) scroll.content.anchoredPosition = scrollAt;
            }
        }

        void SettingsHeading(Transform col, string title)
        {
            Ui.Space(col, 14);
            var header = Ui.Panel(col, Ui.Lacivert, "AyarBasligi");
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            var text = Ui.Label(header.transform, title, 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
            Ui.Fill(text.rectTransform);
        }

        // Ad, değer ve (oda sahibi için) – / + düğmeleri.
        void StepperRow(Transform col, string label, string value, bool edit, bool canDown, bool canUp, Action down, Action up)
        {
            var row = Ui.Row(col, 10, 100);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var name = Ui.Label(row, label, 32, Ui.Murekkep, TextAnchor.MiddleLeft);
            Ui.Fit(name, 22, 32);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (edit) StepButton(row, "–", canDown, down);
            var amount = Ui.Label(row, value, 36, Ui.Murekkep, TextAnchor.MiddleCenter, FontStyle.Bold);
            var le = amount.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 130;
            if (edit) StepButton(row, "+", canUp, up);
        }

        static void StepButton(Transform row, string text, bool enabled, Action act)
        {
            var b = Ui.Button(row, text, () => act(), Ui.Look.Normal, 52, 100, enabled);
            var le = b.GetComponent<LayoutElement>();
            le.flexibleWidth = 0;
            le.minWidth = le.preferredWidth = 120;
            Ui.Fill(Ui.ButtonText(b).rectTransform, 4, 4, 4, 8);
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
            BandLabel(col, "Rol rehberi", 50, textColor == Ui.Krem ? Ui.Altin : Ui.Kirmizi, TextAnchor.MiddleCenter, FontStyle.Bold, textColor == Ui.Krem);
            BandLabel(col, "Kumpas üyeleri birbirini tanır. Ağa kimliğini açıklayabilir. Ölenlerin rolünü herkes görür.", 32, textColor, TextAnchor.MiddleCenter, FontStyle.Italic, textColor == Ui.Krem);

            var inGame = view != null ? new HashSet<string>(view.rolesInGame.Select(r => r.Split('×')[0].Trim())) : null;
            foreach (Faction faction in Enum.GetValues(typeof(Faction)))
            {
                Ui.Space(col, 16);
                var header = Ui.Panel(col, Ui.FactionColor(faction), "TarafBasligi");
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
                Ui.Decoration(header.transform, art.Badge(faction), .04f, .01f, .18f, .99f);
                var title = Ui.Label(header.transform, RoleInfo.FactionName(faction), 40, Ui.Krem, TextAnchor.MiddleCenter, FontStyle.Bold);
                Ui.Fill(title.rectTransform);

                string goal = faction == Faction.Kasaba ? "Kumpas üyelerini ve varsa Yamyam’ı saf dışı bırak."
                    : faction == Faction.Kumpas ? "Ekibinle Kasaba’yı ve varsa Yamyam’ı saf dışı bırak."
                    : "Her tarafsız rolün kendi kazanma koşulu vardır.";
                BandLabel(col, goal, 36, textColor, TextAnchor.MiddleCenter, FontStyle.Normal, textColor == Ui.Krem);
                foreach (var role in RoleInfo.All.Where(r => RoleInfo.FactionOf(r) == faction))
                    CodexEntry(col, role, inGame != null && inGame.Contains(RoleInfo.Name(role)), textColor);
            }
        }

        void CodexEntry(Transform parent, Role role, bool inThisGame, Color textColor)
        {
            var row = Ui.Rect("Rol", parent);
            if (parent == body)
            {
                var paper = row.gameObject.AddComponent<Image>();
                paper.color = textColor == Ui.Krem ? NightBand : DayBand;
                paper.raycastTarget = false;
            }
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.padding = new RectOffset(12, 12, 14, 14);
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
            Ui.Label(text, RoleInfo.Description(role), 36, textColor);
        }
    }
}
