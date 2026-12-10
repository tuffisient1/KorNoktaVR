using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Surus
{
    /// <summary>
    /// Gözlüksüz test için klavye: W/↑ gaz, S/↓ ya da Boşluk fren, A/D ya da ←/→ direksiyon.
    /// </summary>
    public class KlavyeGirdisi : MonoBehaviour, IAracGirdisi
    {
        public float Direksiyon { get; private set; }
        public float Gaz { get; private set; }
        public float Fren { get; private set; }
        public bool AnlikDireksiyon => false;

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) { Direksiyon = Gaz = Fren = 0; return; }
            float sag = (k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1f : 0f;
            float sol = (k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1f : 0f;
            Direksiyon = sag - sol;
            Gaz = (k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f;
            Fren = (k.sKey.isPressed || k.downArrowKey.isPressed || k.spaceKey.isPressed) ? 1f : 0f;
        }
    }
}
