using UnityEngine;
using KorNokta.Surus;
using KorNokta.Gorev;

namespace KorNokta.UI
{
    /// <summary>
    /// Seçilen senaryoya göre ilgili sahne gruplarını, atmosferi, skybox'ı,
    /// araç fiziğini, yapay zeka sürüş rotalarını, farları, Dooring ve Daralma mekaniğini yönetir.
    /// Çıkışta tüm değerleri orijinal hâline döndürür.
    /// </summary>
    public class SenaryoYoneticisi : MonoBehaviour
    {
        [Header("Sistem Referansları")]
        public RolYoneticisi rolYoneticisi;
        public BehaviorScoreManager scoreManager;
        public AracHareketi kamyonArac;
        public AracHareketi bisikletArac;
        public OtomatikSurus kamyonOtomatikSurus;
        public OtomatikSurus bisikletOtomatikSurus;

        [Header("Senaryo Sahne Grupları")]
        public GameObject grupSagaDonus;
        public GameObject grupDooring;
        public GameObject grupYagmurluHava;
        public GameObject grupDaralma;

        [Header("Dooring Ayarları")]
        [Tooltip("Dooring senaryosunda gizlenecek kamyon objesi (boş bırakılırsa kamyonArac objesi kullanılır)")]
        public GameObject kamyonSistemiObjesi;
        [Tooltip("Dooring senaryosunda bisikletin başlayacağı özel nokta (boş bırakılırsa normal yerinden başlar)")]
        public Transform dooringBisikletBaslangic;
        [Tooltip("Opsiyonel: boş bırakılırsa Grup_Dooring içindeki KapiAcilmaTetikleyici otomatik bulunur")]
        public KapiAcilmaTetikleyici dooringKapisi;

        [Header("Daralma Ayarları")]
        [Tooltip("Daralma senaryosunda kamyonun başlayacağı özel nokta (Baslangic_Kamyon)")]
        public Transform daralmaKamyonBaslangic;
        [Tooltip("Daralma senaryosunda bisikletin başlayacağı özel nokta (Baslangic_Bisiklet)")]
        public Transform daralmaBisikletBaslangic;
        [Tooltip("Kullanıcı bisikletliyken yapay zeka kamyonun takip edeceği rota (çocuk objeleri sırayla noktadır)")]
        public Transform daralmaKamyonRotasi;
        [Tooltip("Kullanıcı kamyon şoförüyken yapay zeka bisikletlinin takip edeceği rota (çocuk objeleri sırayla noktadır)")]
        public Transform daralmaBisikletRotasi;
        [Tooltip("0 veya eksi bırakılırsa OtomatikSurus üzerindeki varsayılan ileri bakış korunur")]
        public float daralmaKamyonIleriBakis = 6f;
        [Tooltip("Şerit değişiminde virajı kesmemesi için bisiklette daha kısa ileri bakış önerilir (ör. 3.5)")]
        public float daralmaBisikletIleriBakis = 3.5f;
        [Tooltip("0 veya eksi bırakılırsa varsayılan hedef hız kullanılır")]
        public float daralmaKamyonHedefHiz = 25f;
        [Tooltip("0 veya eksi bırakılırsa varsayılan hedef hız kullanılır")]
        public float daralmaBisikletHedefHiz = 16f;

        [Header("Yağmurlu Hava - Görsel & Ses")]
        public Light anaGunesIsigi;
        [Tooltip("Oyuncu kamerasını yatayda takip edecek yağmur ParticleSystem objesi")]
        public Transform yagmurTakipObjesi;
        public float yagmurYuksekligi = 7f;
        public AudioSource yagmurSesi;
        [Tooltip("Yağmurda otomatik açılacak far grupları (kamyon / bisiklet Spot Light objeleri)")]
        public GameObject[] yagmurFarlari;

        [Header("Yağmurlu Hava - Gökyüzü")]
        [Tooltip("Güneşi kapalı (Sun: None) koyu gri skybox materyali")]
        public Material yagmurSkybox;

        [Header("Yağmurlu Hava - Işık ve Sis")]
        [Range(0.05f, 1f)] public float yagmurIsikCarpani = 0.25f;
        public Color yagmurIsikRengi = new Color(0.66f, 0.72f, 0.82f);
        [Range(0.1f, 1f)] public float yagmurAmbientCarpani = 0.45f;
        [Range(0.1f, 1f)] public float yagmurYansimaCarpani = 0.6f;
        public Color yagmurSisRengi = new Color(0.28f, 0.31f, 0.35f);
        [Tooltip("Kapalı yağışlı hava için 0.012 - 0.018 arası idealdir")]
        [Range(0.001f, 0.05f)] public float yagmurSisYogunlugu = 0.015f;

