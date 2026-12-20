using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace KorNokta.Surus
{
    /// <summary>
    /// Gözlüksüz test için ekranın sol üstünde rol, hız, sinyal ve tuş rehberi.
    /// Yalnızca bilgisayar ekranında görünür (VR gözlüğüne çizilmez). H ile açılır/kapanır.
    /// </summary>
    public class TusRehberi : MonoBehaviour
    {
        public bool gorunur = true;
        GUIStyle kutu, yazi;

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.hKey.wasPressedThisFrame && !KlavyeGirdisi.SimulatorAcik) gorunur = !gorunur;
        }

        void OnGUI()
        {
            if (!gorunur) return;
            if (XRSettings.isDeviceActive && !KlavyeGirdisi.SimulatorAcik) return;   // gerçek gözlük takılıyken gösterme
            var y = RolYoneticisi.Ornek;
            if (y == null || y.OyuncuAraci == null) return;

            if (kutu == null)
            {
                kutu = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(10, 10, 8, 8) };
                yazi = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
                yazi.normal.textColor = Color.white;
            }

            var arac = y.OyuncuAraci;
            string rol = y.AktifRol == Rol.KamyonSoforu ? "Kamyon şoförü" : "Bisikletli";
            string hiz = arac.GeriGidiyor ? $"R {Mathf.Abs(arac.HizKmh):0} km/s" : $"{arac.HizKmh:0} km/s";
            string sinyal = "";
            var s = arac.GetComponent<SinyalSistemi>();
            if (s != null) sinyal = s.AktifYon == SinyalYonu.Yok ? "  |  Sinyal: kapalı" : $"  |  Sinyal: <color=#ffb020>{(s.AktifYon == SinyalYonu.Sol ? "← sol" : "sağ →")}</color>";

            string tuslar = KlavyeGirdisi.SimulatorAcik
                ? "XR Device Simulator açık: sürüş kontrolcülerle\n" + (y.menudeBasla ? "" : "F1 rol değiştir   ") + "F2 başa al   F3 koltuğa hizala   F4 direksiyon testi"
                : "W/↑ gaz   S/↓/Boşluk fren (durunca basılı tut: geri)   A/D direksiyon\n" +
                  (s != null ? "Q/E sinyal   " : "") + (y.menudeBasla ? "" : "Tab rol değiştir   ") + "R başa al   F3 koltuğa hizala   H rehberi gizle\n" +
                  "Fareyle sürükle: etrafa bak   Orta tık: öne bak   Esc: duraklat / menü";

            string metin = $"<b>{rol}</b>   {hiz}{sinyal}\n{tuslar}";
            var boyut = yazi.CalcSize(new GUIContent(metin));
            var alan = new Rect(10, 10, boyut.x + 24, boyut.y + 18);
            GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.85f);
            GUI.DrawTexture(alan, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(alan.x + 12, alan.y + 9, boyut.x, boyut.y), metin, yazi);
        }
    }
}
