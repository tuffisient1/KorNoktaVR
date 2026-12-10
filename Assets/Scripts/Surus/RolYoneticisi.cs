using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Surus
{
    public enum Rol { KamyonSoforu, Bisikletli }

    /// <summary>
    /// Kullanıcının hangi aracı sürdüğünü yönetir: VR kamerasını (XR Origin) o aracın koltuğuna taşır,
    /// o araca oyuncu girdisini, diğerine otomatik sürüşü verir.
    /// Menü (Öğrenci 4) bu sınıfı çağırır:  RolYoneticisi.Ornek.RolSec(Rol.Bisikletli);
    /// Test tuşları: Tab = rol değiştir, R = başa al.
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

        public Rol AktifRol { get; private set; }
        public AracHareketi OyuncuAraci => Baglanti(AktifRol).arac;
        public AracHareketi DigerArac => Baglanti(Diger(AktifRol)).arac;

        /// <summary>Rol değişince (menü, puanlama, replay dinleyebilir).</summary>
        public event Action<Rol> RolDegisti;
        /// <summary>Araçlar başa alınınca.</summary>
        public event Action SenaryoSifirlandi;

        bool digerBasladi;

        void Awake() => Ornek = this;
        void OnDestroy() { if (Ornek == this) Ornek = null; }
        void Start() => RolSec(baslangicRolu);

        public void RolSec(Rol rol)
        {
            AktifRol = rol;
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
            if (oyuncu.vrDireksiyon != null) oyuncu.vrDireksiyon.enabled = true;
            if (diger.vrDireksiyon != null) diger.vrDireksiyon.enabled = false;

            Sifirla();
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
            var d = Baglanti(Diger(AktifRol));
            if (d.otomatik != null) d.otomatik.Baslat();
            digerBasladi = true;
        }

        void Update()
        {
            if (!digerBasladi && OyuncuAraci != null && OyuncuAraci.HizKmh > 2f) DigeriBaslat();

            if (!testTuslari || Keyboard.current == null) return;
            if (Keyboard.current.tabKey.wasPressedThisFrame) RolSec(Diger(AktifRol));
            if (Keyboard.current.rKey.wasPressedThisFrame) Sifirla();
        }

        AracBaglantisi Baglanti(Rol r) => r == Rol.KamyonSoforu ? kamyon : bisiklet;
        static Rol Diger(Rol r) => r == Rol.KamyonSoforu ? Rol.Bisikletli : Rol.KamyonSoforu;
    }
}
