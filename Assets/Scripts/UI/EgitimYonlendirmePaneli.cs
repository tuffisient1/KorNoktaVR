using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KorNokta.Surus;

/// <summary>
/// VR uyumlu World Space eğitim yönlendirme paneli.
/// Eğitim modunda senaryo başlangıç mesajlarını ve tetikleyicilerden gelen uyarıları gösterir, sınav modunda susar.
/// </summary>
namespace KorNokta.UI
{
    public enum EgitimMesajTipi
    {
        Bilgi,
        Dikkat,
        Kritik
    }

    [Serializable]
    public class SenaryoBaslangicMesaji
    {
        [Tooltip("SenaryoYoneticisi'nden çağırırken kullanılacak ad (ör. YagmurluHava, Dooring, Daralma)")]
        public string senaryoAnahtari;
        [Tooltip("Opsiyonel: İlgili sahne grubu (ör. Grup_YagmurluHava). Doluysa SenaryoYoneticisi'ne dokunmadan otomatik algılanır.")]
        public GameObject senaryoGrubu;
        public string baslik = "EĞİTİM İPUCU";
        [TextArea(2, 3)]
        public string kamyonMesaji;
        [TextArea(2, 3)]
        public string bisikletMesaji;
        public EgitimMesajTipi mesajTipi = EgitimMesajTipi.Bilgi;
        public float sure = 5f;
    }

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

        [Header("Otomatik Başlangıç Mesajları")]
        public bool baslangicMesajlariAktif = true;
        [Tooltip("Açıkken, 'Senaryo Grubu' atanmış aktif grubu otomatik algılar")]
        public bool otomatikGrupAlgila = true;
        [Tooltip("Senaryo veya rol açıldıktan kaç saniye sonra mesaj görünsün?")]
        public float baslangicGecikmesi = 0.35f;
        public SenaryoBaslangicMesaji[] baslangicMesajlari;

        private float kalanSure = 0f;
        private float hedefAlpha = 0f;
        private bool aboneOldu = false;

        private Rol sonRol;
        private bool rolIlklendirildi = false;
        private bool oncekiUygun = false;

