using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KorNokta.Surus;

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

        private void Start()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            AnaMenuyeDon();
        }

        // --- 1. EKRAN: MOD SEÇİMİ BUTONLARI ---
        public void Buton_TutorialSec()
        {
            seciliMod = OyunModu.Tutorial;
            // Tutorial doğrudan kamyon kabininde başlar, otomatik trafik kapalı kalır
            seciliRol = Rol.KamyonSoforu;
            SenaryoyuBaslat();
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
            TumPanelleriKapat();

            // 1) Eğitim veya Tutorial ise kör noktalar görünür, Sınavda gizli
            bool korNoktalarGorunur = (seciliMod != OyunModu.Sinav);
            if (scenarioManager != null)
                scenarioManager.SetTrainingMode(korNoktalarGorunur);

            // 2) Tutorial'da diğer araç otomatik çıkmasın
            if (rolYoneticisi != null)
            {
                rolYoneticisi.oyuncuyuBekle = (seciliMod != OyunModu.Tutorial);
                rolYoneticisi.RolSec(seciliRol);
            }

            // 3) İleride Dooring ve Yağmurlu Hava yöneticileri buraya bağlanacak
            Debug.Log($"[MENÜ] Başladı -> Mod: {seciliMod} | Rol: {seciliRol} | Senaryo: {seciliSenaryo}");
        }

        // --- SENARYO SONU PUAN KARTI ---
        public void PuanKartiniGoster()
        {
            if (scenarioManager != null)
                scenarioManager.CompleteScenario();

            PanelAc(panelPuanKarti);

            if (scoreManager == null) return;

            bool kamyonMu = (seciliRol == Rol.KamyonSoforu);
            int puan = kamyonMu ? scoreManager.truckScore : scoreManager.cyclistScore;
            bool gecti = kamyonMu ? scoreManager.IsTruckPassed() : scoreManager.IsCyclistPassed();
            int hizIhlali = kamyonMu ? scoreManager.truckSpeedViolations : scoreManager.cyclistSpeedViolations;
            bool kaza = kamyonMu ? scoreManager.truckCrashOccurred : scoreManager.cyclistCrashOccurred;
            string kazaNedeni = kamyonMu ? scoreManager.truckCrashReason : scoreManager.cyclistCrashReason;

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
                string kazaMetni = kaza ? $"Kaza: {kazaNedeni}" : "Kaza: Yok";
                txtDetay.text = $"Mod: {seciliMod}\nHız İhlali: {hizIhlali}\n{kazaMetni}";
            }
        }

        public void Buton_TekrarDene()
        {
            SenaryoyuBaslat();
        }

        public void AnaMenuyeDon()
        {
            PanelAc(panelModSecimi);

            if (scenarioManager != null)
                scenarioManager.ChangeState(SimulationState.MainMenu, resetScore: false);

            if (rolYoneticisi != null && rolYoneticisi.xrOrigin != null && menuDurmaNoktasi != null)
            {
                rolYoneticisi.xrOrigin.SetParent(null);
                rolYoneticisi.xrOrigin.position = menuDurmaNoktasi.position;
                rolYoneticisi.xrOrigin.rotation = menuDurmaNoktasi.rotation;
            }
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