using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Surus
{
    /// <summary>
    /// Gözlüksüz test için klavye: W/↑ gaz, S/↓ ya da Boşluk fren, A/D ya da ←/→ direksiyon.
    /// Sahnede XR Device Simulator varsa kendini kapatır (simülatör de W/A/S/D kullanır);
    /// o durumda sürüş simüle edilen kontrolcülerle yapılır.
    /// </summary>
    public class KlavyeGirdisi : MonoBehaviour, IAracGirdisi
    {
        public float Direksiyon { get; private set; }
        public float Gaz { get; private set; }
        public float Fren { get; private set; }
        public bool AnlikDireksiyon => false;

        public static bool SimulatorAcik { get; private set; }
        static int sonKontrolKaresi = -1;

        void Update()
        {
            SimulatorKontrol();
            var k = Keyboard.current;
            if (k == null || SimulatorAcik) { Direksiyon = Gaz = Fren = 0; return; }
            float sag = (k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1f : 0f;
            float sol = (k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1f : 0f;
            Direksiyon = sag - sol;
            Gaz = (k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f;
            Fren = (k.sKey.isPressed || k.downArrowKey.isPressed || k.spaceKey.isPressed) ? 1f : 0f;
        }

        // simülatör örnek (sample) derlemesinde olduğu için türü adıyla aranır; saniyede bir kontrol edilir
        static void SimulatorKontrol()
        {
            if (sonKontrolKaresi >= 0 && Time.frameCount - sonKontrolKaresi < 60) return;
            sonKontrolKaresi = Time.frameCount;
            SimulatorAcik = false;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                var ad = mb.GetType().Name;
                if (mb.isActiveAndEnabled && (ad == "XRDeviceSimulator" || ad == "XRInteractionSimulator")) { SimulatorAcik = true; return; }
            }
        }
    }
}
