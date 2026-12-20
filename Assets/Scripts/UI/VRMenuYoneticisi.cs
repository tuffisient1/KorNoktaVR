using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.XR.CoreUtils;
using KorNokta.Surus;
using KorNokta.AynaReplay;
using KorNokta.Gorev;

namespace KorNokta.UI
{
    public enum OyunModu { Tutorial, Egitim, Sinav }
    public enum SenaryoTuru { KamyonSagaDonus, Dooring, YagmurluHava, DaralmaSeritDegistirme, Gece }

    public class VRMenuYoneticisi : MonoBehaviour
    {
        [Header("Sistem Referansları")]
        public RolYoneticisi rolYoneticisi;
        public ScenarioStateManager scenarioManager;
        public BehaviorScoreManager scoreManager;
        public TutorialYoneticisi tutorialYoneticisi;
        public SenaryoYoneticisi senaryoYoneticisi;

        [Header("VR Menü Konumu")]
        [Tooltip("Oyuncunun menüdeyken duracağı sabit nokta (boş GameObject)")]
        public Transform menuDurmaNoktasi;

        [Header("UI Panelleri (World-Space Canvas İçinde)")]
        public GameObject panelModSecimi;      // Tutorial / Eğitim / Sınav
        public GameObject panelRolSecimi;      // Kamyon / Bisikletli
        public GameObject panelSenaryoSecimi;  // Role göre senaryo seçimi
        public GameObject panelPuanKarti;      // Senaryo Sonu Karnesi

        [Header("Senaryo Seçim Paneli Öğeleri")]
        public TMP_Text txtSenaryoBaslik;
        public TMP_Text txtSenaryoAciklama;
        public GameObject btnDooring;

        [Header("Puan Kartı Metinleri")]
        public TMP_Text txtBaslik;
        public TMP_Text txtPuan;
        public TMP_Text txtDurum;
        public TMP_Text txtDetay;
        public GameObject btnDigerRoldenDene; // Opsiyonel

        [Header("Seçilen Ayarlar (Salt Okunur)")]
        public OyunModu seciliMod = OyunModu.Egitim;
        public SenaryoTuru seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
        public Rol seciliRol = Rol.KamyonSoforu;

        /// <summary>Sürüş sürüyor mu (menü ve puan kartında false).</summary>
        public bool OyunAktif { get; private set; }
        [HideInInspector] public GorevYoneticisi gorevYoneticisi;
        [HideInInspector] public DuraklatmaMenusu duraklatmaMenusu;
        private KarneGeriBildirimi geriBildirim;

        private CrashInfo sonKaza;

        private void OnEnable()
        {
            CrashReplayManager.OnReplayFinished += ReplayBitti;
        }

        private void OnDisable()
        {
            CrashReplayManager.OnReplayFinished -= ReplayBitti;
        }

        private void ReplayBitti(CrashInfo info)
        {
            if (seciliMod == OyunModu.Tutorial) return;
            if (panelPuanKarti != null && panelPuanKarti.activeSelf) return;
            sonKaza = info;
            Debug.Log("[MENÜ] Replay bitti -> Puan Kartı açılıyor.");
            PuanKartiniGoster();
        }

        private void Start()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            // sahne dosyasına dokunmamak için (git çakışması) çalışırken eklenir
            if (!TryGetComponent(out gorevYoneticisi)) gorevYoneticisi = gameObject.AddComponent<GorevYoneticisi>();
            if (!TryGetComponent(out duraklatmaMenusu)) duraklatmaMenusu = gameObject.AddComponent<DuraklatmaMenusu>();
            if (!TryGetComponent(out geriBildirim)) geriBildirim = gameObject.AddComponent<KarneGeriBildirimi>();
            GeceDugmesiEkle();

            // Bu ikisi sahnede kapalı: açılmazsa VR kontrolcüsünün ışını menü düğmelerine basamaz
            var girdi = FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>();
            if (girdi != null) girdi.enableXRInput = true;
            if (TryGetComponent(out UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster isin)) isin.enabled = true;

            AnaMenuyeDon();
        }

