using System.Collections;
using UnityEngine;
using TMPro;
using KorNokta.Surus;
using KorNokta.AynaReplay;
using Unity.XR.CoreUtils;
using UnityEngine.UI;

namespace KorNokta.UI
{
    public enum TutorialAdim
    {
        GazVer,
        FrenYap,
        DireksiyonKullan,
        SagAynayaBak,
        Tamamlandi
    }

    public class TutorialYoneticisi : MonoBehaviour
    {
        [Header("Referanslar")]
        public RolYoneticisi rolYoneticisi;
        public VRMenuYoneticisi menuYoneticisi;
        public GameObject panelTutorial;
        public Transform sagAynaHedefi; 

        [Header("UI Metinleri")]
        public TMP_Text txtAdimSayaci;
        public TMP_Text txtBaslik;
        public TMP_Text txtAciklama;
        public TMP_Text txtDurum;

        [Header("Görsel İpuçları")]
        public Image imgKontrolGorseli;
        public Sprite spriteGaz;
        public Sprite spriteFren;
        public Sprite spriteDireksiyon;
        public Sprite spriteAyna;
        public Sprite spriteTamamlandi;

        [Header("Bitince Açılacak Butonlar (Opsiyonel)")]
        public GameObject objBitisButonlari;

        [Header("Hedef Eşikler")]
        public float gazHedefHizKmh = 10f;
        public float frenHedefHizKmh = 1f;
        public float direksiyonHedefAci = 6f;
        public float aynaBakisAcisi = 25f;
        public float aynaBakisSuresi = 0.5f;
        public float adimGecisBekleme = 1.2f;

        [Header("Meta Quest 2 Tuş Açıklamaları (Kendi koduna göre değiştir)")]
        [TextArea] public string gazAciklamasi = "Sağ kol: Sağ Tetik (Trigger) ile gaz verip hızlan.\n(PC test: W)";
        [TextArea] public string frenAciklamasi = "Sol kol: Sol Tetik (Trigger) ile fren yapıp dur.\n(PC test: S veya Boşluk)";
        [TextArea] public string direksiyonAciklamasi = "Kolu kavrayıp (Grip) direksiyonu çevirerek yön değiştir.\n(PC test: W + A/D)";
        [TextArea] public string aynaAciklamasi = "Başını sağ yan aynaya çevirip kör noktayı kontrol et.\n(PC test: Fareyle sürükle)";

        private TutorialAdim aktifAdim = TutorialAdim.GazVer;
        private bool tutorialAktif = false;
        private bool gecisYapiliyor = false;
        private float baslangicYaw = 0f;
        private float aynaSayac = 0f;
        private AracHareketi kamyon;
        private Coroutine gecisRoutine;

        private void Awake()
        {
            if (panelTutorial != null)
                panelTutorial.SetActive(false);
        }

        public void TutorialBaslat()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            kamyon = (rolYoneticisi != null && rolYoneticisi.kamyon != null) ? rolYoneticisi.kamyon.arac : null;

            if (gecisRoutine != null)
            {
                StopCoroutine(gecisRoutine);
                gecisRoutine = null;
            }

            tutorialAktif = true;
            gecisYapiliyor = false;
            aynaSayac = 0f;

            if (panelTutorial != null)
                panelTutorial.SetActive(true);

            if (objBitisButonlari != null)
                objBitisButonlari.SetActive(false);

            AdimaGec(TutorialAdim.GazVer);
        }

        public void TutorialDurdur()
        {
            tutorialAktif = false;
            gecisYapiliyor = false;

            if (gecisRoutine != null)
            {
                StopCoroutine(gecisRoutine);
                gecisRoutine = null;
            }

            if (panelTutorial != null)
                panelTutorial.SetActive(false);
        }

        public void Buton_TutorialBitirAnaMenu()
        {
            TutorialDurdur();
            if (menuYoneticisi != null)
                menuYoneticisi.AnaMenuyeDon();
        }

        private void Update()
        {
            if (!tutorialAktif || gecisYapiliyor || aktifAdim == TutorialAdim.Tamamlandi)
                return;

            if (kamyon == null)
            {
                if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
                if (rolYoneticisi != null && rolYoneticisi.kamyon != null)
                    kamyon = rolYoneticisi.kamyon.arac;
                if (kamyon == null) return;
            }

            switch (aktifAdim)
            {
                case TutorialAdim.GazVer:
                    if (kamyon.Hiz * 3.6f >= gazHedefHizKmh)
                        AdimiTamamla(TutorialAdim.FrenYap);
                    break;

                case TutorialAdim.FrenYap:
                    if (Mathf.Abs(kamyon.Hiz) * 3.6f <= frenHedefHizKmh)
                        AdimiTamamla(TutorialAdim.DireksiyonKullan);
                    break;

                case TutorialAdim.DireksiyonKullan:
                    float fark = Mathf.Abs(Mathf.DeltaAngle(baslangicYaw, kamyon.transform.eulerAngles.y));
                    if (fark >= direksiyonHedefAci)
                        AdimiTamamla(TutorialAdim.SagAynayaBak);
                    break;

                case TutorialAdim.SagAynayaBak:
                    if (SagAynayaBakiyorMu())
                    {
                        aynaSayac += Time.deltaTime;
                        if (txtDurum != null)
                        {
                            txtDurum.text = "Aynada tut...";
                            txtDurum.color = Color.yellow;
                        }

                        if (aynaSayac >= aynaBakisSuresi)
                            AdimiTamamla(TutorialAdim.Tamamlandi);
                    }
                    else
                    {
                        aynaSayac = 0f;
                        if (txtDurum != null)
                        {
                            txtDurum.text = "Bekleniyor...";
                            txtDurum.color = Color.white;
                        }
                    }
                    break;
            }
        }

