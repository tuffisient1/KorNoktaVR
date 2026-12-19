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
        SagSinyalYak,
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

        [Header("Panel Konumları (Rol Bazlı)")]
        public Transform tutorialCanvas;
        public Transform kamyonPanelNoktasi;
        public Transform bisikletPanelNoktasi;

        [Header("UI Metinleri")]
        public TMP_Text txtAdimSayaci;
        public TMP_Text txtBaslik;
        public TMP_Text txtAciklama;
        public TMP_Text txtDurum;

        [Header("Durum Renkleri (Açık Panel İçin)")]
        public Color renkBekleniyor = new Color32(51, 65, 85, 255);
        public Color renkAynadaTut = new Color32(180, 83, 9, 255);
        public Color renkTamamlandi = new Color32(21, 128, 61, 255);

        [Header("Görsel İpuçları")]
        public Image imgKontrolGorseli;
        public Sprite spriteGaz;
        public Sprite spriteFren;
        public Sprite spriteDireksiyon;
        public Sprite spriteSinyal;
        public Sprite spriteAyna;
        public Sprite spriteGidon;

        [Header("Bitince Açılacak Butonlar (Opsiyonel)")]
        public GameObject objBitisButonlari;

        [Header("Hedef Eşikler (Kamyon)")]
        public float gazHedefHizKmh = 10f;
        public float frenHedefHizKmh = 1f;
        public float direksiyonHedefAci = 6f;
        public float aynaBakisAcisi = 25f;
        public float aynaBakisSuresi = 0.5f;
        public float adimGecisBekleme = 1.2f;

        [Header("Hedef Eşikler (Bisiklet)")]
        public float bisikletGazHedefHizKmh = 8f;
        public float bisikletFrenHedefHizKmh = 1f;
        public float bisikletDireksiyonHedefAci = 6f;

        [Header("Meta Quest 2 Tuş Açıklamaları (Kamyon)")]
        [TextArea] public string gazAciklamasi = "Sağ kol: Sağ Tetik (Trigger) ile gaz verip hızlan.\n(PC test: W)";
        [TextArea] public string frenAciklamasi = "Sol kol: Sol Tetik (Trigger) ile fren yapıp dur.\n(PC test: S veya Boşluk)";
        [TextArea] public string direksiyonAciklamasi = "Bir elle direksiyonu kavrayıp (Grip) çevirirken diğer elle Sağ Tetik ile hafifçe gaz ver.\n(PC test: W + A/D)";
        [TextArea] public string sinyalAciklamasi = "Sol kol: Analog çubuğu sağa iterek sağ sinyali yak.\n(PC test: E)";
        [TextArea] public string aynaAciklamasi = "Başını sağ yan aynaya çevirip kör noktayı kontrol et.\n(PC test: Fareyle sürükle)";

        [Header("Meta Quest 2 Tuş Açıklamaları (Bisiklet)")]
        [TextArea] public string bisikletGazAciklamasi = "Sağ kol: Sağ Tetik (Trigger) ile hızlan.\n(PC test: W)";
        [TextArea] public string bisikletFrenAciklamasi = "Sol kol: Sol Tetik (Trigger) ile fren yapıp dur.\n(PC test: S veya Boşluk)";
        [TextArea] public string bisikletDireksiyonAciklamasi = "Bir elle gidonu kavrayıp (Grip) çevirirken diğer elle Sağ Tetik ile hafifçe hızlan.\n(PC test: W + A/D)";

        private TutorialAdim aktifAdim = TutorialAdim.GazVer;
        private Rol aktifRol = Rol.KamyonSoforu;
        private bool tutorialAktif = false;
        private bool gecisYapiliyor = false;
        private float baslangicYaw = 0f;
        private float aynaSayac = 0f;
        private AracHareketi aktifArac;
        private SinyalSistemi sinyalSistemi;
        private Coroutine gecisRoutine;
        private GameObject gizlenenAracObjesi;

        private void Awake()
        {
            if (panelTutorial != null)
                panelTutorial.SetActive(false);
        }

        public void TutorialBaslat() => KamyonTutorialBaslat();

        public void KamyonTutorialBaslat() => RolTutorialBaslat(Rol.KamyonSoforu);

        public void BisikletTutorialBaslat() => RolTutorialBaslat(Rol.Bisikletli);

        private void RolTutorialBaslat(Rol rol)
        {
            aktifRol = rol;
            DigerAraciGoster();

            if (sinyalSistemi != null)
                sinyalSistemi.Ac(SinyalYonu.Yok);

            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            if (rolYoneticisi != null)
            {
                rolYoneticisi.digerAracKilitli = true;
                if (rolYoneticisi.AktifRol != rol)
                    rolYoneticisi.RolSec(rol);
            }

            AracReferanslariniGuncelle();

            if (gecisRoutine != null)
            {
                StopCoroutine(gecisRoutine);
                gecisRoutine = null;
            }

            tutorialAktif = true;
            gecisYapiliyor = false;
            aynaSayac = 0f;

            PanelKonumunuGuncelle(rol);
            DigerAraciGizle(rol);

            if (panelTutorial != null)
                panelTutorial.SetActive(true);

            if (objBitisButonlari != null)
                objBitisButonlari.SetActive(false);

            AdimaGec(TutorialAdim.GazVer);
        }

        private void AracReferanslariniGuncelle()
        {
            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            if (rolYoneticisi == null)
            {
                aktifArac = null;
                sinyalSistemi = null;
                return;
            }

            var aktifBaglanti = aktifRol == Rol.KamyonSoforu ? rolYoneticisi.kamyon : rolYoneticisi.bisiklet;
            aktifArac = aktifBaglanti != null ? aktifBaglanti.arac : null;
            sinyalSistemi = aktifArac != null ? aktifArac.GetComponent<SinyalSistemi>() : null;
        }

        public void TutorialDurdur()
        {
            tutorialAktif = false;
            gecisYapiliyor = false;

            if (sinyalSistemi != null)
                sinyalSistemi.Ac(SinyalYonu.Yok);

            DigerAraciGoster();

            if (rolYoneticisi == null) rolYoneticisi = RolYoneticisi.Ornek;
            if (rolYoneticisi != null)
                rolYoneticisi.digerAracKilitli = false;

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

            if (aktifArac == null)
            {
                AracReferanslariniGuncelle();
                if (aktifArac == null) return;
            }

            bool kamyonMu = aktifRol == Rol.KamyonSoforu;
            float gazEsik = kamyonMu ? gazHedefHizKmh : bisikletGazHedefHizKmh;
            float frenEsik = kamyonMu ? frenHedefHizKmh : bisikletFrenHedefHizKmh;
            float direksiyonEsik = kamyonMu ? direksiyonHedefAci : bisikletDireksiyonHedefAci;

            switch (aktifAdim)
            {
                case TutorialAdim.GazVer:
                    if (aktifArac.Hiz * 3.6f >= gazEsik)
                        AdimiTamamla(TutorialAdim.FrenYap);
                    break;

                case TutorialAdim.FrenYap:
                    if (Mathf.Abs(aktifArac.Hiz) * 3.6f <= frenEsik)
                        AdimiTamamla(TutorialAdim.DireksiyonKullan);
                    break;

                case TutorialAdim.DireksiyonKullan:
                    float fark = Mathf.Abs(Mathf.DeltaAngle(baslangicYaw, aktifArac.transform.eulerAngles.y));
                    if (fark >= direksiyonEsik)
                        AdimiTamamla(kamyonMu ? TutorialAdim.SagSinyalYak : TutorialAdim.Tamamlandi);
                    break;

                case TutorialAdim.SagSinyalYak:
                    if (sinyalSistemi == null && aktifArac != null)
                        sinyalSistemi = aktifArac.GetComponent<SinyalSistemi>();

                    if (sinyalSistemi != null && sinyalSistemi.AktifYon == SinyalYonu.Sag)
                        AdimiTamamla(TutorialAdim.SagAynayaBak);
                    break;

                case TutorialAdim.SagAynayaBak:
                    if (SagAynayaBakiyorMu())
                    {
                        aynaSayac += Time.deltaTime;
                        if (txtDurum != null)
                        {
                            txtDurum.text = "Aynada tut...";
                            txtDurum.color = renkAynadaTut;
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
                            txtDurum.color = renkBekleniyor;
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
            if (cam == null || aktifArac == null) return false;

            Vector3 bakisYatay = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (bakisYatay.sqrMagnitude < 0.001f) return false;

            Vector3 aracYatay = Vector3.ProjectOnPlane(aktifArac.transform.forward, Vector3.up);
            float sagAci = aracYatay.sqrMagnitude > 0.001f
                ? Vector3.SignedAngle(aracYatay, bakisYatay, Vector3.up)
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
                txtDurum.color = renkTamamlandi;
            }

            yield return new WaitForSecondsRealtime(adimGecisBekleme);

            gecisYapiliyor = false;
            AdimaGec(sonraki);
        }

        private void AdimaGec(TutorialAdim adim)
        {
            aktifAdim = adim;
            aynaSayac = 0f;

            bool kamyonMu = aktifRol == Rol.KamyonSoforu;
            string toplam = kamyonMu ? "5" : "3";

            switch (adim)
            {
                case TutorialAdim.GazVer:
                    MetinAyarla(
                        $"Adım 1 / {toplam}",
                        kamyonMu ? "Gaz Verme" : "Hızlanma",
                        kamyonMu ? gazAciklamasi : bisikletGazAciklamasi,
                        "Bekleniyor...",
                        renkBekleniyor
                    );
                    GorselAyarla(spriteGaz);
                    break;

                case TutorialAdim.FrenYap:
                    MetinAyarla(
                        $"Adım 2 / {toplam}",
                        "Fren Yapma",
                        kamyonMu ? frenAciklamasi : bisikletFrenAciklamasi,
                        "Bekleniyor...",
                        renkBekleniyor
                    );
                    GorselAyarla(spriteFren);
                    break;

                case TutorialAdim.DireksiyonKullan:
                    if (aktifArac != null) baslangicYaw = aktifArac.transform.eulerAngles.y;
                    MetinAyarla(
                        $"Adım 3 / {toplam}",
                        kamyonMu ? "Direksiyon Kontrolü" : "Gidon Kontrolü",
                        kamyonMu ? direksiyonAciklamasi : bisikletDireksiyonAciklamasi,
                        "Bekleniyor...",
                        renkBekleniyor
                    );
                    GorselAyarla(kamyonMu ? spriteDireksiyon : spriteGidon);
                    break;

                case TutorialAdim.SagSinyalYak:
                    if (sinyalSistemi == null && aktifArac != null)
                        sinyalSistemi = aktifArac.GetComponent<SinyalSistemi>();

                    if (sinyalSistemi != null)
                        sinyalSistemi.Ac(SinyalYonu.Yok);
                    else
                        Debug.LogWarning("[TutorialYoneticisi] Kamyonda SinyalSistemi bulunamadı.");

                    MetinAyarla(
                        "Adım 4 / 5",
                        "Sağ Sinyal Yak",
                        sinyalAciklamasi,
                        "Bekleniyor...",
                        renkBekleniyor
                    );
                    GorselAyarla(spriteSinyal);
                    break;

                case TutorialAdim.SagAynayaBak:
                    MetinAyarla(
                        "Adım 5 / 5",
                        "Sağ Aynaya Bak",
                        aynaAciklamasi,
                        "Bekleniyor...",
                        renkBekleniyor
                    );
                    GorselAyarla(spriteAyna);
                    break;

                case TutorialAdim.Tamamlandi:
                    MetinAyarla(
                        "Tamamlandı",
                        "Tebrikler!",
                        "Kontrolleri tamamladın.",
                        "Hazırsın",
                        renkTamamlandi
                    );
                    GorselAyarla(null);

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
                imgKontrolGorseli.sprite = null;
                imgKontrolGorseli.enabled = false;
            }
        }

        private void PanelKonumunuGuncelle(Rol rol)
        {
            Transform hedef = rol == Rol.KamyonSoforu ? kamyonPanelNoktasi : bisikletPanelNoktasi;
            if (hedef == null) return;

            Transform canvasTransform = tutorialCanvas;
            if (canvasTransform == null && panelTutorial != null)
            {
                Canvas c = panelTutorial.GetComponentInParent<Canvas>(true);
                if (c != null) canvasTransform = c.transform;
            }

            if (canvasTransform == null) return;

            canvasTransform.SetParent(hedef, false);
            canvasTransform.localPosition = Vector3.zero;
            canvasTransform.localRotation = Quaternion.identity;
        }

        private void DigerAraciGizle(Rol rol)
        {
            if (rolYoneticisi == null) return;
            var digerBaglanti = rol == Rol.KamyonSoforu ? rolYoneticisi.bisiklet : rolYoneticisi.kamyon;
            if (digerBaglanti == null || digerBaglanti.arac == null) return;

            GameObject hedefObj = digerBaglanti.arac.gameObject;

            // Güvenlik: Tutorial_Canvas, panel veya VR kamera gizlenecek aracın altındaysa gizleme
            if (transform.IsChildOf(hedefObj.transform) ||
                (tutorialCanvas != null && tutorialCanvas.IsChildOf(hedefObj.transform)) ||
                (panelTutorial != null && panelTutorial.transform.IsChildOf(hedefObj.transform)) ||
                (rolYoneticisi.xrOrigin != null && rolYoneticisi.xrOrigin.IsChildOf(hedefObj.transform)))
            {
                Debug.LogWarning($"[TutorialYoneticisi] {hedefObj.name} gizlenemedi; panel veya kamera onun altında.");
                return;
            }

            if (digerBaglanti.otomatik != null) digerBaglanti.otomatik.Sifirla();
            digerBaglanti.arac.Sifirla();

            hedefObj.SetActive(false);
            gizlenenAracObjesi = hedefObj;
        }

        private void DigerAraciGoster()
        {
            if (gizlenenAracObjesi != null)
            {
                gizlenenAracObjesi.SetActive(true);
                gizlenenAracObjesi = null;
            }
        }
    }
}