using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.XR.CoreUtils;
using KorNokta.Surus;
using KorNokta.AynaReplay;

namespace KorNokta.UI
{
    public enum OyunModu { Tutorial, Egitim, Sinav }
    public enum SenaryoTuru { KamyonSagaDonus, Dooring, YagmurluHava, DaralmaSeritDegistirme }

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

        public void Buton_SenaryoGeriDon()
        {
            PanelAc(panelRolSecimi);
        }

        // --- SENARYOYU BAŞLATMA ---
        public void SenaryoyuBaslat()
        {
            sonKaza = null;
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
        }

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

        private string SenaryoAdi(SenaryoTuru senaryo)
        {
            switch (senaryo)
            {
                case SenaryoTuru.KamyonSagaDonus: return "Kamyon Sağa Dönüş";
                case SenaryoTuru.Dooring: return "Kapı Açılması (Dooring)";
                case SenaryoTuru.YagmurluHava: return "Yağmurlu Hava";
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