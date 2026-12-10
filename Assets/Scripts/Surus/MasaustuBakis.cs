using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace KorNokta.Surus
{
    /// <summary>
    /// Gözlüksüz testte VR'daki kafa çevirmeyi fareyle taklit eder:
    /// fareyi sol ya da sağ tuşla sürükle = etrafa bak, orta tuş = tekrar öne bak.
    /// Gerçek gözlük takılıyken ya da XR Device Simulator açıkken devre dışıdır.
    /// </summary>
    public class MasaustuBakis : MonoBehaviour
    {
        [Tooltip("Derece / piksel")] public float hassasiyet = 0.15f;
        public float maxYukariAsagi = 80f;

        float yaw, pitch;
        Transform kamera;

        public static bool Aktif => !KlavyeGirdisi.SimulatorAcik && !XRSettings.isDeviceActive;

        public void OneBak() { yaw = 0f; pitch = 0f; }

        void LateUpdate()
        {
            if (!Aktif) return;
            var y = RolYoneticisi.Ornek;
            if (y == null || y.xrOrigin == null) return;
            if (kamera == null)
            {
                var o = y.xrOrigin.GetComponent<XROrigin>();
                if (o == null || o.Camera == null) return;
                kamera = o.Camera.transform;
            }

            var m = Mouse.current;
            if (m != null)
            {
                if (m.rightButton.isPressed || m.leftButton.isPressed)
                {
                    Vector2 d = m.delta.ReadValue();
                    yaw = Mathf.Repeat(yaw + d.x * hassasiyet + 180f, 360f) - 180f;
                    pitch = Mathf.Clamp(pitch - d.y * hassasiyet, -maxYukariAsagi, maxYukariAsagi);
                }
                if (m.middleButton.wasPressedThisFrame) OneBak();
            }
            kamera.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
