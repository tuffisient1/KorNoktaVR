using System.IO;
using KorNokta.Gorunum;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Menü: KorNokta/7 - Gercekci goruntu
// Dönüşümlü çizgi film görünümünü azaltır: gerçekçi yol dokuları, gökyüzü, ışık, gölge ve ekran filtreleri.
public static class KorNoktaGercekci
{
    const string Klasor = "Assets/Materials/Gercekci";

    [MenuItem("KorNokta/7 - Gercekci goruntu")]
    public static void Uygula()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(Klasor)) AssetDatabase.CreateFolder("Assets/Materials", "Gercekci");

        YolMalzemeleri();
        Gokyuzu();
        Isik();
        Filtreler();
        Kameralar();

        var ortam = GameObject.Find("Ortam");
        if (ortam != null)
        {
            var d = ortam.GetComponent<YolDokuOlcek>() ?? ortam.AddComponent<YolDokuOlcek>();
            d.Uygula();
        }

        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[KorNokta] Gercekci goruntu uygulandi. Sahneyi kaydedin (Ctrl+S).");
    }

    // ---------- Yol dokuları ----------

    const string PH = "Assets/Gercekci/PolyHaven";
    static Texture2D T(string yol) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/{yol}");

    static void YolMalzemeleri()
    {
        var phAsfalt = T("Asfalt/asphalt_02_diff_2k.jpg");
        if (phAsfalt != null)
        {
            // Poly Haven fotoğraf dokuları (CC0)
            Malzeme("Assets/Materials/Yol/Yol_Asfalt.mat", phAsfalt, T("Asfalt/asphalt_02_nor_gl_2k.jpg"), 0.15f, 1f, T("Asfalt/asphalt_02_ao_2k.jpg"), new Color(0.78f, 0.78f, 0.80f));
            var kd = T("Kaldirim/concrete_pavement_diff_2k.jpg");
            var kn = T("Kaldirim/concrete_pavement_nor_gl_2k.jpg");
            var ka = T("Kaldirim/concrete_pavement_ao_2k.jpg");
            Malzeme("Assets/Materials/Yol/Yol_Kaldirim.mat", kd, kn, 0.1f, 1f, ka, Color.white);
            Malzeme("Assets/Materials/Yol/Yol_Bordur.mat", kd, kn, 0.1f, 1f, ka, new Color(0.92f, 0.92f, 0.9f));
            CimZemin();
            return;
        }
        var asfaltAlb = Doku("asfalt_renk", 1024, Asfalt, false);
        var asfaltNor = Doku("asfalt_normal", 1024, AsfaltNormal, true);
        var betonAlb = Doku("beton_renk", 1024, Beton, false);
        var betonNor = Doku("beton_normal", 1024, BetonNormal, true);

        Malzeme("Assets/Materials/Yol/Yol_Asfalt.mat", asfaltAlb, asfaltNor, 0.22f, 0.5f, null, Color.white);
        Malzeme("Assets/Materials/Yol/Yol_Kaldirim.mat", betonAlb, betonNor, 0.12f, 0.8f, null, Color.white);
        Malzeme("Assets/Materials/Yol/Yol_Bordur.mat", betonAlb, betonNor, 0.12f, 0.8f, null, Color.white);
    }

    // Düşük poligonlu çim karolarının yerine tek parça, fotoğraf dokulu çim zemin
    static void CimZemin()
    {
        var cimDiff = T("Cim/sparse_grass_diff_2k.jpg");
        if (cimDiff == null) return;
        string mYol = "Assets/Materials/Yol/Zemin_Cim.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mYol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mYol); }
        Malzeme(mYol, cimDiff, T("Cim/sparse_grass_nor_gl_2k.jpg"), 0.05f, 1f, null, new Color(0.85f, 0.9f, 0.85f));

        var ortam = GameObject.Find("Ortam");
        if (ortam == null) return;
        var cimler = ortam.transform.Find("Cimenler");
        if (cimler == null) return;
        bool ilk = true; Bounds b = default;
        foreach (var r in cimler.GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject.name == "Zemin_Cim") continue;
            if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds);
            r.enabled = false;
        }
        if (ilk) return;
        var eski = cimler.Find("Zemin_Cim");
        if (eski != null) Object.DestroyImmediate(eski.gameObject);
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Zemin_Cim";
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(cimler, true);
        g.transform.position = new Vector3(b.center.x, b.max.y - 0.05f, b.center.z);
        g.transform.rotation = Quaternion.identity;
        g.transform.localScale = new Vector3(b.size.x, 0.1f, b.size.z);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        g.isStatic = true;
    }

    static void Malzeme(string yol, Texture2D renk, Texture2D normal, float parlaklik, float normalGucu, Texture2D ao, Color ton)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) return;
        m.SetColor("_BaseColor", ton);
        m.SetTexture("_BaseMap", renk);
        m.SetTexture("_BumpMap", normal);
        m.SetFloat("_BumpScale", normalGucu);
        m.SetFloat("_Smoothness", parlaklik);
        m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_NORMALMAP");
        if (ao != null) { m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
        EditorUtility.SetDirty(m);
    }

    delegate void PikselYazici(float[] yukseklik, Color[] renk, int n);

    static Texture2D Doku(string ad, int n, PikselYazici yaz, bool normalHarita)
    {
        string yol = $"{Klasor}/{ad}.png";
        var yukseklik = new float[n * n];
        var renk = new Color[n * n];
        yaz(yukseklik, renk, n);

        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
        tex.SetPixels(renk);
        tex.Apply();
        File.WriteAllBytes(yol, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);

        var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
        imp.textureType = normalHarita ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = !normalHarita;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 8;
        imp.filterMode = FilterMode.Trilinear;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    // Döşenebilir değer gürültüsü (kenarlar birbirine uyar)
    static float Hash(int x, int y, int tohum)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + tohum * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    static float DegerGurultu(float u, float v, int periyot, int tohum)
    {
        float x = u * periyot, y = v * periyot;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int xa = ((x0 % periyot) + periyot) % periyot, xb = (xa + 1) % periyot;
        int ya = ((y0 % periyot) + periyot) % periyot, yb = (ya + 1) % periyot;
        float a = Mathf.Lerp(Hash(xa, ya, tohum), Hash(xb, ya, tohum), fx);
        float b = Mathf.Lerp(Hash(xa, yb, tohum), Hash(xb, yb, tohum), fx);
        return Mathf.Lerp(a, b, fy);
    }

    static float Fbm(float u, float v, int tabanPeriyot, int oktav, int tohum)
    {
        float toplam = 0, genlik = 0.5f, norm = 0;
        int p = tabanPeriyot;
        for (int o = 0; o < oktav; o++)
        {
            toplam += genlik * DegerGurultu(u, v, p, tohum + o * 17);
            norm += genlik; genlik *= 0.5f; p *= 2;
        }
        return toplam / norm;
    }

    static void Asfalt(float[] h, Color[] c, int n)
    {
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, v = (float)j / n;
                float kaba = Fbm(u, v, 4, 5, 3);                       // taş taneciklerinin genel dağılımı
                float ince = Hash(i, j, 11);                           // tanecik
                float tane = Mathf.Lerp(kaba, ince, 0.28f);
                float leke = Fbm(u, v, 2, 3, 91);                      // geniş lekeler (lastik izi, yama)
                float deger = 0.22f + 0.11f * tane;
                deger *= 0.82f + 0.30f * leke;
                if (Hash(i, j, 77) > 0.997f) deger += 0.10f;           // parlak çakıl
                if (Hash(i, j, 55) < 0.004f) deger *= 0.6f;
                h[j * n + i] = tane;
                c[j * n + i] = new Color(deger * 0.98f, deger, deger * 1.03f, 1f);
            }
    }

    static void AsfaltNormal(float[] h, Color[] c, int n)
    {
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, v = (float)j / n;
                h[j * n + i] = Mathf.Lerp(Fbm(u, v, 4, 5, 3), Hash(i, j, 11), 0.28f);
            }
        NormalHesapla(h, c, n, 5f);
    }

    static void Beton(float[] h, Color[] c, int n)
    {
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, v = (float)j / n;
                float gur = Fbm(u, v, 6, 5, 5);
                float ince = Hash(i, j, 21);
                float lekeler = Fbm(u, v, 3, 3, 47);
                float deger = 0.50f + 0.10f * gur + 0.06f * ince;
                deger *= 0.88f + 0.22f * lekeler;
                // 2 m'lik karede 2x2 plaka: ortada ve kenarda derz çizgisi
                float derz = Mathf.Min(Mathf.Min(Mathf.Abs(u - 0.5f), Mathf.Min(u, 1 - u)), Mathf.Min(Mathf.Abs(v - 0.5f), Mathf.Min(v, 1 - v)));
                bool cizgi = derz < 1.5f / n;
                if (cizgi) deger *= 0.55f;
                h[j * n + i] = cizgi ? 0f : 0.5f + 0.3f * gur;
                c[j * n + i] = new Color(deger, deger * 0.99f, deger * 0.96f, 1f);
            }
    }

    static void BetonNormal(float[] h, Color[] c, int n)
    {
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, v = (float)j / n;
                float gur = Fbm(u, v, 6, 5, 5);
                float derz = Mathf.Min(Mathf.Min(Mathf.Abs(u - 0.5f), Mathf.Min(u, 1 - u)), Mathf.Min(Mathf.Abs(v - 0.5f), Mathf.Min(v, 1 - v)));
                h[j * n + i] = derz < 2.5f / n ? 0f : 0.5f + 0.3f * gur + 0.1f * Hash(i, j, 21);
            }
        NormalHesapla(h, c, n, 3f);
    }

    static void NormalHesapla(float[] h, Color[] c, int n, float guc)
    {
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float sol = h[j * n + (i - 1 + n) % n], sag = h[j * n + (i + 1) % n];
                float alt = h[((j - 1 + n) % n) * n + i], ust = h[((j + 1) % n) * n + i];
                var nor = new Vector3((sol - sag) * guc, (alt - ust) * guc, 1f).normalized;
                c[j * n + i] = new Color(nor.x * 0.5f + 0.5f, nor.y * 0.5f + 0.5f, nor.z * 0.5f + 0.5f, 1f);
            }
    }

    // ---------- Gökyüzü, ışık, filtre ----------

    static void Gokyuzu()
    {
        Material m;
        var hdri = AssetDatabase.LoadAssetAtPath<Cubemap>($"{PH}/Gokyuzu/kloofendal_48d_partly_cloudy_puresky_2k.hdr");
        if (hdri != null)
        {
            // Gerçek gökyüzü fotoğrafı (HDRI)
            string yolH = $"{Klasor}/Gokyuzu_HDRI.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(yolH);
            if (m == null) { m = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(m, yolH); }
            m.SetTexture("_Tex", hdri);
            m.SetFloat("_Exposure", 1.0f);
            m.SetFloat("_Rotation", 0f);
            m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(m);
        }
        else
        {
        string yol = $"{Klasor}/Gokyuzu_Gercekci.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            m = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(m, yol);
        }
        m.SetFloat("_SunSize", 0.04f);
        m.SetFloat("_SunSizeConvergence", 6f);
        m.SetFloat("_AtmosphereThickness", 1.05f);
        m.SetColor("_SkyTint", new Color(0.50f, 0.58f, 0.70f));
        m.SetColor("_GroundColor", new Color(0.42f, 0.44f, 0.46f));
        m.SetFloat("_Exposure", 1.15f);
        EditorUtility.SetDirty(m);
        }

        RenderSettings.skybox = m;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.86f);
        DynamicGI.UpdateEnvironment();
    }

    static void Isik()
    {
        Light gunes = null;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { gunes = l; break; }
        if (gunes == null) return;
        gunes.color = new Color(1f, 0.95f, 0.86f);
        gunes.intensity = 1.25f;
        gunes.shadows = LightShadows.Soft;
        gunes.shadowStrength = 1f;
        gunes.shadowBias = 0.03f;
        gunes.shadowNormalBias = 0.4f;
        RenderSettings.sun = gunes;
        EditorUtility.SetDirty(gunes);

        var rp = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (rp != null) { rp.shadowDistance = 90f; EditorUtility.SetDirty(rp); }
    }

    static T Bilesen<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T t)) return t;
        t = p.Add<T>(true);
        AssetDatabase.AddObjectToAsset(t, p);
        return t;
    }

    static void Filtreler()
    {
        var vol = Object.FindFirstObjectByType<Volume>();
        if (vol == null || vol.sharedProfile == null) { Debug.LogWarning("[KorNokta] Global Volume bulunamadi"); return; }
        var p = vol.sharedProfile;

        var ton = Bilesen<Tonemapping>(p);
        ton.mode.Override(TonemappingMode.ACES);

        var bloom = Bilesen<Bloom>(p);
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.22f);
        bloom.scatter.Override(0.6f);

        var renk = Bilesen<ColorAdjustments>(p);
        renk.postExposure.Override(0.45f);
        renk.contrast.Override(14f);
        renk.saturation.Override(-22f);

        var wb = Bilesen<WhiteBalance>(p);
        wb.temperature.Override(6f);

        EditorUtility.SetDirty(p);
    }

    static void Kameralar()
    {
        foreach (var k in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            var d = k.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true;
            EditorUtility.SetDirty(k);
        }
    }
}
