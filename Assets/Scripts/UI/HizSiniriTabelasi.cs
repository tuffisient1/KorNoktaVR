using System;
using UnityEngine;

namespace KorNokta.Gorunum
{
    /// <summary>
    /// Prosedürel kamyon ve bisiklet hız sınırı tabelası.
    /// PNG dokusu ve .mat materyallerini Assets/Materials/HizSiniriTabelasi/ altına
    /// gerçek asset olarak kaydeder; Play geçişinde ve APK/EXE buildlerinde bozulmaz.
    /// </summary>
    [ExecuteAlways]
    public class HizSiniriTabelasi : MonoBehaviour
    {
        [Header("Hız Sınırları")]
        [Range(5, 130)] public int kamyonHizSiniri = 30;
        [Range(5, 130)] public int bisikletHizSiniri = 15;
        [Tooltip("Gerçek Türk tabelası görünümü için boş bırakabilirsin")]
        public string altBirimMetni = "km/h";

        [Header("Opsiyonel Özel Görseller (Boşsa Dahili Piktogram Kullanılır)")]
        public Texture2D kamyonGorseli;
        public Texture2D bisikletGorseli;

        [Header("Fiziksel Ölçüler & Seçenekler")]
        [Range(2.0f, 4.0f)] public float direkYuksekligi = 2.85f;
        [Tooltip("Açıkken tabelanın arka yüzünde de aynı işaret görünür")]
        public bool ciftYonlu = false;
        [Tooltip("Açıkken direğe fiziksel çarpışma eklenir")]
        public bool carpismali = false;

        [Header("Gece Görünürlüğü")]
        [Tooltip("Gece senaryosunda okunabilirlik için hafif geri yansıtma parlaklığı (0 = kapalı)")]
        [Range(0f, 0.35f)] public float geceParlama = 0.12f;

        [Header("Kayıtlı Assetler (Otomatik Doldurulur)")]
        public Texture2D kayitliYuzeyDokusu;
        public Material kayitliYuzeyMat;
        public Material kayitliDirekMat;
        public Material kayitliBetonMat;
        public Material kayitliGovdeMat;

        private const string KokAd = "_TabelaModel";
        private const string KayitKlasoru = "Assets/Materials/HizSiniriTabelasi";
        private const int DokuGenislik = 640;
        private const int DokuYukseklik = 1024;
        private const float LevhaGenislik = 0.78f;
        private const float LevhaYukseklik = 1.248f; // 640:1024 oranı -> esneme yok

        // Sadece asset kaydedilmemişse geçici önizleme için kullanılır
        private Texture2D geciciDokusu;
        private Material geciciYuzeyMat;
        private Material geciciDirekMat;
        private Material geciciBetonMat;
        private Material geciciGovdeMat;

        private bool durumHazir = false;
        private int sonKamyon = -1;
        private int sonBisiklet = -1;
        private string sonBirim = "";
        private Texture2D sonKamyonGorsel;
        private Texture2D sonBisikletGorsel;
        private float sonYukseklik = -1f;
        private bool sonCiftYonlu = false;
        private bool sonCarpismali = false;
        private float sonParlama = -1f;

        private void Reset()
        {
            TabelayiOlustur();
        }

        private void OnEnable()
        {
            Transform kok = transform.Find(KokAd);
            if (kok == null)
            {
                if (Application.isPlaying)
                    TabelayiOlustur();
                else
                    DurumuKaydet();
            }
            else
            {
                MateryalleriBagla(kok);
            }
        }

        private void Start()
        {
            Transform kok = transform.Find(KokAd);
            if (kok == null)
                TabelayiOlustur();
            else
                MateryalleriBagla(kok);
        }

        private void Update()
        {
            Transform kok = transform.Find(KokAd);
            if (kok == null) return;

            if (!durumHazir)
            {
                DurumuKaydet();
                return;
            }

            // Play modunda kayıtlı assetler zaten bağlıysa Update içinde işlem yapma
            if (Application.isPlaying && KayitliSetTam())
                return;

            bool geometriDegisti = !Mathf.Approximately(sonYukseklik, direkYuksekligi)
                                   || sonCiftYonlu != ciftYonlu
                                   || sonCarpismali != carpismali;

            bool gorselDegisti = sonKamyon != kamyonHizSiniri
                                 || sonBisiklet != bisikletHizSiniri
                                 || !string.Equals(sonBirim, altBirimMetni, StringComparison.Ordinal)
                                 || sonKamyonGorsel != kamyonGorseli
                                 || sonBisikletGorsel != bisikletGorseli
                                 || !Mathf.Approximately(sonParlama, geceParlama);

            if (geometriDegisti)
            {
                TabelayiOlustur();
            }
            else if (gorselDegisti)
            {
                if (kayitliYuzeyMat == null)
                {
                    GeciciMateryalleriYenile(kok);
                }
                else
                {
                    DurumuKaydet();
                    if (!Application.isPlaying)
                        Debug.Log("[HizSiniriTabelasi] Değişikliği PNG/Material assetlerine işlemek için Inspector'daki ⋮ menüsünden 'Asset Olarak Kaydet (PNG + Material)' çalıştır.", this);
                }
            }
        }

        private void OnDestroy()
        {
            GeciciKaynaklariTemizle();
        }

