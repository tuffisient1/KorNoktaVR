using KorNokta.AynaReplay;
using KorNokta.Surus;
using KorNokta.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Gorev
{
    /// <summary>
    /// Sürüş sırasında oyunu durdurup menü açar: klavyede Esc, VR'da sol kontrolcüdeki Y tuşu.
    /// Aynı tuş ya da "Devam Et" oyunu kaldığı yerden sürdürür. VRMenuYoneticisi tarafından otomatik eklenir.
    /// </summary>
    public class DuraklatmaMenusu : MonoBehaviour
    {
        [Tooltip("Panelin göze uzaklığı (m)")] public float mesafe = 0.95f;

        public bool Duraklatildi { get; private set; }

        VRMenuYoneticisi menu;
        RectTransform panel;
        InputAction vrTusu;
        float oncekiZaman = 1f;
        bool oncekiTusTesti, oncekiBakis, vrBasildi;

        void Awake() => menu = GetComponent<VRMenuYoneticisi>();

        void OnEnable()
        {
            vrTusu = new InputAction("Duraklat", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton");
            vrTusu.performed += _ => vrBasildi = true;   // olayla al: basış hiçbir karede kaçmasın
            vrTusu.Enable();
        }

        void OnDisable()
        {
            Kapat();
            vrTusu?.Disable();
            vrTusu?.Dispose();
        }

        void Update()
        {
            bool basildi = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                           || vrBasildi;
            vrBasildi = false;
            if (!basildi) return;
            if (Duraklatildi) Kapat();
            else if (Acilabilir()) Ac();
        }

        bool Acilabilir()
        {
            if (menu == null || !menu.OyunAktif) return false;                                          // menü ya da karne açık
            if (menu.gorevYoneticisi != null && menu.gorevYoneticisi.KutlamaVar) return false;
            return CrashReplayManager.Instance == null || !CrashReplayManager.Instance.IsReplaying;      // tekrar, zamanı kendisi yönetiyor
        }

        void Ac()
        {
            Duraklatildi = true;
            oncekiZaman = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            var rol = menu.rolYoneticisi;
            if (rol != null)
            {
                oncekiTusTesti = rol.testTuslari;
                rol.testTuslari = false;
                var bakis = rol.GetComponent<MasaustuBakis>();
                oncekiBakis = bakis != null && bakis.enabled;
                if (bakis != null) bakis.enabled = false;   // düğmeye tıklarken görüş dönmesin
            }

            if (panel == null) Kur();
            panel.gameObject.SetActive(true);
            OyunPaneli.OnuneKoy(panel, mesafe);
        }

        /// <summary>Paneli kapatır ve oyunu kaldığı yerden sürdürür.</summary>
        public void Kapat()
        {
            if (!Duraklatildi) return;
            Duraklatildi = false;
            Time.timeScale = oncekiZaman;
            AudioListener.pause = false;
            if (panel != null) panel.gameObject.SetActive(false);

            var rol = menu != null ? menu.rolYoneticisi : null;
            if (rol == null) return;
            rol.testTuslari = oncekiTusTesti;
            var bakis = rol.GetComponent<MasaustuBakis>();
            if (bakis != null) bakis.enabled = oncekiBakis;
        }

        void Kur()
        {
            panel = OyunPaneli.Olustur("Duraklatma_Paneli", menu, new Vector2(620f, 460f), 0.0012f);
            OyunPaneli.Yazi(panel, menu, "OYUN DURAKLATILDI", 165f, 60f, 42f, OyunPaneli.Koyu, true);
            OyunPaneli.Dugme(panel, menu, "Devam Et", 65f, Kapat);
            OyunPaneli.Dugme(panel, menu, "Baştan Başla", -40f, () => { Kapat(); menu.SenaryoyuBaslat(); });
            OyunPaneli.Dugme(panel, menu, "Ana Menü", -145f, () => { Kapat(); menu.AnaMenuyeDon(); });
            OyunPaneli.HepUstte(panel);
        }
    }
}
