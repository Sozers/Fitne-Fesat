using FitneFesat.Core;
using UnityEngine;

namespace FitneFesat.Game
{
    // Oyunun kullandığı görsellerin listesi. Editördeki "Fitne ve Fesat > Projeyi Hazırla" komutu doldurur.
    [CreateAssetMenu(menuName = "Fitne ve Fesat/Görsel Kütüphanesi", fileName = "ArtLibrary")]
    public class ArtLibrary : ScriptableObject
    {
        public Font headingFont;

        [Tooltip("Role sırasıyla (Aga, Kadi, ... Maskara) rol portreleri.")]
        public Sprite[] portraits = new Sprite[RoleInfo.All.Length];

        [Header("Dikey arka planlar")]
        public Sprite menuBackground;
        public Sprite nightBackground;
        public Sprite morningBackground;
        public Sprite dayBackground;
        public Sprite townEnd;
        public Sprite plotEnd;
        public Sprite cannibalEnd;
        public Sprite drawEnd;

        [Header("Arayüz parçaları")]
        public Sprite buttonWide;
        public Sprite buttonConfirm;
        public Sprite buttonDanger;
        public Sprite buttonPressed;
        public Sprite buttonCircle;
        public Sprite panelVertical;
        public Sprite timerRing;
        public Sprite titleFrame;
        public Sprite cardFront;
        public Sprite cardBack;
        public Sprite plate;
        public Sprite deadPlate;
        public Sprite jailedPlate;
        public Sprite badgeTown;
        public Sprite badgePlot;
        public Sprite badgeNeutral;

        [Header("Telefon kontrolleri")]
        public Sprite tabTown;
        public Sprite tabRole;
        public Sprite tabLog;
        public Sprite tabCodex;
        public Sprite phaseDay;
        public Sprite phaseNight;
        public Sprite smallButton;
        public Sprite bottomBand;
        public Sprite dialog;
        public Sprite selectFrame;
        public Sprite voteSeal;
        public Sprite noteRibbon;
        public Sprite jailBars;

        [Header("Olay ve menü simgeleri")]
        public Sprite iconDeathPlot;
        public Sprite iconDeathShot;
        public Sprite iconDeathCannibal;
        public Sprite iconDeathExecute;
        public Sprite iconDeathRemorse;
        public Sprite iconDeath;
        public Sprite iconInnocent;
        public Sprite iconSuspicious;
        public Sprite iconVisitor;
        public Sprite iconProtected;
        public Sprite iconDistracted;
        public Sprite iconJailed;
        public Sprite iconVote;
        public Sprite iconVoteDouble;
        public Sprite iconAbstain;
        public Sprite iconTime;
        public Sprite iconSentence;
        public Sprite iconTie;
        public Sprite iconOwner;
        public Sprite iconYou;
        public Sprite iconReady;
        public Sprite iconNotReady;
        public Sprite iconJoin;
        public Sprite iconLobby;
        public Sprite iconBack;
        public Sprite iconSettings;
        public Sprite iconSoundOn;
        public Sprite iconSoundOff;
        public Sprite iconNetOn;
        public Sprite iconNetOff;
        public Sprite iconHowto;
        public Sprite iconRules;
        public Sprite iconHost;
        public Sprite iconName;
        public Sprite iconExit;

        [Header("Arayüz atlası (FitneFesat_UI_Atlas)")]
        public Sprite titleBanner;
        public Sprite progressFrame;

        [Header("Simgeler")]
        public Sprite iconKama;
        public Sprite iconMedicine;
        public Sprite iconScale;
        public Sprite iconTelescope;
        public Sprite iconBasket;
        public Sprite iconDrum;
        public Sprite iconKeys;
        public Sprite iconDocument;

        [Header("Tezhip simgeleri (Kaynak/Tezhip_Ikon_Seti.png'den kesilir)")]
        public Sprite tezhipAtes;
        public Sprite tezhipMektup;
        public Sprite tezhipHancer;
        public Sprite tezhipHalka;
        public Sprite tezhipKapi;

        [Header("Yazı tipleri (OFL)")]
        public Font titleFont;
        public Font bodyFont;

        // Açılıştaki stüdyo kartı (Mysterious Cengaver Studios).
        public Sprite studioLogo;

        // Stüdyo kartından sonra gelen oyun amblemi (UI/Arayuz/Uygulama/splash.png).
        public Sprite gameSplash;

        public Sprite Badge(Faction faction)
        {
            if (faction == Faction.Kumpas) return badgePlot;
            if (faction == Faction.Tarafsiz) return badgeNeutral;
            return badgeTown;
        }

        public Sprite Background(Phase phase, Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Town: return townEnd;
                case Outcome.Plot: return plotEnd;
                case Outcome.Cannibal: return cannibalEnd;
                case Outcome.Draw: return drawEnd;
            }
            if (phase == Phase.Night) return nightBackground;
            if (phase == Phase.Morning) return morningBackground;
            return dayBackground;
        }

        public Sprite NoticeIcon(NoticeKind kind)
        {
            switch (kind)
            {
                case NoticeKind.Death: return iconDeath;
                case NoticeKind.Plot: return iconDeathPlot;
                case NoticeKind.Shot: return iconDeathShot;
                case NoticeKind.Cannibal: return iconDeathCannibal;
                case NoticeKind.Execution: return iconDeathExecute;
                case NoticeKind.Remorse: return iconDeathRemorse;
                case NoticeKind.Innocent: return iconInnocent;
                case NoticeKind.Suspicious: return iconSuspicious;
                case NoticeKind.Visitor: return iconVisitor;
                case NoticeKind.Protected: return iconProtected;
                case NoticeKind.Distracted: return iconDistracted;
                case NoticeKind.Jailed: return iconJailed;
                case NoticeKind.DoubleVote: return iconVoteDouble;
                case NoticeKind.Vote: return iconVote;
                case NoticeKind.Abstain: return iconAbstain;
                case NoticeKind.Sentence: return iconSentence;
                case NoticeKind.Tie: return iconTie;
                default: return iconDocument;
            }
        }

        public Sprite Portrait(int role)
        {
            return portraits != null && role >= 0 && role < portraits.Length ? portraits[role] : null;
        }

        public Sprite Portrait(Role role)
        {
            return Portrait((int)role);
        }

        // Rolün gece eylemini anlatan simge (yoksa null).
        public Sprite Icon(Role role)
        {
            switch (role)
            {
                case Role.Aga:
                case Role.Kadi: return iconScale;
                case Role.Subasi:
                case Role.Mufteri: return iconDocument;
                case Role.Kabadayi:
                case Role.Zorba:
                case Role.Fedai:
                case Role.Yamyam:
                case Role.Kanli: return iconKama;
                case Role.Hekim: return iconMedicine;
                case Role.Gozcu: return iconTelescope;
                case Role.Cengi:
                case Role.Maskara: return iconDrum;
                case Role.Ahali:
                case Role.Dervis: return iconBasket;
                default: return null;
            }
        }
    }
}
