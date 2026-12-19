using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KorNokta.Surus;

namespace KorNokta.UI
{
    public enum EgitimMesajTipi
    {
        Bilgi,
        Dikkat,
        Kritik
    }

    /// <summary>
    /// VR uyumlu World Space eğitim yönlendirme paneli.
    /// Eğitim modunda tetikleyicilerden gelen kısa uyarıları gösterir, sınav modunda otomatik susar.
    /// Bu scripti Canvas'ın kendisi yerine ayrı bir yönetici objesine (ör. Egitim_Paneli_Yoneticisi) ekleyin.
    /// </summary>
    public class EgitimYonlendirmePaneli : MonoBehaviour
    {
        public static EgitimYonlendirmePaneli Ornek { get; private set; }

        [Header("Sistem Referansları (Boşsa Otomatik Bulunur)")]
        public ScenarioStateManager stateManager;
        public RolYoneticisi rolYoneticisi;

        [Header("UI Bileşenleri")]
        [Tooltip("World Space Canvas objesi (bu scriptin bulunduğu objeden farklı olmalı)")]
        public Transform panelKoku;
        public CanvasGroup panelGrubu;
        public TextMeshProUGUI baslikMetni;
        public TextMeshProUGUI mesajMetni;
        [Tooltip("Opsiyonel: Sol kenar renk şeridi")]
        public Image vurguCubugu;

        [Header("VR Konumlandırma")]
        [Tooltip("Opsiyonel: Kamyon ön cam altı boş obje (Mavi Z oku sürücüden uzağa bakmalı)")]
        public Transform kamyonPanelNoktasi;
        [Tooltip("Opsiyonel: Bisiklet gidon üstü boş obje (Mavi Z oku ileri bakmalı)")]
        public Transform bisikletPanelNoktasi;
        [Tooltip("Sabit nokta atanmazsa kameradan yatay mesafe (metre)")]
        public float kameraMesafesi = 1.1f;
        [Tooltip("Sabit nokta atanmazsa göz hizasından dikey kaydırma (metre)")]
        public float dikeyOfset = -0.18f;
        public float takipHizi = 6f;

        [Header("Geçiş ve Ses")]
        public float acilisSuresi = 0.2f;
        public float kapanisSuresi = 0.3f;
        public AudioSource bildirimSesi;
        public AudioClip bildirimKlibi;

        [Header("Renkler")]
        public Color bilgiRengi = new Color(0.25f, 0.72f, 1f, 1f);
        public Color dikkatRengi = new Color(1f, 0.72f, 0.15f, 1f);
        public Color kritikRengi = new Color(1f, 0.35f, 0.3f, 1f);

        private float kalanSure = 0f;
        private float hedefAlpha = 0f;
        private bool aboneOldu = false;
        private Rol sonRol;

        private void Awake()
        {
            if (Ornek != null && Ornek != this)
                Debug.LogWarning("[EgitimPaneli] Sahnede birden fazla EgitimYonlendirmePaneli var.");
            Ornek = this;

            if (panelKoku == null && panelGrubu != null)
                panelKoku = panelGrubu.transform;

            HemenGizle();
        }

        private void Start()
        {
            ReferanslariBul();
            AboneOl();
            if (rolYoneticisi != null)
                sonRol = rolYoneticisi.AktifRol;
        }

        private void OnEnable()
        {
            AboneOl();
        }

        private void OnDisable()
        {
            if (aboneOldu && rolYoneticisi != null)
            {
                rolYoneticisi.SenaryoSifirlandi -= HemenGizle;
                aboneOldu = false;
            }
        }

        private void OnDestroy()
        {
            if (Ornek == this) Ornek = null;
        }