        [Header("Yağmurlu Hava - Fren ve Hız Ayarları")]
        [Range(0.2f, 1f)] public float frenIvmeCarpani = 0.55f;
        [Range(0.2f, 1f)] public float suruklenmeCarpani = 0.7f;
        [Range(0.3f, 1f)] public float otoHizCarpani = 0.7f;
        [Range(0.3f, 1f)] public float otoVirajHizCarpani = 0.8f;
        [Range(1f, 2.5f)] public float otoDurmaMesafesiCarpani = 1.4f;
        public float yagmurKamyonHizSiniri = 22f;
        public float yagmurBisikletHizSiniri = 15f;

        [Header("Gece Sürüşü")]
        [Tooltip("Gökyüzü parlaklığı (gündüz gökyüzüne göre)")]
        [Range(0.005f, 0.3f)] public float geceGokyuzuCarpani = 0.15f;
        public Color geceGokyuzuTonu = new Color(0.32f, 0.42f, 0.68f);
        [Tooltip("Ay ışığı (güneşin şiddetine göre)")]
        [Range(0f, 0.3f)] public float geceIsikCarpani = 0.05f;
        public Color geceIsikRengi = new Color(0.55f, 0.66f, 1f);
        public Color geceSisRengi = new Color(0.015f, 0.02f, 0.035f);
        [Range(0.001f, 0.05f)] public float geceSisYogunlugu = 0.007f;

        private SokakLambalari sokakLambalari;
        private Material geceSkybox;

        public SenaryoTuru AktifSenaryo { get; private set; } = SenaryoTuru.KamyonSagaDonus;
        public Rol AktifRol { get; private set; } = Rol.KamyonSoforu;
        public bool SenaryoAktif { get; private set; } = false;

        private bool aboneOldu = false;
        private bool orijinallerKaydedildi = false;
        private bool skyboxDegisti = false;
        private bool kamyonGizlendi = false;

        // Orijinal atmosfer
        private Material origSkybox;
        private float origIsikSiddeti;
        private Color origIsikRengi;
        private float origAmbientSiddeti;
        private float origYansimaSiddeti;
        private bool origSisAcik;
        private FogMode origSisModu;
        private Color origSisRengi;
        private float origSisYogunlugu;

        // Canlı Play modu ayar takibi
        private float sonIsikCarpani, sonAmbientCarpani, sonYansimaCarpani, sonSisYogunlugu;
        private Color sonIsikRengi, sonSisRengi;

        // Orijinal araç fiziği
        private float origKamyonFren, origKamyonSuruklenme;
        private float origBisikletFren, origBisikletSuruklenme;

        // Orijinal otomatik sürüş
        private float origKamyonOtoHiz, origKamyonOtoViraj, origKamyonOtoDurma;
        private float origBisikletOtoHiz, origBisikletOtoViraj, origBisikletOtoDurma;

        // Orijinal hız sınırları
        private float origKamyonHizSiniri, origBisikletHizSiniri;

        private void Awake()
        {
            OrijinalDegerleriKaydet();
            EfektleriTemizle(false, false, false, false, false);
            GruplariAyarla(null);
        }

        private void OnEnable()
        {
            AboneOl();
        }

        private void Start()
        {
            OrijinalDegerleriKaydet();
            AboneOl();
        }

        private void OnDisable()
        {
            if (aboneOldu && rolYoneticisi != null)
            {
                rolYoneticisi.SenaryoSifirlandi -= SenaryoObjeleriniSifirla;
                aboneOldu = false;
            }
        }

        private void LateUpdate()
        {
            if (!SenaryoAktif || AktifSenaryo != SenaryoTuru.YagmurluHava)
                return;

            if (yagmurTakipObjesi != null)
            {
                Transform takipHedefi = null;
                if (Camera.main != null)
                    takipHedefi = Camera.main.transform;
                else if (rolYoneticisi != null && rolYoneticisi.xrOrigin != null)
                    takipHedefi = rolYoneticisi.xrOrigin;

                if (takipHedefi != null)
                {
                    Vector3 p = takipHedefi.position;
                    yagmurTakipObjesi.position = new Vector3(p.x, p.y + yagmurYuksekligi, p.z);
                }
            }

            if (CanliAyarDegistiMi())
                YagmurGorselleriniUygula();
        }

