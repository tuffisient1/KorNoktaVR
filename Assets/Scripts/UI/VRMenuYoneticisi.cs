using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.XR.CoreUtils;
using KorNokta.Surus;
using KorNokta.AynaReplay;

namespace KorNokta.UI
{
    public enum OyunModu { Tutorial, Egitim, Sinav }
    public enum SenaryoTuru { KamyonSagaDonus, Dooring, YagmurluHava }

    public class VRMenuYoneticisi : MonoBehaviour
    {
        [Header("Sistem Referansları")]
        public RolYoneticisi rolYoneticisi;
        public ScenarioStateManager scenarioManager;
        public BehaviorScoreManager scoreManager;
        public TutorialYoneticisi tutorialYoneticisi;

        [Header("VR Menü Konumu")]
        [Tooltip("Oyuncunun menüdeyken duracağı sabit nokta (boş GameObject)")]
        public Transform menuDurmaNoktasi;

        [Header("UI Panelleri (World-Space Canvas İçinde)")]
        public GameObject panelModSecimi;     // Tutorial / Eğitim / Sınav
        public GameObject panelRolSecimi;     // Kamyon / Bisikletli + Başlat
        public GameObject panelPuanKarti;     // Senaryo Sonu Karnesi

        [Header("Puan Kartı Metinleri")]
        public TMP_Text txtBaslik;
        public TMP_Text txtPuan;
        public TMP_Text txtDurum;
        public TMP_Text txtDetay;

        [Header("Seçilen Ayarlar (Salt Okunur)")]
        public OyunModu seciliMod = OyunModu.Egitim;
        public SenaryoTuru seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
        public Rol seciliRol = Rol.KamyonSoforu;

        private CrashInfo sonKaza; // <-- EKLENDİ: Replay'den gelen gerçek kaza bilgisini tutar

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
            if (panelPuanKarti != null && panelPuanKarti.activeSelf) return;
            sonKaza = info; // <-- EKLENDİ
            Debug.Log("[MENÜ] Replay bitti -> Puan Kartı açılıyor.");
            PuanKartiniGoster();
        }

        private void Start()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            AnaMenuyeDon();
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

        // --- 2. EKRAN: ROL & SENARYO SEÇİMİ BUTONLARI ---
        public void Buton_KamyonSecVeBaslat()
        {
            seciliRol = Rol.KamyonSoforu;
            seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
            SenaryoyuBaslat();
        }

        public void Buton_BisikletSecVeBaslat()
        {
            seciliRol = Rol.Bisikletli;
            seciliSenaryo = SenaryoTuru.KamyonSagaDonus;
            SenaryoyuBaslat();
        }

        public void Buton_GeriDon()
        {
            PanelAc(panelModSecimi);
        }

        // --- SENARYOYU BAŞLATMA ---
        public void SenaryoyuBaslat()
        {
            sonKaza = null; // <-- EKLENDİ: Yeni denemede eski kaza kaydı kalmasın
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

            Debug.Log($"[MENÜ] Başladı -> Mod: {seciliMod} | Rol: {seciliRol} | Senaryo: {seciliSenaryo}");
        }

        // --- SENARYO SONU PUAN KARTI ---
        public void PuanKartiniGoster()
        {
            if (tutorialYoneticisi != null)
                tutorialYoneticisi.TutorialDurdur();

            if (scenarioManager != null)
                scenarioManager.CompleteScenario();

            PanelAc(panelPuanKarti);
            MenuyeKonumlan();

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

            // <-- DEĞİŞTİ: Türkçe mod adı + temiz kaza türü ve hız satırı
            if (txtDetay != null)
            {
                string kazaSatiri = KazaMetniOlustur(kamyonMu, kaza, yedekNeden);
                txtDetay.text = $"Mod: {ModAdi(seciliMod)}\nHız İhlali: {hizIhlali}\n{kazaSatiri}";
            }
        }

        // <-- EKLENDİ: Mod isimlerini düzgün Türkçe gösterir
        private string ModAdi(OyunModu mod)
        {
            switch (mod)
            {
                case OyunModu.Tutorial: return "Tutorial";
                case OyunModu.Egitim: return "Eğitim";
                case OyunModu.Sinav: return "Sınav";
                default: return mod.ToString();
            }
        }

        // <-- EKLENDİ: Ham obje adı ve bozuk karakter yerine anlaşılır kaza açıklaması üretir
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

        public void AnaMenuyeDon()
        {
            if (tutorialYoneticisi != null)
                tutorialYoneticisi.TutorialDurdur();

            sonKaza = null; // <-- EKLENDİ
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
            if (panelPuanKarti != null) panelPuanKarti.SetActive(hedef == panelPuanKarti);
        }

        private void TumPanelleriKapat()
        {
            if (panelModSecimi != null) panelModSecimi.SetActive(false);
            if (panelRolSecimi != null) panelRolSecimi.SetActive(false);
            if (panelPuanKarti != null) panelPuanKarti.SetActive(false);
        }
    }
}