        // Senaryo ekranına "Gece Sürüşü" düğmesi: yağmur düğmesinin kopyası
        private void GeceDugmesiEkle()
        {
            if (panelSenaryoSecimi == null || panelSenaryoSecimi.transform.Find("Btn_Gece") != null) return;
            Transform ornek = panelSenaryoSecimi.transform.Find("Btn_YagmurluHava");
            if (ornek == null) return;

            GameObject yeni = Instantiate(ornek.gameObject, panelSenaryoSecimi.transform);
            yeni.name = "Btn_Gece";
            yeni.transform.SetSiblingIndex(ornek.GetSiblingIndex() + 1);
            Button dugme = yeni.GetComponent<Button>();
            dugme.onClick = new Button.ButtonClickedEvent();
            dugme.onClick.AddListener(Buton_SenaryoGece);
            TMP_Text yazi = yeni.GetComponentInChildren<TMP_Text>(true);
            if (yazi != null) yazi.text = "Gece Sürüşü";

            // altı düğme panele sığsın
            var dizilim = panelSenaryoSecimi.GetComponent<VerticalLayoutGroup>();
            if (dizilim != null) dizilim.spacing = 10f;
            foreach (Button b in panelSenaryoSecimi.GetComponentsInChildren<Button>(true))
            {
                var rt = (RectTransform)b.transform;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 66f);
            }
        }

        // Menüdeyken araçlar ve test tuşları kapalı: arka planda sürüş ya da kaza olmasın
        private void SurusuAc(bool acik)
        {
            OyunAktif = acik;
            if (rolYoneticisi == null) return;
            rolYoneticisi.testTuslari = acik;
            if (rolYoneticisi.kamyon?.arac != null) rolYoneticisi.kamyon.arac.enabled = acik;
            if (rolYoneticisi.bisiklet?.arac != null) rolYoneticisi.bisiklet.arac.enabled = acik;
        }

        // --- 1. EKRAN: MOD SEÇİMİ BUTONLARI ---
        public void Buton_TutorialSec()
        {
            seciliMod = OyunModu.Tutorial;
            PanelAc(panelRolSecimi);
        }

        public void Buton_EgitimSec()
        {
            seciliMod = OyunModu.Egitim;
            PanelAc(panelRolSecimi);
        }

        public void Buton_SinavSec()
        {
            seciliMod = OyunModu.Sinav;
            PanelAc(panelRolSecimi);
        }

        // --- 2. EKRAN: ROL SEÇİMİ BUTONLARI ---
        public void Buton_KamyonSecVeBaslat()
        {
            RolSecildi(Rol.KamyonSoforu);
        }

        public void Buton_BisikletSecVeBaslat()
        {
            RolSecildi(Rol.Bisikletli);
        }

        private void RolSecildi(Rol rol)
        {
            seciliRol = rol;

            // Tutorial modunda senaryo ekranı atlanır
            if (seciliMod == OyunModu.Tutorial)
            {
                seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
                SenaryoyuBaslat();
                return;
            }

            SenaryoSecimEkraniniAc();
        }

        private void SenaryoSecimEkraniniAc()
        {
            if (panelSenaryoSecimi == null)
            {
                Debug.LogWarning("[MENÜ] panelSenaryoSecimi bağlı değil, varsayılan senaryo başlatılıyor.");
                seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
                SenaryoyuBaslat();
                return;
            }

            bool kamyonMu = (seciliRol == Rol.KamyonSoforu);

            if (btnDooring != null)
                btnDooring.SetActive(!kamyonMu);

            if (txtSenaryoBaslik != null)
                txtSenaryoBaslik.text = kamyonMu ? "KAMYON ŞOFÖRÜ SENARYOLARI" : "BİSİKLETLİ SENARYOLARI";

            if (txtSenaryoAciklama != null)
                txtSenaryoAciklama.text = kamyonMu
                    ? "Sağ kör nokta, daralma ve yağışlı hava koşullarını deneyimle."
                    : "Kör nokta, kapı açılması, daralma ve yağışlı hava risklerini deneyimle.";

            PanelAc(panelSenaryoSecimi);
        }

        public void Buton_GeriDon()
        {
            PanelAc(panelModSecimi);
        }

        // --- 3. EKRAN: SENARYO SEÇİMİ BUTONLARI ---
        public void Buton_SenaryoSagaDonus()
        {
            seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
            SenaryoyuBaslat();
        }

        public void Buton_SenaryoDooring()
        {
            if (seciliRol == Rol.KamyonSoforu) return;
            seciliSenaryo = SenaryoTuru.Dooring;
            SenaryoyuBaslat();
        }

        public void Buton_SenaryoDaralma()
        {
            seciliSenaryo = SenaryoTuru.DaralmaSeritDegistirme;
            SenaryoyuBaslat();
        }

        public void Buton_SenaryoYagmurluHava()
        {
            seciliSenaryo = SenaryoTuru.YagmurluHava;
            SenaryoyuBaslat();
        }

        public void Buton_SenaryoGece()
        {
            seciliSenaryo = SenaryoTuru.Gece;
            SenaryoyuBaslat();
        }

        public void Buton_SenaryoGeriDon()
        {
            PanelAc(panelRolSecimi);
        }

        // --- SENARYOYU BAŞLATMA ---
        public void SenaryoyuBaslat()
        {
            sonKaza = null;
            if (duraklatmaMenusu != null) duraklatmaMenusu.Kapat();
            if (gorevYoneticisi != null) gorevYoneticisi.Durdur();
            SurusuAc(true);
            TumPanelleriKapat();

            bool korNoktalarGorunur = (seciliMod != OyunModu.Sinav);
            if (scenarioManager != null)
                scenarioManager.SetTrainingMode(korNoktalarGorunur);

            if (rolYoneticisi != null)
            {
                rolYoneticisi.oyuncuyuBekle = true;
                rolYoneticisi.digerAracKilitli = (seciliMod == OyunModu.Tutorial);
                rolYoneticisi.RolSec(seciliRol);
                var bakis = rolYoneticisi.GetComponent<MasaustuBakis>();
                if (bakis != null) bakis.enabled = true;
            }

            if (senaryoYoneticisi != null)
            {
                if (seciliMod == OyunModu.Tutorial)
                    senaryoYoneticisi.VarsayilanaDon();
                else
                    senaryoYoneticisi.SenaryoyuUygula(seciliSenaryo, seciliRol);
            }

            if (tutorialYoneticisi != null)
            {
                if (seciliMod == OyunModu.Tutorial)
                {
                    if (seciliRol == Rol.Bisikletli)
                        tutorialYoneticisi.BisikletTutorialBaslat();
                    else
                        tutorialYoneticisi.KamyonTutorialBaslat();
                }
                else
                {
                    tutorialYoneticisi.TutorialDurdur();
                }
            }

            if (gorevYoneticisi != null) gorevYoneticisi.Baslat();

            Debug.Log($"[MENÜ] Başladı -> Mod: {seciliMod} | Rol: {seciliRol} | Senaryo: {seciliSenaryo}");
        }

        // --- SENARYO SONU PUAN KARTI ---
        public void PuanKartiniGoster()
        {
            if (duraklatmaMenusu != null) duraklatmaMenusu.Kapat();
            if (gorevYoneticisi != null) gorevYoneticisi.Durdur();
            SurusuAc(false);

            if (tutorialYoneticisi != null)
                tutorialYoneticisi.TutorialDurdur();

            if (scenarioManager != null)
                scenarioManager.CompleteScenario();

            PanelAc(panelPuanKarti);
            MenuyeKonumlan();

            if (btnDigerRoldenDene != null)
            {
                bool ikiRolluMu = (seciliMod != OyunModu.Tutorial && seciliSenaryo != SenaryoTuru.Dooring);
                btnDigerRoldenDene.SetActive(ikiRolluMu);
            }

            if (scoreManager == null) return;

            bool kamyonMu = (seciliRol == Rol.KamyonSoforu);
            int puan = kamyonMu ? scoreManager.truckScore : scoreManager.cyclistScore;
            bool gecti = kamyonMu ? scoreManager.IsTruckPassed() : scoreManager.IsCyclistPassed();
            int hizIhlali = kamyonMu ? scoreManager.truckSpeedViolations : scoreManager.cyclistSpeedViolations;
            bool kaza = (kamyonMu ? scoreManager.truckCrashOccurred : scoreManager.cyclistCrashOccurred) || sonKaza != null;
            string yedekNeden = kamyonMu ? scoreManager.truckCrashReason : scoreManager.cyclistCrashReason;

            if (txtBaslik != null)
                txtBaslik.text = kamyonMu ? "KAMYON SÜRÜCÜSÜ KARNESİ" : "BİSİKLETLİ KARNESİ";

            if (txtPuan != null)
                txtPuan.text = $"{puan} / 100";

            if (txtDurum != null)
            {
                txtDurum.text = gecti ? "BAŞARILI" : "BAŞARISIZ";
                txtDurum.color = gecti ? Color.green : Color.red;
            }

            if (txtDetay != null)
            {
                string kazaSatiri = KazaMetniOlustur(kamyonMu, kaza, yedekNeden);
                txtDetay.text = $"Mod: {ModAdi(seciliMod)}\nSenaryo: {SenaryoAdi(seciliSenaryo)}\nHız İhlali: {hizIhlali}\n{kazaSatiri}";
            }

            if (geriBildirim != null)
                geriBildirim.Yaz(sonKaza);
        }

        public string ModAdi(OyunModu mod)
        {
            switch (mod)
            {
                case OyunModu.Tutorial: return "Tutorial";
                case OyunModu.Egitim: return "Eğitim";
                case OyunModu.Sinav: return "Sınav";
                default: return mod.ToString();
            }
        }

        public string SenaryoAdi(SenaryoTuru senaryo)
        {
            switch (senaryo)
            {
                case SenaryoTuru.KamyonSagaDonus: return "Kamyon Sağa Dönüş";
                case SenaryoTuru.Dooring: return "Kapı Açılması (Dooring)";
                case SenaryoTuru.YagmurluHava: return "Yağmurlu Hava";
                case SenaryoTuru.Gece: return "Gece Sürüşü";
                case SenaryoTuru.DaralmaSeritDegistirme: return "Daralma / Şerit Değiştirme";
                default: return senaryo.ToString();
            }
        }

        private string KazaMetniOlustur(bool kamyonMu, bool kazaVar, string yedekNeden)
        {
            if (!kazaVar) return "Kaza: Yok";

            if (sonKaza != null)
            {
                string hizSatiri = $"Çarpışma Hızı: {sonKaza.speedKmh:0} km/s";

                if (sonKaza.type == "Door")
                    return $"Kaza: Kapı açılması (Dooring)\n{hizSatiri}";

                string karsiTaraf = kamyonMu ? "Bisikletli" : "Kamyon";
                string baglam = "";
                switch (seciliSenaryo)
                {
                    case SenaryoTuru.KamyonSagaDonus:
                        baglam = " (Kör nokta)";
                        break;
                    case SenaryoTuru.YagmurluHava:
                        baglam = " (Yağışlı hava)";
                        break;
                    case SenaryoTuru.Gece:
                        baglam = " (Gece sürüşü)";
                        break;
                    case SenaryoTuru.DaralmaSeritDegistirme:
                        baglam = " (Daralma / şerit değiştirme)";
                        break;
                }

                return $"Kaza: {karsiTaraf} ile çarpışma{baglam}\n{hizSatiri}";
            }

            if (!string.IsNullOrEmpty(yedekNeden))
            {
                string temiz = yedekNeden
                    .Replace("Kamyon_Sistemi", "Kamyon")
                    .Replace("çarpýþma", "çarpışma")
                    .Replace("carpýþma", "çarpışma");
                return $"Kaza: {temiz}";
            }

            return "Kaza: Çarpışma gerçekleşti";
        }

        public void Buton_TekrarDene()
        {
            SenaryoyuBaslat();
        }

        public void Buton_DigerRoldenDene()
        {
            if (seciliMod == OyunModu.Tutorial || seciliSenaryo == SenaryoTuru.Dooring)
                return;

            seciliRol = (seciliRol == Rol.KamyonSoforu) ? Rol.Bisikletli : Rol.KamyonSoforu;
            SenaryoyuBaslat();
        }

        public void AnaMenuyeDon()
        {
            if (duraklatmaMenusu != null) duraklatmaMenusu.Kapat();
            if (gorevYoneticisi != null) gorevYoneticisi.Durdur();
            SurusuAc(false);

            if (tutorialYoneticisi != null)
                tutorialYoneticisi.TutorialDurdur();

            if (senaryoYoneticisi != null)
                senaryoYoneticisi.VarsayilanaDon();

            sonKaza = null;
            PanelAc(panelModSecimi);

            if (scenarioManager != null)
                scenarioManager.ChangeState(SimulationState.MainMenu, resetScore: false);

            MenuyeKonumlan();
        }

        private void MenuyeKonumlan()
        {
            if (rolYoneticisi != null)
            {
                var bakis = rolYoneticisi.GetComponent<MasaustuBakis>();
                if (bakis != null)
                {
                    bakis.OneBak();
                    bakis.enabled = false;
                }

                if (rolYoneticisi.xrOrigin != null && menuDurmaNoktasi != null)
                {
                    rolYoneticisi.xrOrigin.SetParent(null);
                    rolYoneticisi.xrOrigin.position = menuDurmaNoktasi.position;
                    rolYoneticisi.xrOrigin.rotation = menuDurmaNoktasi.rotation;

                    var origin = rolYoneticisi.xrOrigin.GetComponent<XROrigin>();
                    if (origin != null && origin.Camera != null && MasaustuBakis.Aktif)
                        origin.Camera.transform.localRotation = Quaternion.identity;
                }
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void PanelAc(GameObject hedef)
        {
            if (panelModSecimi != null) panelModSecimi.SetActive(hedef == panelModSecimi);
            if (panelRolSecimi != null) panelRolSecimi.SetActive(hedef == panelRolSecimi);
            if (panelSenaryoSecimi != null) panelSenaryoSecimi.SetActive(hedef == panelSenaryoSecimi);
            if (panelPuanKarti != null) panelPuanKarti.SetActive(hedef == panelPuanKarti);
        }

        private void TumPanelleriKapat()
        {
            if (panelModSecimi != null) panelModSecimi.SetActive(false);
            if (panelRolSecimi != null) panelRolSecimi.SetActive(false);
            if (panelSenaryoSecimi != null) panelSenaryoSecimi.SetActive(false);
            if (panelPuanKarti != null) panelPuanKarti.SetActive(false);
        }
    }
}