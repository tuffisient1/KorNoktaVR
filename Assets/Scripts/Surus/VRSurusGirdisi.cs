using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Surus
{
    /// <summary>
    /// VR sürüş: direksiyon/gidon VRDireksiyon'dan, gaz sağ tetikten, fren sol tetikten okunur.
    /// Bağlantılar standart XR kontrolcü yollarıdır (Quest, Pico, Index ve XR Device Simulator ile çalışır).
    /// </summary>
    public class VRSurusGirdisi : MonoBehaviour, IAracGirdisi
    {
        public VRDireksiyon direksiyon;
        [Range(0f, 0.3f)] public float oluBolge = 0.05f;

        InputAction gazAksiyonu, frenAksiyonu;

        public float Direksiyon => direksiyon != null ? direksiyon.Deger : 0f;
        public float Gaz { get; private set; }
        public float Fren { get; private set; }
        public bool AnlikDireksiyon => direksiyon != null && direksiyon.Tutuluyor;

        void OnEnable()
        {
            gazAksiyonu = new InputAction("Gaz", InputActionType.Value, "<XRController>{RightHand}/trigger");
            frenAksiyonu = new InputAction("Fren", InputActionType.Value, "<XRController>{LeftHand}/trigger");
            gazAksiyonu.Enable();
            frenAksiyonu.Enable();
        }

        void OnDisable()
        {
            gazAksiyonu?.Disable(); gazAksiyonu?.Dispose();
            frenAksiyonu?.Disable(); frenAksiyonu?.Dispose();
            Gaz = Fren = 0;
        }

        void Update()
        {
            Gaz = Oku(gazAksiyonu);
            Fren = Oku(frenAksiyonu);
        }

        float Oku(InputAction a)
        {
            float v = a != null ? a.ReadValue<float>() : 0f;
            return v < oluBolge ? 0f : Mathf.InverseLerp(oluBolge, 1f, v);
        }
    }
}