        private void Update()
        {
            ReferanslariBul();

            // Sınav moduna, ana menüye veya senaryo sonuna geçildiyse anında kapat
            if (!AktifGosterimeUygunMu())
            {
                if (hedefAlpha > 0f || (panelGrubu != null && panelGrubu.alpha > 0.001f))
                    HemenGizle();
                return;
            }

            // Rol değiştiyse eski rolün mesajını temizle
            if (rolYoneticisi != null && rolYoneticisi.AktifRol != sonRol)
            {
                sonRol = rolYoneticisi.AktifRol;
                HemenGizle();
                return;
            }

            // Görünme süresi geri sayımı
            if (hedefAlpha > 0f)
            {
                kalanSure -= Time.deltaTime;
                if (kalanSure <= 0f)
                    hedefAlpha = 0f;
            }

            // Yumuşak açılış / kapanış
            if (panelGrubu != null)
            {
                float sure = hedefAlpha > panelGrubu.alpha
                    ? Mathf.Max(0.01f, acilisSuresi)
                    : Mathf.Max(0.01f, kapanisSuresi);

                panelGrubu.alpha = Mathf.MoveTowards(panelGrubu.alpha, hedefAlpha, Time.deltaTime / sure);

                if (hedefAlpha <= 0f && panelGrubu.alpha <= 0.001f && PanelAyriObjedeMi())
                    panelKoku.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (panelKoku == null || !panelKoku.gameObject.activeInHierarchy) return;
            KonumuGuncelle(hemenYerlestir: false);
        }

        /// <summary>
        /// Eğitim modundaysa panelde mesaj gösterir. Gösterildiyse true döner.
        /// </summary>
        public bool MesajGoster(string baslik, string mesaj, float sure = 4f, EgitimMesajTipi tip = EgitimMesajTipi.Bilgi)
        {
            ReferanslariBul();
            if (!AktifGosterimeUygunMu()) return false;

            bool yeniAciliyor = hedefAlpha <= 0.01f;
            Color renk = TipRengi(tip);

            if (baslikMetni != null)
            {
                baslikMetni.text = baslik;
                baslikMetni.color = renk;
            }

            if (mesajMetni != null)
                mesajMetni.text = mesaj;

            if (vurguCubugu != null)
                vurguCubugu.color = renk;

            kalanSure = Mathf.Max(0.5f, sure);
            hedefAlpha = 1f;

            if (panelKoku != null && !panelKoku.gameObject.activeSelf)
                panelKoku.gameObject.SetActive(true);

            // Kapalıyken açılıyorsa eski konumdan kayarak gelmesin, doğrudan yerine otursun
            if (yeniAciliyor)
                KonumuGuncelle(hemenYerlestir: true);

            if (bildirimSesi != null)
            {
                if (bildirimKlibi != null)
                    bildirimSesi.PlayOneShot(bildirimKlibi);
                else if (bildirimSesi.clip != null)
                    bildirimSesi.Play();
            }

            return true;
        }

        public void HemenGizle()
        {
            kalanSure = 0f;
            hedefAlpha = 0f;

            if (panelGrubu != null)
            {
                panelGrubu.alpha = 0f;
                panelGrubu.interactable = false;
                panelGrubu.blocksRaycasts = false;
            }

            if (PanelAyriObjedeMi())
                panelKoku.gameObject.SetActive(false);
        }

        private void KonumuGuncelle(bool hemenYerlestir)
        {
            // 1) Öncelik: Araç içi sabit anchor (titreme olmaması için doğrudan kopyalanır)
            Transform sabitNokta = null;
            if (rolYoneticisi != null)
            {
                sabitNokta = rolYoneticisi.AktifRol == Rol.KamyonSoforu
                    ? kamyonPanelNoktasi
                    : bisikletPanelNoktasi;
            }

            if (sabitNokta != null)
            {
                panelKoku.SetPositionAndRotation(sabitNokta.position, sabitNokta.rotation);
                return;
            }

            // 2) Yedek: Kamerayı yalnızca yatay eksende takip et
            Camera cam = Camera.main;
            if (cam == null) return;

            Transform ct = cam.transform;
            Vector3 ileriYatay = Vector3.ProjectOnPlane(ct.forward, Vector3.up);
            if (ileriYatay.sqrMagnitude < 0.001f) ileriYatay = Vector3.forward;
            ileriYatay.Normalize();

            Vector3 hedefPos = ct.position + ileriYatay * kameraMesafesi + Vector3.up * dikeyOfset;
            Quaternion hedefRot = Quaternion.LookRotation(hedefPos - ct.position, Vector3.up);

            if (hemenYerlestir)
            {
                panelKoku.SetPositionAndRotation(hedefPos, hedefRot);
            }
            else
            {
                float t = 1f - Mathf.Exp(-takipHizi * Time.deltaTime);
                panelKoku.position = Vector3.Lerp(panelKoku.position, hedefPos, t);
                panelKoku.rotation = Quaternion.Slerp(panelKoku.rotation, hedefRot, t);
            }
        }

        private bool AktifGosterimeUygunMu()
        {
            if (stateManager != null)
            {
                if (!stateManager.isTrainingMode) return false;
                if (stateManager.currentState == SimulationState.MainMenu ||
                    stateManager.currentState == SimulationState.ScenarioCompleted)
                    return false;
            }
            return true;
        }

        private void ReferanslariBul()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            if (stateManager == null) stateManager = FindFirstObjectByType<ScenarioStateManager>();
            AboneOl();
        }

        private void AboneOl()
        {
            if (aboneOldu || rolYoneticisi == null) return;
            rolYoneticisi.SenaryoSifirlandi += HemenGizle;
            aboneOldu = true;
        }

        private bool PanelAyriObjedeMi()
        {
            return panelKoku != null && panelKoku != transform;
        }

        private Color TipRengi(EgitimMesajTipi tip)
        {
            switch (tip)
            {
                case EgitimMesajTipi.Dikkat: return dikkatRengi;
                case EgitimMesajTipi.Kritik: return kritikRengi;
                default: return bilgiRengi;
            }
        }

        [ContextMenu("TEST - Örnek Mesaj Göster")]
        public void TestMesajGoster()
        {
            MesajGoster("EĞİTİM İPUCU", "Sağ aynayı ve kör noktayı kontrol et.", 4f, EgitimMesajTipi.Dikkat);
        }
    }
}