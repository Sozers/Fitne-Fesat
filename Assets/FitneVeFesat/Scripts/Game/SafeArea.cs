using UnityEngine;
using UnityEngine.UI;

namespace FitneFesat.Game
{
    // Telefonun çentik, kamera deliği ve alt ev çubuğu bölgelerini dışarıda bırakır:
    // bağlı olduğu RectTransform'u Screen.safeArea'ya göre sabitler. Ekran dönerse ya da değişirse yeniden uyar.
    // Lobideki reklam şeridi gösterilirken güvenli alanın üstünden şeridin yüksekliği de düşülür.
    // adStrip açıksa tersine yalnız şeridin yerini kaplar (şeridin arkasındaki koyu zemin).
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        public bool adStrip;

        RectTransform rt;
        Rect applied;
        Vector2Int size;
        float reserve = -1f;

        void Awake()
        {
            rt = (RectTransform)transform;
            Apply();
        }

        // adStrip, bileşen eklendikten sonra açıldığı için ilk karede yeniden uygulanır.
        void Start()
        {
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != applied || Screen.width != size.x || Screen.height != size.y || reserve != Ads.TopReservePixels) Apply();
        }

        void Apply()
        {
            applied = Screen.safeArea;
            size = new Vector2Int(Screen.width, Screen.height);
            reserve = Ads.TopReservePixels;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var min = applied.position;
            var max = applied.position + applied.size;
            if (adStrip)
            {
                min = new Vector2(0f, max.y - reserve);
                max = new Vector2(Screen.width, max.y);
                var image = GetComponent<Image>();
                if (image != null) image.enabled = reserve > 0f;
            }
            else max.y -= reserve;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
