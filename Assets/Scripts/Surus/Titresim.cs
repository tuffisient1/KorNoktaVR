using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace KorNokta.Surus
{
    /// <summary>VR kontrolcülerine titreşim (haptik) gönderen küçük yardımcı.</summary>
    public static class Titresim
    {
        static XRBaseInputInteractor[] onbellek;
        static float onbellekZamani = -10f;

        /// <summary>Tek bir ele (tutan kontrolcüye) titreşim.</summary>
        public static void Gonder(object interactor, float siddet, float sure)
        {
            if (interactor is XRBaseInputInteractor el) el.SendHapticImpulse(Mathf.Clamp01(siddet), sure);
        }

        /// <summary>Sahnedeki tüm kontrolcülere titreşim (ör. çarpışma).</summary>
        public static void Hepsine(float siddet, float sure)
        {
            if (onbellek == null || Time.unscaledTime - onbellekZamani > 5f)
            {
                onbellek = Object.FindObjectsByType<XRBaseInputInteractor>(FindObjectsSortMode.None);
                onbellekZamani = Time.unscaledTime;
            }
            foreach (var el in onbellek)
                if (el != null && el.isActiveAndEnabled) el.SendHapticImpulse(Mathf.Clamp01(siddet), sure);
        }
    }
}