        private void AboneOl()
        {
            if (aboneOldu) return;
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            if (rolYoneticisi != null)
            {
                rolYoneticisi.SenaryoSifirlandi += SenaryoObjeleriniSifirla;
                aboneOldu = true;
            }
        }

        private void ReferanslariTamamla()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;

            if (rolYoneticisi != null)
            {
                if (kamyonArac == null && rolYoneticisi.kamyon != null)
                    kamyonArac = rolYoneticisi.kamyon.arac;
                if (bisikletArac == null && rolYoneticisi.bisiklet != null)
                    bisikletArac = rolYoneticisi.bisiklet.arac;
            }

            if (kamyonSistemiObjesi == null && kamyonArac != null)
                kamyonSistemiObjesi = kamyonArac.gameObject;

            if (kamyonOtomatikSurus == null && kamyonArac != null)
                kamyonOtomatikSurus = kamyonArac.GetComponent<OtomatikSurus>();
            if (bisikletOtomatikSurus == null && bisikletArac != null)
                bisikletOtomatikSurus = bisikletArac.GetComponent<OtomatikSurus>();
        }

        private void OrijinalDegerleriKaydet()
        {
            ReferanslariTamamla();
            if (orijinallerKaydedildi) return;

            origSkybox = RenderSettings.skybox;

            if (anaGunesIsigi != null)
            {
                origIsikSiddeti = anaGunesIsigi.intensity;
                origIsikRengi = anaGunesIsigi.color;
            }

            origAmbientSiddeti = RenderSettings.ambientIntensity;
            origYansimaSiddeti = RenderSettings.reflectionIntensity;
            origSisAcik = RenderSettings.fog;
            origSisModu = RenderSettings.fogMode;
            origSisRengi = RenderSettings.fogColor;
            origSisYogunlugu = RenderSettings.fogDensity;

            if (kamyonArac != null)
            {
                origKamyonFren = kamyonArac.frenIvme;
                origKamyonSuruklenme = kamyonArac.suruklenme;
            }
            if (bisikletArac != null)
            {
                origBisikletFren = bisikletArac.frenIvme;
                origBisikletSuruklenme = bisikletArac.suruklenme;
            }

            if (kamyonOtomatikSurus != null)
            {
                origKamyonOtoHiz = kamyonOtomatikSurus.hedefHizKmh;
                origKamyonOtoViraj = kamyonOtomatikSurus.virajHizKmh;
                origKamyonOtoDurma = kamyonOtomatikSurus.durmaMesafesi;
            }
            if (bisikletOtomatikSurus != null)
            {
                origBisikletOtoHiz = bisikletOtomatikSurus.hedefHizKmh;
                origBisikletOtoViraj = bisikletOtomatikSurus.virajHizKmh;
                origBisikletOtoDurma = bisikletOtomatikSurus.durmaMesafesi;
            }

            if (scoreManager != null)
            {
                origKamyonHizSiniri = scoreManager.truckSpeedLimitKmh;
                origBisikletHizSiniri = scoreManager.cyclistSpeedLimitKmh;
            }

            orijinallerKaydedildi = true;
        }

        public void SenaryoyuUygula(SenaryoTuru senaryo, Rol rol)
        {
            OrijinalDegerleriKaydet();
            bool dooringMi = senaryo == SenaryoTuru.Dooring;
            bool daralmaMi = senaryo == SenaryoTuru.DaralmaSeritDegistirme;
            bool bisikletOzelKonum = (dooringMi && rol == Rol.Bisikletli && dooringBisikletBaslangic != null)
                || (daralmaMi && daralmaBisikletBaslangic != null);
            bool kamyonOzelKonum = daralmaMi && daralmaKamyonBaslangic != null;

            EfektleriTemizle(
                senaryo != SenaryoTuru.YagmurluHava,
                !dooringMi,
                !bisikletOzelKonum,
                !kamyonOzelKonum,
                !daralmaMi
            );

            AktifSenaryo = senaryo;
            AktifRol = rol;
            SenaryoAktif = true;

            switch (senaryo)
            {
                case SenaryoTuru.KamyonSagaDonus:
                    GruplariAyarla(grupSagaDonus);
                    break;
                case SenaryoTuru.Dooring:
                    GruplariAyarla(grupDooring);
                    DooringUygula(rol);
                    break;
                case SenaryoTuru.YagmurluHava:
                    GruplariAyarla(grupYagmurluHava);
                    YagmuruUygula();
                    break;
                case SenaryoTuru.Gece:
                    GruplariAyarla(grupSagaDonus);   // trafik akışı sağa dönüşle aynı
                    GeceUygula();
                    break;
                case SenaryoTuru.DaralmaSeritDegistirme:
                    GruplariAyarla(grupDaralma);
                    DaralmaUygula();
                    break;
            }

            Debug.Log($"[SENARYO] Uygulandı -> {senaryo} | Rol: {rol}");

            EgitimYonlendirmePaneli egitimPaneli = EgitimYonlendirmePaneli.Ornek != null
                ? EgitimYonlendirmePaneli.Ornek
                : FindFirstObjectByType<EgitimYonlendirmePaneli>();
            if (egitimPaneli != null)
                egitimPaneli.BaslangicMesajiGoster(senaryo.ToString());
        }

