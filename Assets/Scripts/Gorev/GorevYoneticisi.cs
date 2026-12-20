using System.Collections;
using KorNokta.AynaReplay;
using KorNokta.Surus;
using KorNokta.UI;
using TMPro;
using UnityEngine;

namespace KorNokta.Gorev
{
    /// <summary>
    /// Eğitim ve sınav modunda senaryoya ve role göre yola bitiş çizgisi koyar. Kullanıcının aracı çizgiyi
    /// geçince görevi tamamlar: araç yumuşakça durur, kutlama ekranı çıkar, ardından puan kartı açılır.
    /// VRMenuYoneticisi tarafından otomatik eklenir.
    /// </summary>
    public class GorevYoneticisi : MonoBehaviour
    {
        [System.Serializable]
        public struct Bitis
        {
            [Tooltip("Çizginin yol ortasındaki yeri")] public Vector3 konum;
            [Tooltip("Geçiş yönü")] public Vector3 yon;
            public Bitis(Vector3 k, Vector3 y) { konum = k; yon = y; }
        }

        [Header("Bitiş çizgisi yerleri (yol yüzeyi y = 0,2)")]
        [Tooltip("Sağa dönüş, yağmur ve gece: kamyon yan yola döner")] public Bitis kamyonSagaDonus = new Bitis(new Vector3(0f, 0.2f, -64f), Vector3.back);
        [Tooltip("Sağa dönüş, yağmur ve gece: bisikletli düz gider")] public Bitis bisikletDuz = new Bitis(new Vector3(52f, 0.2f, 0f), Vector3.right);
        [Tooltip("Daralma ve kapı açılması: iki araç da batıya gider")] public Bitis batiYonu = new Bitis(new Vector3(92f, 0.2f, 0f), Vector3.left);

        [Header("Kutlama")]
        [Tooltip("Puan kartı açılmadan önce kutlama ekranının süresi (sn)")] public float kutlamaSuresi = 5f;
        [Tooltip("Panelin göze uzaklığı (m)")] public float panelMesafesi = 0.95f;

        const float CizgiGenisligi = 10f, CizgiDerinligi = 1.25f, AsfaltYarisi = 8.3f, DirekKonumu = 8.75f;

        public bool KutlamaVar { get; private set; }

        VRMenuYoneticisi menu;
        FrenGirdisi fren;
        Transform cizgi;
        Material damali, koyu;
        RectTransform panel;
        TMP_Text txtGorev, txtSonuc;
        AudioSource ses;
        bool aktif;
        Bitis hedef;
        float oncekiMesafe;

        void Awake()
        {
            menu = GetComponent<VRMenuYoneticisi>();
            fren = gameObject.AddComponent<FrenGirdisi>();
        }

        void OnEnable()
        {
            CrashReplayManager.OnCrash += KazaOldu;
            if (menu.rolYoneticisi != null)
            {
                menu.rolYoneticisi.RolDegisti += RolDegisti;
                menu.rolYoneticisi.SenaryoSifirlandi += OlcumuYenile;
            }
        }

        void OnDisable()
        {
            CrashReplayManager.OnCrash -= KazaOldu;
            if (menu != null && menu.rolYoneticisi != null)
            {
                menu.rolYoneticisi.RolDegisti -= RolDegisti;
                menu.rolYoneticisi.SenaryoSifirlandi -= OlcumuYenile;
            }
        }

        /// <summary>Senaryo başlarken çağrılır; tutorial'da çizgi konmaz (kendi bitişi var).</summary>
        public void Baslat()
        {
            Durdur();
            if (menu.seciliMod == OyunModu.Tutorial || menu.rolYoneticisi == null) return;
            if (!BitisBul(menu.seciliSenaryo, menu.rolYoneticisi.AktifRol, out hedef)) return;
            if (cizgi == null) CizgiKur();
            cizgi.SetPositionAndRotation(hedef.konum, Quaternion.LookRotation(hedef.yon));
            cizgi.gameObject.SetActive(true);
            aktif = true;
            OlcumuYenile();
        }

