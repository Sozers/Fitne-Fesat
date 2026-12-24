using UnityEngine;
using UnityEngine.UI;

namespace FitneFesat.Game
{
    // Ekranı doldururken 9 dilimin yalnızca ortasını uzat. Köşeler ve menüdeki kişiler kırpılmaz.
    [RequireComponent(typeof(Image))]
    public sealed class PortraitBackdrop : MonoBehaviour
    {
        Image picture;

        public void Set(Sprite sprite)
        {
            if (picture == null) picture = GetComponent<Image>();
            picture.raycastTarget = false;
            picture.sprite = sprite;
            picture.type = Image.Type.Sliced;
            picture.enabled = sprite != null;
            OnRectTransformDimensionsChange();
        }

        void OnRectTransformDimensionsChange()
        {
            if (picture == null || picture.sprite == null) return;
            var target = picture.rectTransform.rect;
            if (target.width <= 0 || target.height <= 0) return;
            Rect source = picture.sprite.rect;
            picture.pixelsPerUnitMultiplier = Mathf.Max(source.width / target.width, source.height / target.height);
        }
    }
}