        public void VarsayilanaDon()
        {
            OrijinalDegerleriKaydet();
            SenaryoAktif = false;
            AktifSenaryo = SenaryoTuru.KamyonSagaDonus;
            EfektleriTemizle(true, true, true, true, true);
            GruplariAyarla(null);
            if (EgitimYonlendirmePaneli.Ornek != null)
                EgitimYonlendirmePaneli.Ornek.HemenGizle();
        }

        private void SenaryoObjeleriniSifirla()
        {
            if (!SenaryoAktif) return;

            if (AktifSenaryo == SenaryoTuru.Dooring)
            {
                DooringKapilariniSifirla();
                if (AktifRol == Rol.Bisikletli && kamyonSistemiObjesi != null && kamyonSistemiObjesi.activeSelf)
                {
                    kamyonSistemiObjesi.SetActive(false);
                    kamyonGizlendi = true;
                }
            }
        }

        private void DooringUygula(Rol rol)
        {
            DooringKapilariniSifirla();

            if (rol == Rol.Bisikletli)
            {
                if (kamyonSistemiObjesi != null && kamyonSistemiObjesi.activeSelf)
                {
                    kamyonSistemiObjesi.SetActive(false);
                    kamyonGizlendi = true;
                }

                if (dooringBisikletBaslangic != null && bisikletArac != null)
                {
                    bisikletArac.OzelBaslangicAyarla(dooringBisikletBaslangic.position, dooringBisikletBaslangic.rotation);
                }
            }
        }

        private void DaralmaUygula()
        {
            if (daralmaKamyonBaslangic != null && kamyonArac != null)
                kamyonArac.OzelBaslangicAyarla(daralmaKamyonBaslangic.position, daralmaKamyonBaslangic.rotation);

            if (daralmaBisikletBaslangic != null && bisikletArac != null)
                bisikletArac.OzelBaslangicAyarla(daralmaBisikletBaslangic.position, daralmaBisikletBaslangic.rotation);

            if (kamyonOtomatikSurus != null)
            {
                if (daralmaKamyonRotasi != null)
                    kamyonOtomatikSurus.RotaAyarla(daralmaKamyonRotasi, daralmaKamyonHedefHiz, -1f, daralmaKamyonIleriBakis, -1f);
                else
                    kamyonOtomatikSurus.VarsayilanRotayaDon();
            }

            if (bisikletOtomatikSurus != null)
            {
                if (daralmaBisikletRotasi != null)
                    bisikletOtomatikSurus.RotaAyarla(daralmaBisikletRotasi, daralmaBisikletHedefHiz, -1f, daralmaBisikletIleriBakis, -1f);
                else
                    bisikletOtomatikSurus.VarsayilanRotayaDon();
            }
        }

        private void DooringKapilariniSifirla()
        {
            if (dooringKapisi != null)
                dooringKapisi.Sifirla();

            if (grupDooring != null)
            {
                var kapilar = grupDooring.GetComponentsInChildren<KapiAcilmaTetikleyici>(true);
                for (int i = 0; i < kapilar.Length; i++)
                {
                    if (kapilar[i] != null && kapilar[i] != dooringKapisi)
                        kapilar[i].Sifirla();
                }
            }
        }