        public void Durdur()
        {
            StopAllCoroutines();
            KonfetiTemizle();
            aktif = false;
            KutlamaVar = false;
            if (cizgi != null) cizgi.gameObject.SetActive(false);
            if (panel != null) panel.gameObject.SetActive(false);
        }

        bool BitisBul(SenaryoTuru senaryo, Rol rol, out Bitis b)
        {
            bool kamyon = rol == Rol.KamyonSoforu;
            switch (senaryo)
            {
                case SenaryoTuru.Dooring: b = batiYonu; return !kamyon;   // bu senaryoda kamyon yok
                case SenaryoTuru.DaralmaSeritDegistirme: b = batiYonu; return true;
                default: b = kamyon ? kamyonSagaDonus : bisikletDuz; return true;
            }
        }

        void RolDegisti(Rol yeni)
        {
            if (!aktif) return;
            menu.seciliRol = yeni;   // karne, sürülen role göre çıksın
            Baslat();
        }

        void KazaOldu(CrashInfo _) => aktif = false;   // kaza yapan görevi tamamlayamaz

        void OlcumuYenile()
        {
            // Tutorial dışındaki "R: başa al" ve rol değişimi aracı ışınlar; ışınlanma geçiş sayılmasın
            oncekiMesafe = float.PositiveInfinity;
        }

        // ön tamponun çizgiye uzaklığı: eksi = daha gelmedi
        float CizgiyeUzaklik(AracHareketi arac, out float yanal)
        {
            var kutu = arac.GetComponent<BoxCollider>();
            float on = kutu != null ? kutu.center.z + kutu.size.z * 0.5f : 0f;
            Vector3 fark = arac.transform.position + arac.transform.forward * on - hedef.konum;
            yanal = Mathf.Abs(Vector3.Dot(fark, Vector3.Cross(Vector3.up, hedef.yon)));
            return Vector3.Dot(fark, hedef.yon);
        }

        void Update()
        {
            if (!aktif) return;
            var arac = menu.rolYoneticisi.OyuncuAraci;
            if (arac == null || !arac.isActiveAndEnabled) return;
            float m = CizgiyeUzaklik(arac, out float yanal);
            bool gecti = oncekiMesafe < 0f && m >= 0f && yanal < AsfaltYarisi;
            oncekiMesafe = m;
            if (gecti) StartCoroutine(Tamamla(arac));
        }

        IEnumerator Tamamla(AracHareketi arac)
        {
            aktif = false;
            KutlamaVar = true;

            fren.arac = arac;
            arac.GirdiAyarla(fren);
            var diger = menu.rolYoneticisi.DigerArac;
            if (diger != null) diger.enabled = false;   // arkadan gelen araç duran kullanıcıya çarpmasın
            bool tusTesti = menu.rolYoneticisi.testTuslari;
            menu.rolYoneticisi.testTuslari = false;

            bool gectiMi = true;
            if (menu.scoreManager != null)
            {
                menu.scoreManager.StopTracking();       // puan çizgide kesinleşir
                gectiMi = menu.seciliRol == Rol.KamyonSoforu ? menu.scoreManager.IsTruckPassed() : menu.scoreManager.IsCyclistPassed();
            }
            Debug.Log($"[GÖREV] Tamamlandı -> {menu.seciliSenaryo} | {menu.seciliRol}");

            if (panel == null) PanelKur();
            txtGorev.text = $"{(menu.seciliRol == Rol.KamyonSoforu ? "Kamyon şoförü" : "Bisikletli")} olarak\n\"{menu.SenaryoAdi(menu.seciliSenaryo)}\" görevini bitirdin.";
            txtSonuc.text = gectiMi ? "Tebrikler! Puan kartın geliyor..." : "Ama geçme puanının altında kaldın.\nNedeni puan kartında.";
            panel.gameObject.SetActive(true);
            panel.SetParent(null, true);
            OyunPaneli.OnuneKoy(panel, panelMesafesi);
            panel.SetParent(arac.transform, true);       // araç yavaşlarken panel de onunla gitsin
            ses.Play();
            Titresim.Hepsine(0.5f, 0.3f);
            var konfeti = StartCoroutine(Konfeti(arac.transform));

            yield return new WaitForSeconds(kutlamaSuresi);

            StopCoroutine(konfeti);
            KonfetiTemizle();
            KutlamaVar = false;
            panel.gameObject.SetActive(false);
            cizgi.gameObject.SetActive(false);
            menu.rolYoneticisi.testTuslari = tusTesti;
            menu.PuanKartiniGoster();
        }