        [ContextMenu("Tabelayı Oluştur / Yenile")]
        public void TabelayiOlustur()
        {
            Transform eskiKok = transform.Find(KokAd);
            if (eskiKok != null)
            {
                // Play modunda Destroy kare sonuna ertelendiği için yeni kökle karışmasın
                eskiKok.name = "_TabelaModel_Siliniyor";
                eskiKok.gameObject.SetActive(false);
                GeciciSil(eskiKok.gameObject);
            }

            GameObject kok = new GameObject(KokAd);
            kok.transform.SetParent(transform, false);

            // Beton taban (y: 0 -> 0.12)
            GameObject taban = ParcaOlustur("Taban", PrimitiveType.Cylinder, kok.transform, false);
            taban.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            taban.transform.localScale = new Vector3(0.30f, 0.06f, 0.30f);

            // Galvaniz çelik direk (y: 0.06 -> direkYuksekligi)
            float direkBoy = Mathf.Max(1.6f, direkYuksekligi - 0.06f);
            GameObject direk = ParcaOlustur("Direk", PrimitiveType.Cylinder, kok.transform, carpismali);
            direk.transform.localPosition = new Vector3(0f, 0.06f + direkBoy * 0.5f, 0f);
            direk.transform.localScale = new Vector3(0.075f, direkBoy * 0.5f, 0.075f);

            // Direk üst kapağı
            GameObject kapak = ParcaOlustur("Direk_Kapak", PrimitiveType.Cylinder, kok.transform, false);
            kapak.transform.localPosition = new Vector3(0f, direkYuksekligi + 0.01f, 0f);
            kapak.transform.localScale = new Vector3(0.086f, 0.012f, 0.086f);

            float levhaMerkezY = direkYuksekligi - (LevhaYukseklik * 0.5f) - 0.04f;

            // Arka alüminyum taşıyıcı plaka ve kelepçeler (ön yüzü -0.062)
            GameObject govdeOn = ParcaOlustur("Tabela_Govde_On", PrimitiveType.Cube, kok.transform, false);
            govdeOn.transform.localPosition = new Vector3(0f, levhaMerkezY, -0.050f);
            govdeOn.transform.localScale = new Vector3(LevhaGenislik + 0.022f, LevhaYukseklik + 0.022f, 0.024f);

            float kelepceUstY = levhaMerkezY + LevhaYukseklik * 0.25f;
            float kelepceAltY = levhaMerkezY - LevhaYukseklik * 0.25f;

            GameObject kelepceUst = ParcaOlustur("Kelepce_Ust", PrimitiveType.Cube, kok.transform, false);
            kelepceUst.transform.localPosition = new Vector3(0f, kelepceUstY, ciftYonlu ? 0f : -0.008f);
            kelepceUst.transform.localScale = new Vector3(0.11f, 0.055f, ciftYonlu ? 0.095f : 0.090f);

            GameObject kelepceAlt = ParcaOlustur("Kelepce_Alt", PrimitiveType.Cube, kok.transform, false);
            kelepceAlt.transform.localPosition = new Vector3(0f, kelepceAltY, ciftYonlu ? 0f : -0.008f);
            kelepceAlt.transform.localScale = new Vector3(0.11f, 0.055f, ciftYonlu ? 0.095f : 0.090f);

            // Ön işaret yüzeyi (gövdeden 6 mm önde)
            GameObject yuzeyOn = ParcaOlustur("Yuzey_On", PrimitiveType.Quad, kok.transform, false);
            yuzeyOn.transform.localPosition = new Vector3(0f, levhaMerkezY, -0.068f);
            yuzeyOn.transform.localRotation = Quaternion.identity;
            yuzeyOn.transform.localScale = new Vector3(LevhaGenislik, LevhaYukseklik, 1f);

            if (ciftYonlu)
            {
                GameObject govdeArka = ParcaOlustur("Tabela_Govde_Arka", PrimitiveType.Cube, kok.transform, false);
                govdeArka.transform.localPosition = new Vector3(0f, levhaMerkezY, 0.050f);
                govdeArka.transform.localScale = new Vector3(LevhaGenislik + 0.022f, LevhaYukseklik + 0.022f, 0.024f);

                GameObject yuzeyArka = ParcaOlustur("Yuzey_Arka", PrimitiveType.Quad, kok.transform, false);
                yuzeyArka.transform.localPosition = new Vector3(0f, levhaMerkezY, 0.068f);
                yuzeyArka.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                yuzeyArka.transform.localScale = new Vector3(LevhaGenislik, LevhaYukseklik, 1f);
            }

            MateryalleriBagla(kok.transform);
        }

        private bool KayitliSetTam()
        {
            return kayitliYuzeyMat != null
                && kayitliDirekMat != null
                && kayitliBetonMat != null
                && kayitliGovdeMat != null;
        }

        private void MateryalleriBagla(Transform kok)
        {
            if (kok == null) return;

            if (KayitliSetTam())
            {
                GeciciKaynaklariTemizle();
                TumMateryalleriAta(kok, kayitliBetonMat, kayitliDirekMat, kayitliGovdeMat, kayitliYuzeyMat);
                DurumuKaydet();
            }
            else
            {
                GeciciMateryalleriYenile(kok);
            }
        }

