using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KorNokta.Surus
{
    public enum SinyalYonu { Yok, Sol, Sag }

    /// <summary>
    /// Dönüş sinyali (sinyal kolu).
    /// VR: sol kontrolcünün analog çubuğu sola/sağa itilince o yön açılır; aynı yöne tekrar itilince kapanır.
    /// Klavye (gözlüksüz test): Q = sol, E = sağ.
    /// Gerçek araçtaki gibi dönüş tamamlanıp direksiyon düzelince kendiliğinden kapanır.
    /// Puanlama (Öğrenci 4): AktifYon, SonAcilmaZamani ve YonDegisti olayını kullanabilir.
    /// </summary>
    public class SinyalSistemi : MonoBehaviour
    {
        public AracHareketi arac;
        [Tooltip("Sinyal yanınca yanan lambalar")] public Renderer[] solLambalar;
        public Renderer[] sagLambalar;
        public Material sonukMateryal;
        public Material yanikMateryal;
        public AudioSource ses;
        [Tooltip("Yanıp sönme sıklığı (Hz)")] public float siklik = 1.5f;
        [Tooltip("Bu kadar derece döndükten sonra direksiyon düzelince sinyal kapanır")] public float otomatikKapanmaAcisi = 50f;
        public bool oyuncuKontrolu = true;

        public SinyalYonu AktifYon { get; private set; }
        public float SonAcilmaZamani { get; private set; } = -1f;
        public bool Yaniyor { get; private set; }
        public event Action<SinyalYonu> YonDegisti;

        InputAction cubukAksiyonu;
        bool cubukSerbest = true;
        float baslangicYonu, zaman;
        AudioClip tik, tak;

        void OnEnable()
        {
            cubukAksiyonu = new InputAction("Sinyal", InputActionType.Value, "<XRController>{LeftHand}/thumbstick");
            cubukAksiyonu.AddBinding("<XRController>{LeftHand}/primary2DAxis");
            cubukAksiyonu.Enable();
        }

        void OnDisable()
        {
            cubukAksiyonu?.Disable();
            cubukAksiyonu?.Dispose();
        }

        void Awake()
        {
            tik = Tik("SinyalTik", 2400f);
            tak = Tik("SinyalTak", 1700f);
            Lambalar(false, false);
        }

        public void Ac(SinyalYonu yon)
        {
            if (yon == AktifYon) return;
            AktifYon = yon;
            zaman = 0f;
            if (yon != SinyalYonu.Yok)
            {
                SonAcilmaZamani = Time.time;
                baslangicYonu = arac != null ? arac.transform.eulerAngles.y : 0f;
            }
            YonDegisti?.Invoke(yon);
        }

        /// <summary>Aynı yöne tekrar basılınca kapatır.</summary>
        public void Degistir(SinyalYonu yon) => Ac(AktifYon == yon ? SinyalYonu.Yok : yon);

        void Update()
        {
            if (oyuncuKontrolu) GirdiOku();

            // dönüş bitince otomatik kapanma
            if (AktifYon != SinyalYonu.Yok && arac != null)
            {
                float donulen = Mathf.Abs(Mathf.DeltaAngle(baslangicYonu, arac.transform.eulerAngles.y));
                if (donulen > otomatikKapanmaAcisi && Mathf.Abs(arac.DireksiyonDegeri) < 0.15f) Ac(SinyalYonu.Yok);
            }

            // yanıp sönme
            bool oncekiYaniyor = Yaniyor;
            if (AktifYon == SinyalYonu.Yok) Yaniyor = false;
            else
            {
                zaman += Time.deltaTime;
                Yaniyor = Mathf.Repeat(zaman * siklik, 1f) < 0.5f;
            }
            if (Yaniyor != oncekiYaniyor)
            {
                Lambalar(Yaniyor && AktifYon == SinyalYonu.Sol, Yaniyor && AktifYon == SinyalYonu.Sag);
                if (ses != null && AktifYon != SinyalYonu.Yok) ses.PlayOneShot(Yaniyor ? tik : tak, 0.6f);
            }
        }

        void GirdiOku()
        {
            Vector2 c = cubukAksiyonu != null ? cubukAksiyonu.ReadValue<Vector2>() : Vector2.zero;
            if (cubukSerbest && Mathf.Abs(c.x) > 0.7f && Mathf.Abs(c.x) > Mathf.Abs(c.y))
            {
                Degistir(c.x < 0 ? SinyalYonu.Sol : SinyalYonu.Sag);
                cubukSerbest = false;
            }
            else if (c.magnitude < 0.3f) cubukSerbest = true;

            var k = Keyboard.current;
            if (k != null && !KlavyeGirdisi.SimulatorAcik)
            {
                if (k.qKey.wasPressedThisFrame) Degistir(SinyalYonu.Sol);
                if (k.eKey.wasPressedThisFrame) Degistir(SinyalYonu.Sag);
            }
        }

        void Lambalar(bool sol, bool sag)
        {
            foreach (var r in solLambalar) if (r != null) r.sharedMaterial = sol ? yanikMateryal : sonukMateryal;
            foreach (var r in sagLambalar) if (r != null) r.sharedMaterial = sag ? yanikMateryal : sonukMateryal;
        }

        // kısa "tık" sesi (ses dosyası gerektirmez)
        static AudioClip Tik(string ad, float frekans)
        {
            const int hz = 44100;
            int n = hz / 40;
            var veri = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / hz;
                veri[i] = Mathf.Sin(2f * Mathf.PI * frekans * t) * Mathf.Exp(-t * 180f);
            }
            var c = AudioClip.Create(ad, n, 1, hz, false);
            c.SetData(veri, 0);
            return c;
        }
    }
}