        // ---------- Çizgi ----------
        void CizgiKur()
        {
            var sablon = Resources.Load<Material>("KorNokta/Mat_Gorev");
            var doku = new Texture2D(16, 2, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 16; x++)
                for (int y = 0; y < 2; y++)
                    doku.SetPixel(x, y, (x + y) % 2 == 0 ? new Color(0.92f, 0.92f, 0.92f) : new Color(0.03f, 0.03f, 0.03f));
            doku.Apply();
            damali = new Material(sablon);
            damali.SetTexture("_BaseMap", doku);
            damali.SetTexture("_EmissionMap", doku);
            damali.SetColor("_EmissionColor", Color.white * 0.2f);   // gece de seçilsin
            koyu = new Material(sablon);
            koyu.SetColor("_BaseColor", new Color(0.05f, 0.3f, 0.14f));
            koyu.SetColor("_EmissionColor", new Color(0.01f, 0.09f, 0.035f));

            cizgi = new GameObject("Bitis_Cizgisi").transform;
            // yoldaki damalı şerit (şerit boyaları 0,21 m'de; titreme olmasın diye biraz üstünde)
            Parca(PrimitiveType.Quad, "Serit", new Vector3(0f, 0.025f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(CizgiGenisligi, CizgiDerinligi, 1f), damali);
            // uzaktan görünsün diye iki direk ve tabela
            Parca(PrimitiveType.Cube, "Direk_Sol", new Vector3(-DirekKonumu, 3.1f, 0f), Quaternion.identity, new Vector3(0.18f, 6.2f, 0.18f), koyu);
            Parca(PrimitiveType.Cube, "Direk_Sag", new Vector3(DirekKonumu, 3.1f, 0f), Quaternion.identity, new Vector3(0.18f, 6.2f, 0.18f), koyu);
            Parca(PrimitiveType.Cube, "Tabela", new Vector3(0f, 5.75f, 0f), Quaternion.identity, new Vector3(DirekKonumu * 2f, 0.95f, 0.12f), koyu);
            Parca(PrimitiveType.Quad, "Tabela_Damali", new Vector3(0f, 5.2f, -0.07f), Quaternion.identity, new Vector3(DirekKonumu * 2f, 0.25f, 1f), damali);

            var yazi = new GameObject("Yazi").AddComponent<TextMeshPro>();
            yazi.transform.SetParent(cizgi, false);
            yazi.transform.localPosition = new Vector3(0f, 5.8f, -0.08f);
            yazi.rectTransform.sizeDelta = new Vector2(12f, 1f);
            if (menu.txtBaslik != null) yazi.font = menu.txtBaslik.font;
            yazi.fontSize = 8f;
            yazi.fontStyle = FontStyles.Bold;
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.color = Color.white;
            yazi.text = "BİTİŞ";
        }

        void Parca(PrimitiveType tip, string ad, Vector3 konum, Quaternion donus, Vector3 olcek, Material mat)
        {
            var g = GameObject.CreatePrimitive(tip);
            g.name = ad;
            var c = g.GetComponent<Collider>();
            c.enabled = false;   // araç bitiş çizgisine "çarpmasın"
            Destroy(c);
            g.transform.SetParent(cizgi, false);
            g.transform.localPosition = konum;
            g.transform.localRotation = donus;
            g.transform.localScale = olcek;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ---------- Kutlama ----------
        void PanelKur()
        {
            panel = OyunPaneli.Olustur("Gorev_Tamamlandi_Paneli", menu, new Vector2(700f, 380f), 0.0011f);
            OyunPaneli.Yazi(panel, menu, "GÖREV TAMAMLANDI", 125f, 70f, 50f, OyunPaneli.Yesil, true);
            txtGorev = OyunPaneli.Yazi(panel, menu, "", 20f, 110f, 34f, OyunPaneli.Koyu);
            txtSonuc = OyunPaneli.Yazi(panel, menu, "", -110f, 90f, 30f, OyunPaneli.Koyu);
            OyunPaneli.HepUstte(panel);

            ses = gameObject.AddComponent<AudioSource>();
            ses.playOnAwake = false;
            ses.spatialBlend = 0f;
            ses.volume = 0.5f;
            ses.clip = KutlamaSesi();
        }

        // ses dosyası gerektirmeyen kısa, yükselen dört nota
        static AudioClip KutlamaSesi()
        {
            const int hz = 44100;
            float[] notalar = { 523.25f, 659.25f, 783.99f, 1046.5f };
            var veri = new float[(int)(hz * 1.4f)];
            for (int n = 0; n < notalar.Length; n++)
            {
                int bas = (int)(hz * 0.14f * n);
                for (int i = bas; i < veri.Length; i++)
                {
                    float t = (i - bas) / (float)hz;
                    veri[i] += 0.22f * Mathf.Sin(2f * Mathf.PI * notalar[n] * t) * Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 4f);
                }
            }
            var c = AudioClip.Create("Kutlama", veri.Length, 1, hz, false);
            c.SetData(veri, 0);
            return c;
        }

        Transform konfetiKoku;

        // aracın önünde, camın dışında dökülen renkli kâğıtlar
        IEnumerator Konfeti(Transform arac)
        {
            const int adet = 70;
            KonfetiTemizle();
            konfetiKoku = new GameObject("Konfeti").transform;
            konfetiKoku.SetParent(arac, false);

            Color[] renkler = { new Color(0.95f, 0.25f, 0.25f), new Color(1f, 0.78f, 0.15f), new Color(0.2f, 0.75f, 0.35f), new Color(0.2f, 0.55f, 0.95f), new Color(0.75f, 0.35f, 0.9f) };
            var sablon = Resources.Load<Material>("KorNokta/Mat_Gorev");
            var mats = new Material[renkler.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = new Material(sablon);
                mats[i].SetColor("_BaseColor", renkler[i]);
                mats[i].SetColor("_EmissionColor", renkler[i] * 0.35f);   // gece de seçilsin
            }

            var kutu = arac.GetComponent<BoxCollider>();
            float on = (kutu != null ? kutu.center.z + kutu.size.z * 0.5f : 1f) + 1.5f;
            var t = new Transform[adet];
            var hiz = new Vector3[adet];
            var donus = new Vector3[adet];
            for (int i = 0; i < adet; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var c = g.GetComponent<Collider>(); c.enabled = false; Destroy(c);
                var r = g.GetComponent<MeshRenderer>();
                r.sharedMaterial = mats[i % mats.Length];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t[i] = g.transform;
                t[i].SetParent(konfetiKoku, false);
                t[i].localScale = new Vector3(0.13f, 0.08f, 0.008f);
                t[i].localPosition = new Vector3(Random.Range(-4f, 4f), Random.Range(4f, 9f), on + Random.Range(0f, 5f));
                t[i].localRotation = Random.rotation;
                hiz[i] = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-1.9f, -1.1f), Random.Range(-0.2f, 0.2f));
                donus[i] = Random.insideUnitSphere * 360f;
            }
            while (true)
            {
                for (int i = 0; i < adet; i++)
                {
                    if (t[i].localPosition.y < 0.05f) continue;   // yere indi
                    t[i].localPosition += hiz[i] * Time.deltaTime;
                    t[i].Rotate(donus[i] * Time.deltaTime, Space.Self);
                }
                yield return null;
            }
        }

        void KonfetiTemizle()
        {
            if (konfetiKoku == null) return;
            var gorulen = new System.Collections.Generic.HashSet<Material>();
            foreach (var r in konfetiKoku.GetComponentsInChildren<MeshRenderer>())
                if (gorulen.Add(r.sharedMaterial)) Destroy(r.sharedMaterial);
            Destroy(konfetiKoku.gameObject);
            konfetiKoku = null;
        }
    }
}