        private void GeciciMateryalleriYenile(Transform kok)
        {
            if (kok == null) return;

            GeciciKaynaklariTemizle();

            Shader shader = UygunShaderBul();

            if (kayitliBetonMat == null)
                geciciBetonMat = MateryalYap(shader, new Color(0.55f, 0.56f, 0.58f), 0f, 0.14f, null, 0f, "Tabela_Beton", false);
            if (kayitliDirekMat == null)
                geciciDirekMat = MateryalYap(shader, new Color(0.62f, 0.65f, 0.69f), 0.72f, 0.46f, null, 0f, "Tabela_Direk", false);
            if (kayitliGovdeMat == null)
                geciciGovdeMat = MateryalYap(shader, new Color(0.24f, 0.27f, 0.30f), 0.55f, 0.32f, null, 0f, "Tabela_Govde", false);
            if (kayitliYuzeyMat == null)
            {
                geciciDokusu = TabelaDokusuOlustur();
                geciciYuzeyMat = MateryalYap(shader, Color.white, 0.05f, 0.30f, geciciDokusu, geceParlama, "Tabela_Yuzey", true);
            }

            TumMateryalleriAta(
                kok,
                kayitliBetonMat != null ? kayitliBetonMat : geciciBetonMat,
                kayitliDirekMat != null ? kayitliDirekMat : geciciDirekMat,
                kayitliGovdeMat != null ? kayitliGovdeMat : geciciGovdeMat,
                kayitliYuzeyMat != null ? kayitliYuzeyMat : geciciYuzeyMat);

            DurumuKaydet();
        }

        private void TumMateryalleriAta(Transform kok, Material beton, Material direk, Material govde, Material yuzey)
        {
            MateryalAta(kok, "Taban", beton);
            MateryalAta(kok, "Direk", direk);
            MateryalAta(kok, "Direk_Kapak", direk);
            MateryalAta(kok, "Tabela_Govde_On", govde);
            MateryalAta(kok, "Tabela_Govde_Arka", govde);
            MateryalAta(kok, "Kelepce_Ust", govde);
            MateryalAta(kok, "Kelepce_Alt", govde);
            MateryalAta(kok, "Yuzey_On", yuzey);
            MateryalAta(kok, "Yuzey_Arka", yuzey);
        }

        private void DurumuKaydet()
        {
            durumHazir = true;
            sonKamyon = kamyonHizSiniri;
            sonBisiklet = bisikletHizSiniri;
            sonBirim = altBirimMetni;
            sonKamyonGorsel = kamyonGorseli;
            sonBisikletGorsel = bisikletGorseli;
            sonYukseklik = direkYuksekligi;
            sonCiftYonlu = ciftYonlu;
            sonCarpismali = carpismali;
            sonParlama = geceParlama;
        }

