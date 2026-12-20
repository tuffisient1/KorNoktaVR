using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Surus
{
    public enum Rol { KamyonSoforu, Bisikletli }

    /// <summary>
    /// Kullanıcının hangi aracı sürdüğünü yönetir: VR kamerasını (XR Origin) o aracın koltuğuna taşır,
    /// o araca oyuncu girdisini, diğerine otomatik sürüşü verir.
    /// Menü (Öğrenci 4) bu sınıfı çağırır:  RolYoneticisi.Ornek.RolSec(Rol.Bisikletli);
    /// Test tuşları: Tab/F1 = rol değiştir (yalnızca menudeBasla kapalıyken), R/F2 = başa al, F3 = koltuğa hizala, F4 = direksiyon testi (XR Device Simulator Tab ve R kullanır).
    /// VR: sol kontrolcü menü tuşu = koltuğa hizala.
    /// </summary>
    public class RolYoneticisi : MonoBehaviour
    {
        public static RolYoneticisi Ornek { get; private set; }

        [Serializable]
        public class AracBaglantisi
        {
            public AracHareketi arac;
            public Transform koltuk;
            public OyuncuGirdisi oyuncuGirdisi;
            public OtomatikSurus otomatik;
            public VRDireksiyon vrDireksiyon;
        }

        public Transform xrOrigin;
        public AracBaglantisi kamyon;
        public AracBaglantisi bisiklet;
        public Rol baslangicRolu = Rol.KamyonSoforu;
        [Tooltip("Diğer araç, kullanıcı hareket etmeye başlayınca yola çıkar")] public bool oyuncuyuBekle = true;
        public bool testTuslari = true;
        public bool menudeBasla = true; // eklendi
        public bool digerAracKilitli = false; // Tutorial sırasında diğer aracı (bisikletliyi) sabit tutar

        [Header("Koltuğa hizalama")]
        [Tooltip("Şoförün gözünün koltuk noktasından yüksekliği (m)")] public float kamyonGozYuksekligi = 1.15f;
        [Tooltip("Bisikletlinin gözünün yerden yüksekliği (m)")] public float bisikletGozYuksekligi = 1.55f;

        public Rol AktifRol { get; private set; }
        public AracHareketi OyuncuAraci => Baglanti(AktifRol).arac;
        public AracHareketi DigerArac => Baglanti(Diger(AktifRol)).arac;

        /// <summary>Rol değişince (menü, puanlama, replay dinleyebilir).</summary>
        public event Action<Rol> RolDegisti;
        /// <summary>Araçlar başa alınınca.</summary>
        public event Action SenaryoSifirlandi;

        bool digerBasladi;

        InputAction hizalaAksiyonu;

        void Awake()
        {
            Ornek = this;
            if (GetComponent<TusRehberi>() == null) gameObject.AddComponent<TusRehberi>();   // gözlüksüz testte ekran rehberi
            var bakis = GetComponent<MasaustuBakis>();
            if (bakis == null) bakis = gameObject.AddComponent<MasaustuBakis>(); // gözlüksüz testte fareyle bakış
            if (menudeBasla) bakis.enabled = false; // Menüdeyken farenin ekranı kavrayıp döndürmesini kapat
            //Ornek = this;
            //if (GetComponent<TusRehberi>() == null) gameObject.AddComponent<TusRehberi>();   // gözlüksüz testte ekran rehberi
            //if (GetComponent<MasaustuBakis>() == null) gameObject.AddComponent<MasaustuBakis>(); // gözlüksüz testte fareyle bakış
        }

        void OnDestroy() { if (Ornek == this) Ornek = null; }
        //void OnDestroy() { if (Ornek == this) Ornek = null; }
        //void Start() => RolSec(baslangicRolu); degistirildi: 
        void Start()
        {
            if (menudeBasla)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                RolSec(baslangicRolu);
            }
        }
        //{ if (!menudeBasla) RolSec(baslangicRolu); }
        void OnEnable()
        {
            // sol kontrolcünün menü tuşu: kafayı koltuğa yeniden hizala
            hizalaAksiyonu = new InputAction("Hizala", InputActionType.Button, "<XRController>{LeftHand}/menu");
            hizalaAksiyonu.AddBinding("<XRController>{LeftHand}/menuButton");
            hizalaAksiyonu.performed += _ => KoltugaHizala();
            hizalaAksiyonu.Enable();
        }

        void OnDisable()
        {
            hizalaAksiyonu?.Disable();
            hizalaAksiyonu?.Dispose();
        }

        /// <summary>
        /// Kullanıcının kafasını (kamerayı) aktif aracın sürüş noktasına taşır ve aracın önüne çevirir.
        /// Kullanıcının boyu ve gerçek odadaki duruşu ne olursa olsun bakış doğru yerden başlar.
        /// </summary>
        public void KoltugaHizala()
        {
            if (xrOrigin == null) return;
            var bakis = GetComponent<MasaustuBakis>();
            if (bakis != null && MasaustuBakis.Aktif) bakis.OneBak();
            var origin = xrOrigin.GetComponent<XROrigin>();
            var koltuk = Baglanti(AktifRol).koltuk;
            if (origin == null || origin.Camera == null || koltuk == null) return;

            Vector3 yukari = koltuk.up;
            Vector3 kameraIleri = Vector3.ProjectOnPlane(origin.Camera.transform.forward, yukari);
            Vector3 koltukIleri = Vector3.ProjectOnPlane(koltuk.forward, yukari);
            if (kameraIleri.sqrMagnitude > 1e-4f)
                origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(kameraIleri, koltukIleri, yukari));

            float goz = AktifRol == Rol.KamyonSoforu ? kamyonGozYuksekligi : bisikletGozYuksekligi;
            origin.MoveCameraToWorldLocation(koltuk.position + yukari * goz);
        }

        IEnumerator GecikmeliHizala()
        {
            // takip verisi birkaç kare sonra gelir; erken ve geç iki kez hizala
            yield return new WaitForSeconds(0.3f);
            KoltugaHizala();
            yield return new WaitForSeconds(1.0f);
            KoltugaHizala();
        }

        public void RolSec(Rol rol)
        {
            AktifRol = rol;
            var bakis = GetComponent<MasaustuBakis>();
            if (bakis != null) bakis.enabled = true; // Sürüş başlayınca fareyle bakışı aç
            var oyuncu = Baglanti(rol);
            var diger = Baglanti(Diger(rol));

            if (xrOrigin != null && oyuncu.koltuk != null)
            {
                xrOrigin.SetParent(oyuncu.koltuk, false);
                xrOrigin.localPosition = Vector3.zero;
                xrOrigin.localRotation = Quaternion.identity;
            }

            oyuncu.arac.GirdiAyarla(oyuncu.oyuncuGirdisi);
            diger.arac.GirdiAyarla(diger.otomatik);
            oyuncu.arac.geriVites = true;
            diger.arac.geriVites = false;
            foreach (var s in oyuncu.arac.GetComponents<SinyalSistemi>()) s.oyuncuKontrolu = true;
            foreach (var s in diger.arac.GetComponents<SinyalSistemi>()) s.oyuncuKontrolu = false;
            if (oyuncu.vrDireksiyon != null) oyuncu.vrDireksiyon.enabled = true;
            if (diger.vrDireksiyon != null) diger.vrDireksiyon.enabled = false;

            Sifirla();
            StartCoroutine(GecikmeliHizala());
            RolDegisti?.Invoke(rol);
        }

        /// <summary>İki aracı da başlangıç konumuna alır; diğer araç yeniden bekler.</summary>
        public void Sifirla()
        {
            foreach (var b in new[] { kamyon, bisiklet })
            {
                b.arac.Sifirla();
                if (b.otomatik != null) b.otomatik.Sifirla();
                if (b.vrDireksiyon != null) b.vrDireksiyon.Sifirla();
            }
            digerBasladi = false;
            if (!oyuncuyuBekle) DigeriBaslat();
            SenaryoSifirlandi?.Invoke();
        }

        void DigeriBaslat()
        {
            if (digerAracKilitli) return;
            var d = Baglanti(Diger(AktifRol));
            if (d.otomatik != null) d.otomatik.Baslat();
            digerBasladi = true;
        }

        void Update()
        {
            if (!digerAracKilitli && !digerBasladi && OyuncuAraci != null && OyuncuAraci.HizKmh > 2f) DigeriBaslat();
            if (!testTuslari || Keyboard.current == null) return;
            var k = Keyboard.current;
            // Tab / R: simülatör yokken (simülatör bu tuşları kendisi kullanır). F1 / F2 her zaman çalışır.
            bool simulatorYok = !KlavyeGirdisi.SimulatorAcik;
            // Rol menüden seçilir; sürüş ortasında değişmesin. Tuş yalnızca menüsüz test sahnesinde (menudeBasla kapalı) çalışır.
            if (!menudeBasla && (k.f1Key.wasPressedThisFrame || (simulatorYok && k.tabKey.wasPressedThisFrame))) RolSec(Diger(AktifRol));
            if (k.f2Key.wasPressedThisFrame || (simulatorYok && k.rKey.wasPressedThisFrame)) Sifirla();
            if (Keyboard.current.f3Key.wasPressedThisFrame) KoltugaHizala();
            if (Keyboard.current.f4Key.wasPressedThisFrame && Baglanti(AktifRol).vrDireksiyon != null)
                Baglanti(AktifRol).vrDireksiyon.TestCevir(AktifRol == Rol.KamyonSoforu ? 90f : 20f);
        }

        AracBaglantisi Baglanti(Rol r) => r == Rol.KamyonSoforu ? kamyon : bisiklet;
        static Rol Diger(Rol r) => r == Rol.KamyonSoforu ? Rol.Bisikletli : Rol.KamyonSoforu;
    }
}