        private int aktifBaslangicIndeksi = -1;
        private int sonAlgilananGrup = -1;
        private bool baslangicGosterildi = false;
        private bool gecisBekliyor = false;
        private float baslangicSayaci = 0f;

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
            {
                sonRol = rolYoneticisi.AktifRol;
                rolIlklendirildi = true;
            }
        }

        private void OnEnable()
        {
            AboneOl();
        }

        private void OnDisable()
        {
            if (aboneOldu && rolYoneticisi != null)
            {
                rolYoneticisi.SenaryoSifirlandi -= SifirlamadaGizle;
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

            bool uygun = AktifGosterimeUygunMu();
            bool menudeVeyaBitti = stateManager != null &&
                (stateManager.currentState == SimulationState.MainMenu ||
                 stateManager.currentState == SimulationState.ScenarioCompleted);

            // Sınav moduna, ana menüye veya senaryo sonuna geçildiyse anında kapat
            if (!uygun)
            {
                gecisBekliyor = false;
                if (oncekiUygun && menudeVeyaBitti)
                {
                    aktifBaslangicIndeksi = -1;
                    sonAlgilananGrup = -1;
                    baslangicGosterildi = false;
                }
                oncekiUygun = false;

                if (hedefAlpha > 0f || (panelGrubu != null && panelGrubu.alpha > 0.001f))
                    HemenGizle();
                return;
            }
            oncekiUygun = true;

            // Rol değiştiyse eski mesajı kapat ve yeni rolün başlangıç mesajını yeniden hazırla
            if (rolYoneticisi != null)
            {
                if (!rolIlklendirildi)
                {
                    sonRol = rolYoneticisi.AktifRol;
                    rolIlklendirildi = true;
                }
                else if (rolYoneticisi.AktifRol != sonRol)
                {
                    sonRol = rolYoneticisi.AktifRol;
                    HemenGizle();
                    baslangicGosterildi = false;
                    gecisBekliyor = false;
                    return;
                }
            }

            // Otomatik başlangıç mesajı yönetimi
            if (baslangicMesajlariAktif)
            {
                if (otomatikGrupAlgila)
                {
                    int yeniGrup = AktifGrupIndeksiniBul();
                    if (yeniGrup != sonAlgilananGrup)
                    {
                        sonAlgilananGrup = yeniGrup;
                        if (yeniGrup != -1 && yeniGrup != aktifBaslangicIndeksi)
                        {
                            aktifBaslangicIndeksi = yeniGrup;
                            baslangicGosterildi = false;
                            gecisBekliyor = false;
                            HemenGizle();
                        }
                    }
                }

                if (aktifBaslangicIndeksi != -1 && !baslangicGosterildi && !gecisBekliyor)
                {
                    gecisBekliyor = true;
                    baslangicSayaci = Mathf.Max(0f, baslangicGecikmesi);
                }

                if (gecisBekliyor)
                {
                    baslangicSayaci -= Time.deltaTime;
                    if (baslangicSayaci <= 0f)
                    {
                        gecisBekliyor = false;
                        baslangicGosterildi = true;
                        BaslangicKaydiniGoster(aktifBaslangicIndeksi);
                    }
                }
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
        /// SenaryoYoneticisi.SenaryoyuUygula içinden çağırarak başlangıç mesajını tetikler.
        /// Örnek: EgitimYonlendirmePaneli.Ornek?.BaslangicMesajiGoster("YagmurluHava");
        /// </summary>
        public void BaslangicMesajiGoster(string senaryoAnahtari)
        {
            if (!baslangicMesajlariAktif || baslangicMesajlari == null || string.IsNullOrWhiteSpace(senaryoAnahtari))
                return;

            int bulunan = -1;
            for (int i = 0; i < baslangicMesajlari.Length; i++)
            {
                var kayit = baslangicMesajlari[i];
                if (kayit != null && string.Equals(kayit.senaryoAnahtari?.Trim(), senaryoAnahtari.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    bulunan = i;
                    break;
                }
            }

            if (bulunan == -1)
            {
                Debug.LogWarning($"[EgitimPaneli] '{senaryoAnahtari}' anahtarıyla başlangıç mesajı bulunamadı.");
                return;
            }

            aktifBaslangicIndeksi = bulunan;
            sonAlgilananGrup = AktifGrupIndeksiniBul();
            baslangicGosterildi = false;
            gecisBekliyor = false;
            HemenGizle();
        }

        /// <summary>
        /// Eğitim modundaysa panelde mesaj gösterir. Gösterildiyse true döner.
        /// </summary>
        public bool MesajGoster(string baslik, string mesaj, float sure = 4f, EgitimMesajTipi tip = EgitimMesajTipi.Bilgi)
        {
            ReferanslariBul();
            if (!AktifGosterimeUygunMu()) return false;

            // Yol tetikleyicisi araya girerse bekleyen başlangıç mesajı üzerine yazmasın
            gecisBekliyor = false;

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

        private void SifirlamadaGizle()
        {
            HemenGizle();
            baslangicGosterildi = false;
            gecisBekliyor = false;
        }

        private void BaslangicKaydiniGoster(int indeks)
        {
            if (baslangicMesajlari == null || indeks < 0 || indeks >= baslangicMesajlari.Length)
                return;

            var kayit = baslangicMesajlari[indeks];
            if (kayit == null) return;

            bool kamyonMu = rolYoneticisi == null || rolYoneticisi.AktifRol == Rol.KamyonSoforu;
            string secilenMesaj = kamyonMu ? kayit.kamyonMesaji : kayit.bisikletMesaji;

            if (string.IsNullOrWhiteSpace(secilenMesaj))
                return;

            MesajGoster(kayit.baslik, secilenMesaj, kayit.sure, kayit.mesajTipi);
        }

        private int AktifGrupIndeksiniBul()
        {
            if (baslangicMesajlari == null) return -1;
            for (int i = 0; i < baslangicMesajlari.Length; i++)
            {
                var kayit = baslangicMesajlari[i];
                if (kayit != null && kayit.senaryoGrubu != null && kayit.senaryoGrubu.activeInHierarchy)
                    return i;
            }
            return -1;
        }

        private void KonumuGuncelle(bool hemenYerlestir)
        {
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
            rolYoneticisi.SenaryoSifirlandi += SifirlamadaGizle;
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