        private Camera AktifKameraBul()
        {
            if (rolYoneticisi != null && rolYoneticisi.xrOrigin != null)
            {
                var origin = rolYoneticisi.xrOrigin.GetComponent<XROrigin>();
                if (origin != null && origin.Camera != null)
                    return origin.Camera;
            }
            return Camera.main;
        }

        private bool SagAynayaBakiyorMu()
        {
            Camera cam = AktifKameraBul();
            if (cam == null || kamyon == null) return false;

            Vector3 bakisYatay = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (bakisYatay.sqrMagnitude < 0.001f) return false;

            Vector3 kamyonYatay = Vector3.ProjectOnPlane(kamyon.transform.forward, Vector3.up);
            float sagAci = kamyonYatay.sqrMagnitude > 0.001f
                ? Vector3.SignedAngle(kamyonYatay, bakisYatay, Vector3.up)
                : 0f;

            Transform hedef = sagAynaHedefi != null
                ? sagAynaHedefi
                : (MirrorManager.Instance != null ? MirrorManager.Instance.RightSurface : null);

            float aynaAci = -1f;
            bool hedefeBakiyor = false;

            if (hedef != null)
            {
                Vector3 aynayaYatay = Vector3.ProjectOnPlane(hedef.position - cam.transform.position, Vector3.up);
                if (aynayaYatay.sqrMagnitude > 0.001f)
                {
                    aynaAci = Vector3.Angle(bakisYatay, aynayaYatay);
                    hedefeBakiyor = aynaAci <= aynaBakisAcisi;
                }
            }

            // Ayna bulunamazsa yedek kontrol: kamyonun sağ tarafına bakma (25° - 95°)
            bool sagTarafta = sagAci >= 25f && sagAci <= 95f;

            if (Time.frameCount % 30 == 0)
                Debug.Log($"[TUT-AYNA] hedef={(hedef != null ? hedef.name : "Yok")} aynaAci={aynaAci:0.0} sagAci={sagAci:0.0} esik={aynaBakisAcisi:0.0}");

            return hedefeBakiyor || (hedef == null && sagTarafta);
        }

        private void AdimiTamamla(TutorialAdim sonraki)
        {
            if (gecisRoutine != null) StopCoroutine(gecisRoutine);
            gecisRoutine = StartCoroutine(GecisYap(sonraki));
        }

        private IEnumerator GecisYap(TutorialAdim sonraki)
        {
            gecisYapiliyor = true;

            if (txtDurum != null)
            {
                txtDurum.text = "✓ Tamamlandı!";
                txtDurum.color = Color.green;
            }

            yield return new WaitForSecondsRealtime(adimGecisBekleme);

            gecisYapiliyor = false;
            AdimaGec(sonraki);
        }

        private void AdimaGec(TutorialAdim adim)
        {
            aktifAdim = adim;
            aynaSayac = 0f;

            switch (adim)
            {
                case TutorialAdim.GazVer:
                    MetinAyarla("Adım 1 / 4", "Gaz Verme", gazAciklamasi, "Bekleniyor...", Color.white);
                    GorselAyarla(spriteGaz);
                    break;

                case TutorialAdim.FrenYap:
                    MetinAyarla("Adım 2 / 4", "Fren Yapma", frenAciklamasi, "Bekleniyor...", Color.white);
                    GorselAyarla(spriteFren);
                    break;

                case TutorialAdim.DireksiyonKullan:
                    if (kamyon != null) baslangicYaw = kamyon.transform.eulerAngles.y;
                    MetinAyarla("Adım 3 / 4", "Direksiyon Kontrolü", direksiyonAciklamasi, "Bekleniyor...", Color.white);
                    GorselAyarla(spriteDireksiyon);
                    break;

                case TutorialAdim.SagAynayaBak:
                    MetinAyarla("Adım 4 / 4", "Sağ Aynaya Bak", aynaAciklamasi, "Bekleniyor...", Color.white);
                    GorselAyarla(spriteAyna);
                    break;

                case TutorialAdim.Tamamlandi:
                    MetinAyarla(
                        "Tamamlandı",
                        "Tebrikler!",
                        "Kontrolleri tamamladın.",
                        "Hazırsın",
                        Color.green
                    );

                    if (objBitisButonlari != null)
                        objBitisButonlari.SetActive(true);

                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    gecisRoutine = StartCoroutine(OtomatikMenuyeDon(5f));
                    break;
            }
        }

        private void MetinAyarla(string sayac, string baslik, string aciklama, string durum, Color durumRenk)
        {
            if (txtAdimSayaci != null) txtAdimSayaci.text = sayac;
            if (txtBaslik != null) txtBaslik.text = baslik;
            if (txtAciklama != null) txtAciklama.text = aciklama;
            if (txtDurum != null)
            {
                txtDurum.text = durum;
                txtDurum.color = durumRenk;
            }
        }

        private IEnumerator OtomatikMenuyeDon(float bekleme)
        {
            yield return new WaitForSecondsRealtime(bekleme);
            gecisRoutine = null;
            Buton_TutorialBitirAnaMenu();
        }

        private void GorselAyarla(Sprite sprite)
        {
            if (imgKontrolGorseli == null) return;
            if (sprite != null)
            {
                imgKontrolGorseli.sprite = sprite;
                imgKontrolGorseli.enabled = true;
            }
            else
            {
                imgKontrolGorseli.enabled = false;
            }
        }
    }
}