        private void GeceUygula()
        {
            if (origSkybox != null)
            {
                if (geceSkybox == null) geceSkybox = new Material(origSkybox) { name = "Gokyuzu_Gece" };
                if (geceSkybox.HasProperty("_Exposure")) geceSkybox.SetFloat("_Exposure", origSkybox.GetFloat("_Exposure") * geceGokyuzuCarpani);
                if (geceSkybox.HasProperty("_Tint")) geceSkybox.SetColor("_Tint", geceGokyuzuTonu);
                RenderSettings.skybox = geceSkybox;
                skyboxDegisti = true;
                DynamicGI.UpdateEnvironment();   // ortam ışığı ve yansımalar da kararsın
            }

            if (anaGunesIsigi != null)
            {
                anaGunesIsigi.intensity = origIsikSiddeti * geceIsikCarpani;
                anaGunesIsigi.color = geceIsikRengi;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = geceSisRengi;
            RenderSettings.fogDensity = geceSisYogunlugu;

            FarlariAyarla(true);
            if (sokakLambalari == null && !TryGetComponent(out sokakLambalari))
                sokakLambalari = gameObject.AddComponent<SokakLambalari>();
            sokakLambalari.Ayarla(true);
        }

        private void YagmuruUygula()
        {
            if (yagmurSkybox != null && RenderSettings.skybox != yagmurSkybox)
            {
                RenderSettings.skybox = yagmurSkybox;
                skyboxDegisti = true;
                DynamicGI.UpdateEnvironment();
            }

            YagmurGorselleriniUygula();
            FarlariAyarla(true);

            if (kamyonArac != null)
            {
                kamyonArac.frenIvme = origKamyonFren * frenIvmeCarpani;
                kamyonArac.suruklenme = origKamyonSuruklenme * suruklenmeCarpani;
            }
            if (bisikletArac != null)
            {
                bisikletArac.frenIvme = origBisikletFren * frenIvmeCarpani;
                bisikletArac.suruklenme = origBisikletSuruklenme * suruklenmeCarpani;
            }

            if (kamyonOtomatikSurus != null)
            {
                kamyonOtomatikSurus.hedefHizKmh = origKamyonOtoHiz * otoHizCarpani;
                kamyonOtomatikSurus.virajHizKmh = origKamyonOtoViraj * otoVirajHizCarpani;
                kamyonOtomatikSurus.durmaMesafesi = origKamyonOtoDurma * otoDurmaMesafesiCarpani;
            }
            if (bisikletOtomatikSurus != null)
            {
                bisikletOtomatikSurus.hedefHizKmh = origBisikletOtoHiz * otoHizCarpani;
                bisikletOtomatikSurus.virajHizKmh = origBisikletOtoViraj * otoVirajHizCarpani;
                bisikletOtomatikSurus.durmaMesafesi = origBisikletOtoDurma * otoDurmaMesafesiCarpani;
            }

            if (scoreManager != null)
            {
                scoreManager.truckSpeedLimitKmh = yagmurKamyonHizSiniri;
                scoreManager.cyclistSpeedLimitKmh = yagmurBisikletHizSiniri;
            }

            if (yagmurSesi != null && yagmurSesi.clip != null && yagmurSesi.gameObject.activeInHierarchy)
            {
                if (!yagmurSesi.isPlaying) yagmurSesi.Play();
            }
        }

        private void YagmurGorselleriniUygula()
        {
            if (anaGunesIsigi != null)
            {
                anaGunesIsigi.intensity = origIsikSiddeti * yagmurIsikCarpani;
                anaGunesIsigi.color = yagmurIsikRengi;
            }

            RenderSettings.ambientIntensity = origAmbientSiddeti * yagmurAmbientCarpani;
            RenderSettings.reflectionIntensity = origYansimaSiddeti * yagmurYansimaCarpani;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = yagmurSisRengi;
            RenderSettings.fogDensity = yagmurSisYogunlugu;

            sonIsikCarpani = yagmurIsikCarpani;
            sonAmbientCarpani = yagmurAmbientCarpani;
            sonYansimaCarpani = yagmurYansimaCarpani;
            sonSisYogunlugu = yagmurSisYogunlugu;
            sonIsikRengi = yagmurIsikRengi;
            sonSisRengi = yagmurSisRengi;
        }

        private bool CanliAyarDegistiMi()
        {
            return !Mathf.Approximately(sonIsikCarpani, yagmurIsikCarpani)
                || !Mathf.Approximately(sonAmbientCarpani, yagmurAmbientCarpani)
                || !Mathf.Approximately(sonYansimaCarpani, yagmurYansimaCarpani)
                || !Mathf.Approximately(sonSisYogunlugu, yagmurSisYogunlugu)
                || sonIsikRengi != yagmurIsikRengi
                || sonSisRengi != yagmurSisRengi;
        }

        private void EfektleriTemizle(
            bool skyboxuSifirla = true,
            bool kamyonuGeriAc = true,
            bool bisikletKonumSifirla = true,
            bool kamyonKonumSifirla = true,
            bool rotalariSifirla = true)
        {
            if (yagmurSesi != null && yagmurSesi.isPlaying)
                yagmurSesi.Stop();

            FarlariAyarla(false);
            if (sokakLambalari != null) sokakLambalari.Ayarla(false);
            DooringKapilariniSifirla();

            if (kamyonuGeriAc && kamyonGizlendi && kamyonSistemiObjesi != null)
            {
                kamyonSistemiObjesi.SetActive(true);
                kamyonGizlendi = false;
            }

            if (bisikletKonumSifirla && bisikletArac != null)
                bisikletArac.VarsayilanBaslangicaDon();

            if (kamyonKonumSifirla && kamyonArac != null)
                kamyonArac.VarsayilanBaslangicaDon();

            if (rotalariSifirla)
            {
                if (kamyonOtomatikSurus != null) kamyonOtomatikSurus.VarsayilanRotayaDon();
                if (bisikletOtomatikSurus != null) bisikletOtomatikSurus.VarsayilanRotayaDon();
            }

            if (!orijinallerKaydedildi) return;

            if (skyboxuSifirla && skyboxDegisti && origSkybox != null)
            {
                RenderSettings.skybox = origSkybox;
                skyboxDegisti = false;
                DynamicGI.UpdateEnvironment();
            }

            if (anaGunesIsigi != null)
            {
                anaGunesIsigi.intensity = origIsikSiddeti;
                anaGunesIsigi.color = origIsikRengi;
            }
            RenderSettings.ambientIntensity = origAmbientSiddeti;
            RenderSettings.reflectionIntensity = origYansimaSiddeti;
            RenderSettings.fog = origSisAcik;
            RenderSettings.fogMode = origSisModu;
            RenderSettings.fogColor = origSisRengi;
            RenderSettings.fogDensity = origSisYogunlugu;

            if (kamyonArac != null)
            {
                kamyonArac.frenIvme = origKamyonFren;
                kamyonArac.suruklenme = origKamyonSuruklenme;
            }
            if (bisikletArac != null)
            {
                bisikletArac.frenIvme = origBisikletFren;
                bisikletArac.suruklenme = origBisikletSuruklenme;
            }

            if (kamyonOtomatikSurus != null)
            {
                kamyonOtomatikSurus.hedefHizKmh = origKamyonOtoHiz;
                kamyonOtomatikSurus.virajHizKmh = origKamyonOtoViraj;
                kamyonOtomatikSurus.durmaMesafesi = origKamyonOtoDurma;
            }
            if (bisikletOtomatikSurus != null)
            {
                bisikletOtomatikSurus.hedefHizKmh = origBisikletOtoHiz;
                bisikletOtomatikSurus.virajHizKmh = origBisikletOtoViraj;
                bisikletOtomatikSurus.durmaMesafesi = origBisikletOtoDurma;
            }

            if (scoreManager != null)
            {
                scoreManager.truckSpeedLimitKmh = origKamyonHizSiniri;
                scoreManager.cyclistSpeedLimitKmh = origBisikletHizSiniri;
            }
        }

        private void FarlariAyarla(bool acik)
        {
            if (yagmurFarlari == null) return;
            for (int i = 0; i < yagmurFarlari.Length; i++)
            {
                if (yagmurFarlari[i] != null)
                    yagmurFarlari[i].SetActive(acik);
            }
        }

        private void GruplariAyarla(GameObject aktifGrup)
        {
            if (grupSagaDonus != null) grupSagaDonus.SetActive(grupSagaDonus == aktifGrup);
            if (grupDooring != null) grupDooring.SetActive(grupDooring == aktifGrup);
            if (grupYagmurluHava != null) grupYagmurluHava.SetActive(grupYagmurluHava == aktifGrup);
            if (grupDaralma != null) grupDaralma.SetActive(grupDaralma == aktifGrup);
        }

        private void OnDrawGizmos()
        {
            RotaCiz(daralmaKamyonRotasi, Color.cyan);
            RotaCiz(daralmaBisikletRotasi, Color.green);
        }

        private void RotaCiz(Transform rota, Color renk)
        {
            if (rota == null) return;
            Gizmos.color = renk;
            for (int i = 0; i < rota.childCount; i++)
            {
                Gizmos.DrawSphere(rota.GetChild(i).position, 0.35f);
                if (i > 0) Gizmos.DrawLine(rota.GetChild(i - 1).position, rota.GetChild(i).position);
            }
        }
    }
}