using FitneFesat.Core;
using UnityEngine;

namespace FitneFesat.Game
{
    // Oyunun kullandığı görsellerin listesi. Editördeki "Fitne ve Fesat > Projeyi Hazırla" komutu doldurur.
    [CreateAssetMenu(menuName = "Fitne ve Fesat/Görsel Kütüphanesi", fileName = "ArtLibrary")]
    public class ArtLibrary : ScriptableObject
    {
        [Tooltip("Role sırasıyla (Aga, Kadi, ... Maskara) rol portreleri.")]
        public Sprite[] portraits = new Sprite[16];
        public Sprite menuBackground;

        [Header("Arayüz atlası (FitneFesat_UI_Atlas)")]
        public Sprite titleBanner;
        public Sprite buttonWide;
        public Sprite buttonCircle;
        public Sprite panelVertical;
        public Sprite progressFrame;
        public Sprite badgeShield;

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
