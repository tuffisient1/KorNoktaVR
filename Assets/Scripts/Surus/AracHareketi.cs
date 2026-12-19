using UnityEngine;

namespace KorNokta.Surus
{
    /// <summary>
    /// Kamyon ve bisikletin ortak sürüş fiziği.
    /// Kinematik "bisiklet modeli": arka dingil etrafında, ön tekerlek açısına göre döner.
    /// Gerçek fizik motoru kullanılmaz; VR'da ani sarsıntı ve mide bulantısını önlemek için hareket yumuşak ve öngörülebilirdir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class AracHareketi : MonoBehaviour
    {
        [Header("Girdi")]
        [Tooltip("IAracGirdisi uygulayan bileşen (OyuncuGirdisi, OtomatikSurus ...)")]
        [SerializeField] MonoBehaviour girdiKaynagi;

        [Header("Hız")]
        public float maxHizKmh = 50f;
        [Tooltip("Tam gazda ivme (m/s²)")] public float ivme = 2.5f;
        [Tooltip("Tam frende yavaşlama (m/s²)")] public float frenIvme = 6f;
        [Tooltip("Gaz bırakılınca yavaşlama (m/s²)")] public float suruklenme = 0.5f;

        [Header("Direksiyon")]
        [Tooltip("Ön tekerleğin en fazla dönme açısı (derece)")] public float maxTekerAcisi = 35f;
        [Tooltip("Ön ve arka dingil arası (m)")] public float dingilMesafesi = 5f;
        [Tooltip("Arka dingilin aracın merkezine göre yerel Z konumu")] public float arkaDingilZ = -2f;
        [Tooltip("Klavyede direksiyonun dönme hızı (birim/sn)")] public float direksiyonHizi = 2f;
        [Tooltip("Hız arttıkça direksiyon hassasiyetini azalt (0 = kapalı)")][Range(0, 1)] public float hizdaDireksiyonAzalmasi = 0.4f;

        [Header("Engel ve geri vites")]
        [Tooltip("Bina, ağaç, direk gibi çarpışma kutusu olan engellerde dur")] public bool engelKontrolu = true;
        [Tooltip("Durmuşken fren basılı tutulunca geri gidebilsin (RolYoneticisi oyuncunun aracında açar)")] public bool geriVites;
        public float geriMaxHizKmh = 6f;

        /// <summary>Engele çarpınca (çarpılan nesne, çarpma hızı m/s).</summary>
        public event System.Action<Collider, float> EngeleCarpti;
        /// <summary>
        /// Başka bir araca (kamyon ↔ bisiklet) çarpınca: (çarpılan araç, çarpma hızı m/s).
        /// Kaza algılama / replay (Öğrenci 3) bu olayı dinleyebilir. Araçlar birbirinin içinden geçmez, durur.
        /// </summary>
        public event System.Action<AracHareketi, float> AracaCarpti;
        public static event System.Action<AracHareketi, AracHareketi, float> HerhangiBirAracCarpismasi;   // (çarpan, çarpılan, hız)
        float geriBekleme, sonCarpmaZamani = -10f;

        // --- dışarıya açık durum (puanlama, replay, UI için) ---
        public float Hiz { get; private set; }                 // m/s (geri giderken eksi)
        public float HizKmh => Hiz * 3.6f;
        public float DireksiyonDegeri { get; private set; }    // -1..1 (yumuşatılmış)
        public float TekerAcisi { get; private set; }          // derece
        public float GazDegeri { get; private set; }
        public float FrenDegeri { get; private set; }
        public float KatEdilenYol { get; private set; }        // m
        public bool Duruyor => Mathf.Abs(Hiz) < 0.05f;
        public bool GeriGidiyor => Hiz < -0.05f;

        public IAracGirdisi Girdi => girdiKaynagi as IAracGirdisi;
        public MonoBehaviour GirdiKaynagi => girdiKaynagi;

        Rigidbody rb;
        Vector3 baslangicKonum;
        Quaternion baslangicDonus;
        Vector3 aktifBaslangicKonum;
        Quaternion aktifBaslangicDonus;
        bool baslangicKaydedildi;

        public void GirdiAyarla(MonoBehaviour kaynak)
        {
            if (kaynak != null && !(kaynak is IAracGirdisi))
            {
                Debug.LogError($"{kaynak.name}: IAracGirdisi uygulamıyor", this);
                return;
            }
            girdiKaynagi = kaynak;
        }

        void BaslangiciKaydet()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            baslangicKonum = transform.position;
            baslangicDonus = transform.rotation;
            aktifBaslangicKonum = baslangicKonum;
            aktifBaslangicDonus = baslangicDonus;
            baslangicKaydedildi = true;
        }

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (!baslangicKaydedildi) BaslangiciKaydet();
        }

        /// <summary>Senaryoya özel başlangıç konumunu atar ve aracı oraya sıfırlar.</summary>
        public void OzelBaslangicAyarla(Vector3 konum, Quaternion donus)
        {
            if (!baslangicKaydedildi) BaslangiciKaydet();
            aktifBaslangicKonum = konum;
            aktifBaslangicDonus = donus;
            Sifirla();
        }

        /// <summary>Senaryo özel konumunu kaldırıp sahnedeki orijinal başlangıç noktasına döndürür.</summary>
        public void VarsayilanBaslangicaDon()
        {
            if (!baslangicKaydedildi) BaslangiciKaydet();
            aktifBaslangicKonum = baslangicKonum;
            aktifBaslangicDonus = baslangicDonus;
            Sifirla();
        }

        /// <summary>Aracı aktif başlangıç konumuna (senaryo özel noktası veya sahne başı) döndürür ve durdurur.</summary>
        public virtual void Sifirla()
        {
            if (!baslangicKaydedildi) BaslangiciKaydet();
            Hiz = 0; DireksiyonDegeri = 0; TekerAcisi = 0; KatEdilenYol = 0;
            geriBekleme = 0f; sonCarpmaZamani = -10f;
            if (rb != null)
            {
                rb.position = aktifBaslangicKonum;
                rb.rotation = aktifBaslangicDonus;
            }
            transform.SetPositionAndRotation(aktifBaslangicKonum, aktifBaslangicDonus);
            Physics.SyncTransforms();
            GorselGuncelle(0f);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            var g = Girdi;
            float hedefDireksiyon = 0, gaz = 0, fren = 0;
            bool anlik = false;
            if (g != null)
            {
                hedefDireksiyon = Mathf.Clamp(g.Direksiyon, -1f, 1f);
                gaz = Mathf.Clamp01(g.Gaz);
                fren = Mathf.Clamp01(g.Fren);
                anlik = g.AnlikDireksiyon;
            }
            GazDegeri = gaz; FrenDegeri = fren;

            // direksiyon
            DireksiyonDegeri = anlik ? hedefDireksiyon
                                     : Mathf.MoveTowards(DireksiyonDegeri, hedefDireksiyon, direksiyonHizi * dt);
            float maxHiz = maxHizKmh / 3.6f;
            float hizOrani = Mathf.Clamp01(Mathf.Abs(Hiz) / Mathf.Max(maxHiz, 0.01f));
            float etkinMaxAci = maxTekerAcisi * (anlik ? 1f : 1f - hizdaDireksiyonAzalmasi * hizOrani);
            TekerAcisi = DireksiyonDegeri * etkinMaxAci;

            // geri vites: durmuşken freni basılı tutunca yavaşça geri gider (engelden kurtulmak için)
            if (geriVites && fren > 0.5f && gaz < 0.05f && Hiz <= 0.01f) geriBekleme += dt;
            else if (Hiz >= 0f) geriBekleme = 0f;
            bool geride = Hiz < -0.01f || geriBekleme > 0.6f;

            float a;
            if (geride)
            {
                a = -fren * ivme * 0.6f + gaz * frenIvme;          // fren geri götürür, gaz durdurur
                if (fren < 0.05f && gaz < 0.05f) a = suruklenme;   // bırakınca durur
                Hiz = Mathf.Clamp(Hiz + a * dt, -geriMaxHizKmh / 3.6f, 0f);
            }
            else
            {
                // maksimuma yaklaştıkça ivme azalır (yumuşak hızlanma)
                a = gaz * ivme * (1f - hizOrani * hizOrani);
                a -= fren * frenIvme;
                if (gaz < 0.05f) a -= suruklenme;
                Hiz = Mathf.Clamp(Hiz + a * dt, 0f, maxHiz);
            }

            // arka dingil etrafında dönüş
            float yol = Hiz * dt;
            Vector3 ileri = rb.rotation * Vector3.forward;
            Vector3 arkaDingil = rb.position + ileri * arkaDingilZ;
            float donus = yol / Mathf.Max(dingilMesafesi, 0.1f) * Mathf.Tan(TekerAcisi * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            Quaternion yeniDonus = rb.rotation * Quaternion.Euler(0f, donus, 0f);
            Vector3 yeniIleri = yeniDonus * Vector3.forward;
            arkaDingil += (ileri + yeniIleri).normalized * yol;
            Vector3 yeniKonum = arkaDingil - yeniIleri * arkaDingilZ;

            // engel kontrolü: gövde, gideceği yöne süpürülür; bina/ağaç/direğe çarparsa durur.
            // Diğer araçla çarpışma burada engellenmez (kaza algılama ve replay Öğrenci 3'ün sistemi).
            if (engelKontrolu && Mathf.Abs(yol) > 1e-5f)
            {
                Vector3 hareket = yeniKonum - rb.position;
                float mesafe = hareket.magnitude;
                if (mesafe > 1e-5f && GovdeSupur(hareket / mesafe, mesafe + 0.05f, out var carpma))
                {
                    bool zemin = carpma.normal.y > 0.7f;
                    var digerRb = carpma.collider.attachedRigidbody;
                    bool baskaArac = digerRb != null && digerRb.GetComponent<AracHareketi>() != null;
                    if (!zemin && baskaArac)
                    {
                        // araç-araç: içinden geçme, dur ve kazayı bildir
                        float carpmaHizi = Mathf.Abs(Hiz);
                        Hiz = 0f; geriBekleme = 0f;
                        if (Time.time - sonCarpmaZamani > 1f)
                        {
                            sonCarpmaZamani = Time.time;
                            var diger = digerRb.GetComponent<AracHareketi>();
                            Debug.Log($"[KorNokta] {name} araca carpti: {diger.name} hiz {carpmaHizi * 3.6f:0} km/s", this);
                            AracaCarpti?.Invoke(diger, carpmaHizi);
                            HerhangiBirAracCarpismasi?.Invoke(this, diger, carpmaHizi);
                            if (RolYoneticisi.Ornek != null && (RolYoneticisi.Ornek.OyuncuAraci == this || RolYoneticisi.Ornek.OyuncuAraci == diger))
                                Titresim.Hepsine(1f, 0.4f);
                        }
                        GorselGuncelle(0f);
                        return;
                    }
                    if (!zemin && !baskaArac)
                    {
                        float carpmaHizi = Mathf.Abs(Hiz);
                        Hiz = 0f; geriBekleme = 0f;
                        if (Time.time - sonCarpmaZamani > 1f)
                        {
                            sonCarpmaZamani = Time.time;
                            Debug.Log($"[KorNokta] {name} engele carpti: {carpma.collider.name} ({(carpma.collider.transform.parent != null ? carpma.collider.transform.parent.name : "-")}) mesafe {carpma.distance:0.00} normal {carpma.normal}", carpma.collider);
                            EngeleCarpti?.Invoke(carpma.collider, carpmaHizi);
                            if (RolYoneticisi.Ornek != null && RolYoneticisi.Ornek.OyuncuAraci == this)
                                Titresim.Hepsine(Mathf.Lerp(0.4f, 1f, carpmaHizi / 8f), 0.3f);
                        }
                        GorselGuncelle(0f);
                        return;
                    }
                }
            }

            KatEdilenYol += Mathf.Abs(yol);
            rb.MovePosition(yeniKonum);
            rb.MoveRotation(yeniDonus);
            GorselGuncelle(yol);
        }

        // Yalnızca gövde kutusu (kökteki BoxCollider) süpürülür. Rigidbody.SweepTest tüm alt çarpışma
        // kutularını (kör nokta hacmi, direksiyon tutma kutusu ...) da süpürdüğü için yanlış çarpma veriyordu.
        BoxCollider govdeKutusu;
        readonly RaycastHit[] carpmalar = new RaycastHit[16];

        bool GovdeSupur(Vector3 yon, float mesafe, out RaycastHit enYakin)
        {
            enYakin = default;
            if (govdeKutusu == null) govdeKutusu = GetComponent<BoxCollider>();
            if (govdeKutusu == null) return rb.SweepTest(yon, out enYakin, mesafe, QueryTriggerInteraction.Ignore);

            Vector3 merkez = rb.position + rb.rotation * govdeKutusu.center;
            Vector3 yari = Vector3.Scale(govdeKutusu.size, transform.lossyScale) * 0.5f;
            int n = Physics.BoxCastNonAlloc(merkez, yari, yon, carpmalar, rb.rotation, mesafe, ~0, QueryTriggerInteraction.Ignore);
            bool bulundu = false;
            float enKisa = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = carpmalar[i];
                if (h.collider.attachedRigidbody == rb) continue;       // kendi parçaları
                if (h.distance <= 0f) continue;                         // başlangıçta zaten temas (geri çekilebilsin)
                if (h.distance < enKisa) { enKisa = h.distance; enYakin = h; bulundu = true; }
            }
            return bulundu;
        }

        /// <summary>Tekerlek, direksiyon, pedal gibi görsel parçaları günceller.</summary>
        protected abstract void GorselGuncelle(float bukareYol);
    }
}