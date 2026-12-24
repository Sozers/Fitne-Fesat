using UnityEngine;
using UnityEngine.EventSystems;

namespace FitneFesat.Game
{
    // Basılı tutulduğu sürece gizli içeriği gösterir, bırakınca örtüyü geri getirir.
    // Yüz yüze oyunda yandakilerin rol kartını görmemesi için.
    public class HoldToReveal : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        GameObject secret;
        GameObject cover;

        public void Setup(GameObject secretContent, GameObject coverContent)
        {
            secret = secretContent;
            cover = coverContent;
            Show(false);
        }

        public void Reveal(bool reveal) { Show(reveal); }

        void Show(bool reveal)
        {
            if (secret != null) secret.SetActive(reveal);
            if (cover != null) cover.SetActive(!reveal);
        }

        public void OnPointerDown(PointerEventData eventData) { Show(true); }
        public void OnPointerUp(PointerEventData eventData) { Show(false); }
        public void OnPointerExit(PointerEventData eventData) { Show(false); }
        void OnApplicationFocus(bool focused) { if (!focused) Show(false); }
        void OnApplicationPause(bool paused) { if (paused) Show(false); }
        void OnDisable() { Show(false); }
    }
}
