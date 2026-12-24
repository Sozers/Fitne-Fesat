using System;
using FitneFesat.Core;

namespace FitneFesat.Game
{
    // Reklam ağı seçilmedi. Hazır reklam ve gerekli izinler yoksa sağlayıcı hiç çağrılmaz.
    public interface IEndAdProvider
    {
        bool CanShow { get; }
        void Show();
    }

    public sealed class EndOfGameAds
    {
        bool handled;

        public void Reset() => handled = false;

        // Sonuç sayfasında yalnızca ilk çizim. Sekme değişimi yeni bir gösterim başlatamaz.
        public void OnResult(PlayerView view, IEndAdProvider provider, Action<Exception> onFailure = null)
        {
            if (handled || view == null || !view.over || view.phase != (int)Phase.GameOver ||
                view.outcome == Outcome.Pending) return;
            handled = true;
            try
            {
                if (provider != null && provider.CanShow) provider.Show();
            }
            catch (Exception e) { onFailure?.Invoke(e); }
        }
    }
}
