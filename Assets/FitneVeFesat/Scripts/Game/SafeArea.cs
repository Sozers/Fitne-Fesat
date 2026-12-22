using UnityEngine;

namespace FitneFesat.Game
{
    // Telefonun çentik, kamera deliği ve alt ev çubuğu bölgelerini dışarıda bırakır:
    // bağlı olduğu RectTransform'u Screen.safeArea'ya göre sabitler. Ekran dönerse ya da değişirse yeniden uyar.
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        RectTransform rt;
        Rect applied;
        Vector2Int size;

        void Awake()
        {
            rt = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != applied || Screen.width != size.x || Screen.height != size.y) Apply();
        }

        void Apply()
        {
            applied = Screen.safeArea;
            size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var min = applied.position;
            var max = applied.position + applied.size;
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
