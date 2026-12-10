using UnityEngine;

namespace KorNokta.Surus
{
    /// <summary>Gösterge panelinde hız yazısı (3B TextMesh, ek paket gerektirmez).</summary>
    [RequireComponent(typeof(TextMesh))]
    public class HizGostergesi : MonoBehaviour
    {
        public AracHareketi arac;
        TextMesh yazi;
        int sonDeger = -1;

        void Awake() => yazi = GetComponent<TextMesh>();

        void Update()
        {
            if (arac == null) return;
            int v = Mathf.RoundToInt(arac.HizKmh);
            if (v == sonDeger) return;
            sonDeger = v;
            yazi.text = v < 0 ? "R " + (-v) + " km/s" : v + " km/s";   // R = geri vites
        }
    }
}