        private GameObject ParcaOlustur(string ad, PrimitiveType tip, Transform ebeveyn, bool colliderKalsin)
        {
            GameObject go = GameObject.CreatePrimitive(tip);
            go.name = ad;
            go.transform.SetParent(ebeveyn, false);
            if (!colliderKalsin)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) GeciciSil(col);
            }
            return go;
        }

        private void MateryalAta(Transform kok, string parcaAdi, Material mat)
        {
            if (mat == null) return;
            Transform t = kok.Find(parcaAdi);
            if (t == null) return;
            MeshRenderer r = t.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private Shader UygunShaderBul()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;
            s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s != null) return s;
            s = Shader.Find("Standard");
            if (s != null) return s;
            return Shader.Find("Sprites/Default");
        }

        private Material MateryalYap(Shader shader, Color renk, float metalik, float puruzsuzluk,
            Texture2D doku, float parlama, string ad, bool ciftTarafli)
        {
            Material m = new Material(shader) { name = ad };

            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
            if (ciftTarafli && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // Render Face: Both
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", renk);
            if (m.HasProperty("_Color")) m.SetColor("_Color", renk);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metalik);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", puruzsuzluk);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", puruzsuzluk);

            if (doku != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", doku);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", doku);
                m.mainTexture = doku;
            }

            if (parlama > 0.001f && doku != null && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", Color.white * parlama);
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", doku);
            }

            return m;
        }

        private void GeciciKaynaklariTemizle()
        {
            GeciciSil(geciciDokusu);
            GeciciSil(geciciYuzeyMat);
            GeciciSil(geciciDirekMat);
            GeciciSil(geciciBetonMat);
            GeciciSil(geciciGovdeMat);
            geciciDokusu = null;
            geciciYuzeyMat = geciciDirekMat = geciciBetonMat = geciciGovdeMat = null;
        }

        private static void GeciciSil(UnityEngine.Object obj)
        {
            if (obj == null) return;
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.Contains(obj)) return;
#endif
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        // ==================== PROSEDÜREL TABELA DOKUSU ====================

        private Texture2D TabelaDokusuOlustur()
        {
            const int W = DokuGenislik;
            const int H = DokuYukseklik;
            Color32[] px = new Color32[W * H];

            Color32 disMetal = new Color32(56, 62, 70, 255);
            Color32 koyuCerceve = new Color32(28, 32, 36, 255);
            Color32 arkaBeyaz = new Color32(244, 244, 242, 255);
            Color32 inceGri = new Color32(190, 196, 204, 255);
            Color32 ayracGri = new Color32(60, 66, 74, 255);
            Color32 trafikKirmizi = new Color32(206, 26, 28, 255);
            Color32 yaziKoyu = new Color32(22, 25, 29, 255);
            Color32 safBeyaz = new Color32(252, 252, 252, 255);

            float hx = W * 0.5f - 6f;
            float hy = H * 0.5f - 6f;
            for (int y = 0; y < H; y++)
            {
                int row = y * W;
                for (int x = 0; x < W; x++)
                {
                    float d = RoundedRectSDF(x + 0.5f, y + 0.5f, W * 0.5f, H * 0.5f, hx, hy, 44f);
                    Color32 c = disMetal;
                    c = RenkKaristir(c, koyuCerceve, Mathf.Clamp01(0.6f - d));
                    c = RenkKaristir(c, arkaBeyaz, Mathf.Clamp01(0.6f - (d + 14f)));
                    float icCizgi = Mathf.Clamp01(1.3f - Mathf.Abs(d + 25f));
                    c = RenkKaristir(c, inceGri, icCizgi * 0.85f);
                    px[row + x] = c;
                }
            }

            for (int y = 508; y <= 516; y++)
                for (int x = 48; x <= W - 48; x++)
                    px[y * W + x] = ayracGri;

            // --- ÜST BÖLÜM: KAMYON PİKTOGRAMI + HIZ ---
            float kamyonW = 270f, kamyonH = 132f;
            float kamyonX = (W - kamyonW) * 0.5f;
            float kamyonY = 838f;
            if (kamyonGorseli != null)
                GorselBlokCiz(px, W, H, kamyonGorseli, kamyonX - 18f, kamyonY - 6f, kamyonW + 36f, kamyonH + 12f);
            else
                KamyonPiktogramCiz(px, W, H, kamyonX, kamyonY, kamyonW, kamyonH, yaziKoyu, arkaBeyaz);

            HizDairesiCiz(px, W, H, W * 0.5f, 674f, 136f, 104f, kamyonHizSiniri.ToString(), altBirimMetni,
                trafikKirmizi, safBeyaz, yaziKoyu);

            // --- ALT BÖLÜM: BİSİKLET PİKTOGRAMI + HIZ ---
            float bisikletW = 236f, bisikletH = 132f;
            float bisikletX = (W - bisikletW) * 0.5f;
            float bisikletY = 342f;
            if (bisikletGorseli != null)
                GorselBlokCiz(px, W, H, bisikletGorseli, bisikletX - 18f, bisikletY - 6f, bisikletW + 36f, bisikletH + 12f);
            else
                BisikletPiktogramCiz(px, W, H, bisikletX, bisikletY, bisikletW, bisikletH, yaziKoyu);

            HizDairesiCiz(px, W, H, W * 0.5f, 178f, 136f, 104f, bisikletHizSiniri.ToString(), altBirimMetni,
                trafikKirmizi, safBeyaz, yaziKoyu);

            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, true)
            {
                name = $"HizTabela_{kamyonHizSiniri}_{bisikletHizSiniri}_Doku",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        private void GorselBlokCiz(Color32[] px, int W, int H, Texture2D kaynak, float x0, float y0, float w, float h)
        {
            if (kaynak == null || kaynak.width <= 0 || kaynak.height <= 0) return;

            int hedefW = Mathf.Max(1, Mathf.RoundToInt(w));
            int hedefH = Mathf.Max(1, Mathf.RoundToInt(h));

            float kaynakOran = (float)kaynak.width / kaynak.height;
            float kutuOran = (float)hedefW / hedefH;
            int cizW, cizH;
            if (kaynakOran >= kutuOran)
            {
                cizW = hedefW;
                cizH = Mathf.Max(1, Mathf.RoundToInt(hedefW / kaynakOran));
            }
            else
            {
                cizH = hedefH;
                cizW = Mathf.Max(1, Mathf.RoundToInt(hedefH * kaynakOran));
            }

            RenderTextureReadWrite rw = QualitySettings.activeColorSpace == ColorSpace.Linear
                ? RenderTextureReadWrite.sRGB
                : RenderTextureReadWrite.Default;
            RenderTexture rt = RenderTexture.GetTemporary(cizW, cizH, 0, RenderTextureFormat.ARGB32, rw);
            RenderTexture onceki = RenderTexture.active;
            Texture2D tmp = null;

            try
            {
                Graphics.Blit(kaynak, rt);
                RenderTexture.active = rt;
                tmp = new Texture2D(cizW, cizH, TextureFormat.RGBA32, false);
                tmp.ReadPixels(new Rect(0, 0, cizW, cizH), 0, 0);
                tmp.Apply(false, false);

                Color32[] srcPx = tmp.GetPixels32();
                int basX = Mathf.RoundToInt(x0 + (w - cizW) * 0.5f);
                int basY = Mathf.RoundToInt(y0 + (h - cizH) * 0.5f);

                for (int y = 0; y < cizH; y++)
                {
                    int dstY = basY + y;
                    if (dstY < 0 || dstY >= H) continue;
                    int dstRow = dstY * W;
                    int srcRow = y * cizW;
                    for (int x = 0; x < cizW; x++)
                    {
                        int dstX = basX + x;
                        if (dstX < 0 || dstX >= W) continue;
                        Color32 s = srcPx[srcRow + x];
                        if (s.a == 0) continue;
                        px[dstRow + dstX] = RenkKaristir(px[dstRow + dstX], s, s.a / 255f);
                    }
                }
            }
            finally
            {
                RenderTexture.active = onceki;
                RenderTexture.ReleaseTemporary(rt);
                GeciciSil(tmp);
            }
        }

        private void HizDairesiCiz(Color32[] px, int W, int H, float cx, float cy,
            float disR, float icR, string sayi, string birim,
            Color32 kirmizi, Color32 beyaz, Color32 yaziRenk)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - disR - 2));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + disR + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - disR - 2));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + disR + 2));

            for (int y = y0; y <= y1; y++)
            {
                int row = y * W;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dy = (y + 0.5f) - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > disR + 1.5f) continue;

                    Color32 c = px[row + x];
                    c = RenkKaristir(c, kirmizi, Mathf.Clamp01(0.6f - (d - disR)));
                    c = RenkKaristir(c, beyaz, Mathf.Clamp01(0.6f - (d - icR)));
                    px[row + x] = c;
                }
            }

            bool birimVar = !string.IsNullOrWhiteSpace(birim);
            float sayiH = sayi.Length >= 3 ? 74f : (birimVar ? 92f : 106f);
            float kalinlik = sayi.Length >= 3 ? 7.0f : (birimVar ? 8.6f : 10.0f);
            float sayiW = MetinGenisligi(sayi, sayiH);
            float sayiY = birimVar ? (cy - 31f) : (cy - sayiH * 0.5f);
            MetinCiz(px, W, H, sayi, cx - sayiW * 0.5f, sayiY, sayiH, kalinlik, yaziRenk);

            if (birimVar)
            {
                float birimH = 21f;
                float birimW = MetinGenisligi(birim, birimH);
                MetinCiz(px, W, H, birim, cx - birimW * 0.5f, cy - 69f, birimH, 2.0f, yaziRenk);
            }
        }

        private void KamyonPiktogramCiz(Color32[] px, int W, int H, float x0, float y0, float w, float h,
            Color32 koyu, Color32 arka)
        {
            Vector2 P(float u, float v) => new Vector2(x0 + u * w, y0 + v * h);

            Vector2[] kabin =
            {
                P(0.690f, 0.200f),
                P(0.960f, 0.200f),
                P(0.960f, 0.435f),
                P(0.938f, 0.495f),
                P(0.858f, 0.785f),
                P(0.690f, 0.785f)
            };

            Vector2[] cam =
            {
                P(0.730f, 0.510f),
                P(0.908f, 0.510f),
                P(0.842f, 0.720f),
                P(0.730f, 0.720f)
            };

            float arkaTekerX = x0 + w * 0.220f;
            float onTekerX = x0 + w * 0.825f;
            float tekerY = y0 + h * 0.165f;
            float tekerBoslukR = h * 0.205f;
            float tekerR = h * 0.155f;
            float jantR = h * 0.062f;

            int px0 = Mathf.Max(0, Mathf.FloorToInt(x0 - 4));
            int px1 = Mathf.Min(W - 1, Mathf.CeilToInt(x0 + w + 4));
            int py0 = Mathf.Max(0, Mathf.FloorToInt(y0 - 4));
            int py1 = Mathf.Min(H - 1, Mathf.CeilToInt(y0 + h + 4));

            for (int y = py0; y <= py1; y++)
            {
                float py = y + 0.5f;
                int row = y * W;
                for (int x = px0; x <= px1; x++)
                {
                    float fx = x + 0.5f;

                    float dKasa = RoundedRectSDF(fx, py, x0 + w * 0.345f, y0 + h * 0.615f, w * 0.315f, h * 0.345f, 6f);
                    float dSasi = RoundedRectSDF(fx, py, x0 + w * 0.5025f, y0 + h * 0.230f, w * 0.4525f, h * 0.055f, 2f);
                    float dTampon = RoundedRectSDF(fx, py, x0 + w * 0.955f, y0 + h * 0.215f, w * 0.020f, h * 0.050f, 2.5f);
                    float dKabin = PolySDF(fx, py, kabin) - 1.5f;

                    float dGovde = Mathf.Min(Mathf.Min(dKasa, dSasi), Mathf.Min(dTampon, dKabin));
                    if (dGovde < 1f)
                        px[row + x] = RenkKaristir(px[row + x], koyu, Mathf.Clamp01(0.6f - dGovde));

                    float dCam = PolySDF(fx, py, cam) - 1.2f;
                    if (dCam < 1f)
                        px[row + x] = RenkKaristir(px[row + x], arka, Mathf.Clamp01(0.6f - dCam));

                    float dArka = Mathf.Sqrt((fx - arkaTekerX) * (fx - arkaTekerX) + (py - tekerY) * (py - tekerY));
                    float dOn = Mathf.Sqrt((fx - onTekerX) * (fx - onTekerX) + (py - tekerY) * (py - tekerY));
                    float dTeker = Mathf.Min(dArka, dOn);

                    if (dTeker < tekerBoslukR + 1f)
                        px[row + x] = RenkKaristir(px[row + x], arka, Mathf.Clamp01(0.6f - (dTeker - tekerBoslukR)));
                    if (dTeker < tekerR + 1f)
                        px[row + x] = RenkKaristir(px[row + x], koyu, Mathf.Clamp01(0.6f - (dTeker - tekerR)));
                    if (dTeker < jantR + 1f)
                        px[row + x] = RenkKaristir(px[row + x], arka, Mathf.Clamp01(0.6f - (dTeker - jantR)));
                }
            }
        }

        private void BisikletPiktogramCiz(Color32[] px, int W, int H, float x0, float y0, float w, float h, Color32 koyu)
        {
            float arkaX = x0 + w * 0.21f, onX = x0 + w * 0.79f;
            float tekerY = y0 + h * 0.305f;
            float tekerR = h * 0.235f;

            float bbX = x0 + w * 0.46f, bbY = tekerY;
            float scX = x0 + w * 0.365f, scY = y0 + h * 0.735f;
            float spX = x0 + w * 0.342f, spY = y0 + h * 0.84f;
            float htTopX = x0 + w * 0.64f, htTopY = y0 + h * 0.785f;
            float dtUstX = x0 + w * 0.672f, dtUstY = y0 + h * 0.675f;
            float ttUstX = x0 + w * 0.648f, ttUstY = y0 + h * 0.755f;
            float gidonKokX = x0 + w * 0.606f, gidonKokY = y0 + h * 0.895f;
            float gidonUcX = x0 + w * 0.695f, gidonUcY = y0 + h * 0.895f;
            float gidonAltX = x0 + w * 0.725f, gidonAltY = y0 + h * 0.84f;

            int px0 = Mathf.Max(0, Mathf.FloorToInt(x0 - 6));
            int px1 = Mathf.Min(W - 1, Mathf.CeilToInt(x0 + w + 6));
            int py0 = Mathf.Max(0, Mathf.FloorToInt(y0 - 6));
            int py1 = Mathf.Min(H - 1, Mathf.CeilToInt(y0 + h + 6));

            for (int y = py0; y <= py1; y++)
            {
                float py = y + 0.5f;
                int row = y * W;
                for (int x = px0; x <= px1; x++)
                {
                    float fx = x + 0.5f;

                    float dArka = Mathf.Sqrt((fx - arkaX) * (fx - arkaX) + (py - tekerY) * (py - tekerY));
                    float dOn = Mathf.Sqrt((fx - onX) * (fx - onX) + (py - tekerY) * (py - tekerY));
                    float dBB = Mathf.Sqrt((fx - bbX) * (fx - bbX) + (py - bbY) * (py - bbY));

                    float dLastik = Mathf.Min(Mathf.Abs(dArka - tekerR), Mathf.Abs(dOn - tekerR)) - 4.6f;
                    float dGobek = Mathf.Min(Mathf.Min(dArka, dOn) - 5.8f, dBB - 7.8f);

                    float dKadro = 999f;
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, arkaX, tekerY, bbX, bbY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, arkaX, tekerY, scX, scY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, bbX, bbY, spX, spY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, bbX, bbY, dtUstX, dtUstY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, scX, scY, ttUstX, ttUstY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, onX, tekerY, htTopX, htTopY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, htTopX, htTopY, gidonKokX, gidonKokY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, gidonKokX, gidonKokY, gidonUcX, gidonUcY));
                    dKadro = Mathf.Min(dKadro, SegSDF(fx, py, gidonUcX, gidonUcY, gidonAltX, gidonAltY));
                    dKadro -= 4.0f;

                    float dSele = SegSDF(fx, py, x0 + w * 0.265f, y0 + h * 0.86f, x0 + w * 0.405f, y0 + h * 0.86f) - 5.4f;

                    float d = Mathf.Min(Mathf.Min(dLastik, dGobek), Mathf.Min(dKadro, dSele));
                    if (d < 1f)
                        px[row + x] = RenkKaristir(px[row + x], koyu, Mathf.Clamp01(0.6f - d));
                }
            }
        }

        // ==================== SDF YAZI (RAKAMLAR VE km/h) ====================

        private float MetinGenisligi(string metin, float h)
        {
            if (string.IsNullOrEmpty(metin)) return 0f;
            float toplam = 0f;
            float bosluk = h * 0.14f;
            for (int i = 0; i < metin.Length; i++)
            {
                toplam += HarfOrani(metin[i]) * h;
                if (i < metin.Length - 1) toplam += bosluk;
            }
            return toplam;
        }

        private float HarfOrani(char c)
        {
            switch (c)
            {
                case '1': return 0.56f;
                case '/': return 0.48f;
                case 'm': return 0.92f;
                case 'k':
                case 'h': return 0.66f;
                case ' ': return 0.35f;
                default: return 0.68f;
            }
        }

        private void MetinCiz(Color32[] px, int W, int H, string metin, float startX, float startY,
            float h, float halfThick, Color32 renk)
        {
            if (string.IsNullOrEmpty(metin)) return;
            float curX = startX;
            float bosluk = h * 0.14f;

            for (int i = 0; i < metin.Length; i++)
            {
                char ch = metin[i];
                float gw = HarfOrani(ch) * h;

                if (ch != ' ')
                {
                    int pad = Mathf.CeilToInt(halfThick + 3f);
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(curX - pad));
                    int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(curX + gw + pad));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(startY - pad));
                    int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(startY + h + pad));

                    for (int y = y0; y <= y1; y++)
                    {
                        float py = y + 0.5f;
                        int row = y * W;
                        for (int x = x0; x <= x1; x++)
                        {
                            float d = HarfSDF(ch, x + 0.5f, py, curX, startY, gw, h) - halfThick;
                            if (d < 1f)
                                px[row + x] = RenkKaristir(px[row + x], renk, Mathf.Clamp01(0.6f - d));
                        }
                    }
                }

                curX += gw + bosluk;
            }
        }

        private float HarfSDF(char c, float px, float py, float gx, float gy, float gw, float gh)
        {
            float S(float x1, float y1, float x2, float y2) =>
                SegSDF(px, py, gx + x1 * gw, gy + y1 * gh, gx + x2 * gw, gy + y2 * gh);
            float A(float cx, float cy, float r, float aMin, float aMax) =>
                ArcSDF(px, py, gx + cx * gw, gy + cy * gh, r * gh, aMin, aMax);

            switch (c)
            {
                case '0':
                    return Mathf.Abs(RoundedRectSDF(px, py, gx + 0.50f * gw, gy + 0.50f * gh,
                        0.32f * gw, 0.39f * gh, Mathf.Min(0.28f * gw, 0.32f * gh)));
                case '1':
                    return Mathf.Min(S(0.58f, 0.11f, 0.58f, 0.89f),
                        Mathf.Min(S(0.22f, 0.68f, 0.58f, 0.89f), S(0.26f, 0.11f, 0.86f, 0.11f)));
                case '2':
                    return Mathf.Min(A(0.50f, 0.685f, 0.205f, -25f, 160f),
                        Mathf.Min(S(0.76f, 0.60f, 0.22f, 0.11f), S(0.22f, 0.11f, 0.80f, 0.11f)));
                case '3':
                    return Mathf.Min(
                        Mathf.Min(A(0.48f, 0.695f, 0.195f, -90f, 150f), A(0.48f, 0.305f, 0.195f, -150f, 90f)),
                        S(0.38f, 0.50f, 0.48f, 0.50f));
                case '4':
                    return Mathf.Min(S(0.64f, 0.89f, 0.18f, 0.32f),
                        Mathf.Min(S(0.18f, 0.32f, 0.84f, 0.32f), S(0.64f, 0.89f, 0.64f, 0.11f)));
                case '5':
                    return Mathf.Min(
                        Mathf.Min(S(0.22f, 0.89f, 0.78f, 0.89f), S(0.22f, 0.89f, 0.22f, 0.54f)),
                        Mathf.Min(S(0.22f, 0.54f, 0.48f, 0.54f), A(0.48f, 0.325f, 0.215f, -148f, 90f)));
                case '6':
                    return Mathf.Min(A(0.50f, 0.325f, 0.215f, -180f, 180f),
                        Mathf.Min(S(0.64f, 0.89f, 0.34f, 0.60f), S(0.34f, 0.60f, 0.18f, 0.325f)));
                case '7':
                    return Mathf.Min(S(0.18f, 0.89f, 0.82f, 0.89f), S(0.82f, 0.89f, 0.34f, 0.11f));
                case '8':
                    return Mathf.Min(A(0.50f, 0.70f, 0.19f, -180f, 180f), A(0.50f, 0.31f, 0.20f, -180f, 180f));
                case '9':
                    return Mathf.Min(A(0.50f, 0.675f, 0.215f, -180f, 180f),
                        Mathf.Min(S(0.82f, 0.675f, 0.66f, 0.38f), S(0.66f, 0.38f, 0.36f, 0.11f)));
                case 'k':
                    return Mathf.Min(S(0.20f, 0.08f, 0.20f, 0.92f),
                        Mathf.Min(S(0.78f, 0.62f, 0.22f, 0.30f), S(0.40f, 0.42f, 0.82f, 0.08f)));
                case 'm':
                    return Mathf.Min(
                        Mathf.Min(S(0.08f, 0.08f, 0.08f, 0.64f), S(0.50f, 0.08f, 0.50f, 0.46f)),
                        Mathf.Min(S(0.92f, 0.08f, 0.92f, 0.46f),
                            Mathf.Min(A(0.29f, 0.46f, 0.19f, 0f, 180f), A(0.71f, 0.46f, 0.19f, 0f, 180f))));
                case '/':
                    return S(0.22f, 0.04f, 0.78f, 0.96f);
                case 'h':
                    return Mathf.Min(S(0.20f, 0.08f, 0.20f, 0.92f),
                        Mathf.Min(S(0.78f, 0.08f, 0.78f, 0.44f), A(0.49f, 0.44f, 0.19f, 0f, 180f)));
                default:
                    return 999f;
            }
        }

        private static float PolySDF(float px, float py, Vector2[] v)
        {
            float dMinSq = float.MaxValue;
            bool inside = false;
            int n = v.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = v[j].x, ay = v[j].y;
                float bx = v[i].x, by = v[i].y;

                float ex = bx - ax, ey = by - ay;
                float wx = px - ax, wy = py - ay;
                float denom = ex * ex + ey * ey;
                float t = denom > 1e-6f ? Mathf.Clamp01((wx * ex + wy * ey) / denom) : 0f;
                float dx = wx - ex * t, dy = wy - ey * t;
                float dSq = dx * dx + dy * dy;
                if (dSq < dMinSq) dMinSq = dSq;

                if (((ay > py) != (by > py)) &&
                    (px < (bx - ax) * (py - ay) / (by - ay) + ax))
                    inside = !inside;
            }
            float dist = Mathf.Sqrt(dMinSq);
            return inside ? -dist : dist;
        }

        private static float SegSDF(float px, float py, float ax, float ay, float bx, float by)
        {
            float bax = bx - ax, bay = by - ay;
            float pax = px - ax, pay = py - ay;
            float denom = bax * bax + bay * bay;
            float t = denom > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
            float dx = pax - bax * t, dy = pay - bay * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float ArcSDF(float px, float py, float cx, float cy, float r, float aMinDeg, float aMaxDeg)
        {
            float dx = px - cx, dy = py - cy;
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            float mid = (aMinDeg + aMaxDeg) * 0.5f;
            float half = (aMaxDeg - aMinDeg) * 0.5f;
            if (Mathf.Abs(Mathf.DeltaAngle(mid, ang)) <= half)
                return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);

            float rMin = aMinDeg * Mathf.Deg2Rad, rMax = aMaxDeg * Mathf.Deg2Rad;
            float d1 = Mathf.Sqrt((px - (cx + r * Mathf.Cos(rMin))) * (px - (cx + r * Mathf.Cos(rMin))) +
                                  (py - (cy + r * Mathf.Sin(rMin))) * (py - (cy + r * Mathf.Sin(rMin))));
            float d2 = Mathf.Sqrt((px - (cx + r * Mathf.Cos(rMax))) * (px - (cx + r * Mathf.Cos(rMax))) +
                                  (py - (cy + r * Mathf.Sin(rMax))) * (py - (cy + r * Mathf.Sin(rMax))));
            return Mathf.Min(d1, d2);
        }

        private static float RoundedRectSDF(float px, float py, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(px - cx) - (hx - r);
            float qy = Mathf.Abs(py - cy) - (hy - r);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static Color32 RenkKaristir(Color32 alt, Color32 ust, float alpha)
        {
            if (alpha <= 0f) return alt;
            if (alpha >= 1f) return ust;
            float inv = 1f - alpha;
            return new Color32(
                (byte)Mathf.RoundToInt(alt.r * inv + ust.r * alpha),
                (byte)Mathf.RoundToInt(alt.g * inv + ust.g * alpha),
                (byte)Mathf.RoundToInt(alt.b * inv + ust.b * alpha),
                255);
        }

#if UNITY_EDITOR
        [ContextMenu("Asset Olarak Kaydet (PNG + Material)")]
        public void AssetOlarakKaydet()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[HizSiniriTabelasi] Asset kaydetmek için önce Play modundan çık.", this);
                return;
            }

            if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Materials"))
                UnityEditor.AssetDatabase.CreateFolder("Assets", "Materials");
            if (!UnityEditor.AssetDatabase.IsValidFolder(KayitKlasoru))
                UnityEditor.AssetDatabase.CreateFolder("Assets/Materials", "HizSiniriTabelasi");

            // 1. Ön yüz dokusunu gerçek PNG olarak kaydet
            Texture2D uretilenDoku = TabelaDokusuOlustur();
            string dokuDosya = $"HizTabela_{kamyonHizSiniri}_{bisikletHizSiniri}_Doku.png";
            string dokuAssetYolu = $"{KayitKlasoru}/{dokuDosya}";
            string dokuTamYol = System.IO.Path.Combine(Application.dataPath, "Materials/HizSiniriTabelasi", dokuDosya);

            byte[] pngBytes = ImageConversion.EncodeToPNG(uretilenDoku);
            GeciciSil(uretilenDoku);
            System.IO.File.WriteAllBytes(dokuTamYol, pngBytes);

            UnityEditor.AssetDatabase.ImportAsset(dokuAssetYolu, UnityEditor.ImportAssetOptions.ForceUpdate);
            var importer = UnityEditor.AssetImporter.GetAtPath(dokuAssetYolu) as UnityEditor.TextureImporter;
            if (importer != null)
            {
                importer.textureType = UnityEditor.TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }

            Texture2D dokuAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(dokuAssetYolu);

            // 2. Materyalleri gerçek .mat assetleri olarak kaydet
            Shader shader = UygunShaderBul();
            string yuzeyMatAdi = $"Tabela_Yuzey_{kamyonHizSiniri}_{bisikletHizSiniri}";

            kayitliYuzeyDokusu = dokuAsset;
            kayitliBetonMat = MateryalAssetKaydet("Tabela_Beton",
                MateryalYap(shader, new Color(0.55f, 0.56f, 0.58f), 0f, 0.14f, null, 0f, "Tabela_Beton", false));
            kayitliDirekMat = MateryalAssetKaydet("Tabela_Direk",
                MateryalYap(shader, new Color(0.62f, 0.65f, 0.69f), 0.72f, 0.46f, null, 0f, "Tabela_Direk", false));
            kayitliGovdeMat = MateryalAssetKaydet("Tabela_Govde",
                MateryalYap(shader, new Color(0.24f, 0.27f, 0.30f), 0.55f, 0.32f, null, 0f, "Tabela_Govde", false));
            kayitliYuzeyMat = MateryalAssetKaydet(yuzeyMatAdi,
                MateryalYap(shader, Color.white, 0.05f, 0.30f, dokuAsset, geceParlama, yuzeyMatAdi, true));

            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();

            Transform kok = transform.Find(KokAd);
            if (kok == null) TabelayiOlustur();
            else MateryalleriBagla(kok);

            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

            Debug.Log($"[HizSiniriTabelasi] PNG ve materyaller kaydedildi -> {KayitKlasoru}/{yuzeyMatAdi}.mat", this);
            UnityEditor.EditorGUIUtility.PingObject(kayitliYuzeyMat);
        }

        private Material MateryalAssetKaydet(string dosyaAdi, Material kaynak)
        {
            string yol = $"{KayitKlasoru}/{dosyaAdi}.mat";
            Material mevcut = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (mevcut == null)
            {
                UnityEditor.AssetDatabase.CreateAsset(kaynak, yol);
                return kaynak;
            }

            mevcut.shader = kaynak.shader;
            mevcut.CopyPropertiesFromMaterial(kaynak);
            mevcut.renderQueue = kaynak.renderQueue;
            mevcut.globalIlluminationFlags = kaynak.globalIlluminationFlags;
            if (kaynak.IsKeywordEnabled("_EMISSION")) mevcut.EnableKeyword("_EMISSION");
            else mevcut.DisableKeyword("_EMISSION");

            UnityEditor.EditorUtility.SetDirty(mevcut);
            GeciciSil(kaynak);
            return mevcut;
        }

        [UnityEditor.MenuItem("KorNokta/Hız Sınırı Tabelası Oluştur")]
        private static void MenudenOlustur()
        {
            GameObject go = new GameObject("HizSiniri_Tabelasi");
            var tabela = go.AddComponent<HizSiniriTabelasi>();

            var view = UnityEditor.SceneView.lastActiveSceneView;
            if (view != null)
            {
                Vector3 p = view.pivot;
                go.transform.position = new Vector3(p.x, 0f, p.z);
            }

            tabela.AssetOlarakKaydet();
            UnityEditor.Selection.activeGameObject = go;
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Hız Sınırı Tabelası Oluştur");
        }
#endif
    }
}