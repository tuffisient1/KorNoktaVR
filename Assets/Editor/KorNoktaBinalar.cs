using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Menü: KorNokta/9 - Gercekci binalar
// Düşük poligonlu binaları gizler; aynı yerlere Poly Haven modüler cephe kitiyle (CC0) apartmanlar kurar.
// Yola bakan cephe pencereli modüllerden, diğer yüzler sıvalı duvardan oluşur (VR performansı için).
public static class KorNoktaBinalar
{
    const string Fbx = "Assets/Gercekci/PolyHaven/Cephe/modular_urban_apartments_facade_1k.fbx";
    const string Tex = "Assets/Gercekci/PolyHaven/Cephe/textures/modular_urban_apartments_facade_";
    const string MatKlasor = "Assets/Materials/Gercekci";
    const float Modul = 3f, Kat = 3f;

    // Cephe modülünün ön yüzünün yerel +Z (1) mi -Z (-1) mi baktığı. Görüntüyle doğrulanır.
    public static float OnYon = 1f;

    static Dictionary<string, Transform> parcalar;
    static Material aktifSiva;
    static Material[] varyantlar;
    static readonly int[] varyantSirasi = { 0, 2, 4, 1, 6, 3, 7, 5, 1, 4, 0, 6, 2, 7, 3, 5 };

    // Şehir atmosferine uygun cephe renkleri: (doku, renk tonu, ad)
    static Material[] VaryantlariHazirla()
    {
        const string PH = "Assets/Gercekci/PolyHaven";
        var siva = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/Siva/white_plaster_02_diff_2k.jpg");
        var sivaN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/Siva/white_plaster_02_nor_gl_2k.jpg");
        var tugla = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/Tugla/red_brick_03_diff_2k.jpg");
        var tuglaN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}/Tugla/red_brick_03_nor_gl_2k.jpg");
        var kit = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}plaster_diff_1k.png");
        var kitN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}plaster_nor_gl_1k.png");
        if (siva == null) { siva = kit; sivaN = kitN; }
        if (tugla == null) { tugla = kit; tuglaN = kitN; }
        return new[]
        {
            V("Cephe_Krem", siva, sivaN, new Color(1.00f, 0.95f, 0.84f), 1f),
            V("Cephe_Beyaz", siva, sivaN, new Color(1.00f, 1.00f, 0.98f), 1f),
            V("Cephe_Sari", siva, sivaN, new Color(1.00f, 0.90f, 0.66f), 1f),
            V("Cephe_Seftali", siva, sivaN, new Color(1.00f, 0.82f, 0.70f), 1f),
            V("Cephe_Pembe", siva, sivaN, new Color(0.98f, 0.84f, 0.82f), 1f),
            V("Cephe_AcikYesil", siva, sivaN, new Color(0.84f, 0.93f, 0.80f), 1f),
            V("Cephe_AcikMavi", siva, sivaN, new Color(0.82f, 0.90f, 0.98f), 1f),
            V("Cephe_Tugla", tugla, tuglaN, new Color(1.00f, 0.95f, 0.92f), 1f),
        };
    }

    static Material V(string ad, Texture2D d, Texture2D n, Color ton, float olcek)
    {
        string yol = $"{MatKlasor}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseMap", d);
        m.SetTextureScale("_BaseMap", Vector2.one * olcek);
        if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        m.SetColor("_BaseColor", ton);
        m.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GovdeVaryant(Material v)
    {
        string yol = $"{MatKlasor}/Cephe_Govde_{v.name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(v); AssetDatabase.CreateAsset(m, yol); }
        else { m.CopyPropertiesFromMaterial(v); EditorUtility.SetDirty(m); }
        return m;
    }
    static Dictionary<string, Material> malzemeler;

    [MenuItem("KorNokta/9 - Gercekci binalar")]
    public static void Kur()
    {
        var ortam = GameObject.Find("Ortam");
        if (ortam == null) { Debug.LogError("[KorNokta] Ortam yok"); return; }
        var binalar = ortam.transform.Find("Binalar");
        if (binalar == null) { Debug.LogError("[KorNokta] Ortam/Binalar yok"); return; }
        if (!Hazirla()) return;

        var eski = ortam.transform.Find("Binalar_Gercekci");
        if (eski != null) Object.DestroyImmediate(eski.gameObject);
        var kok = new GameObject("Binalar_Gercekci").transform;
        kok.SetParent(ortam.transform, false);

        int n = 0;
        foreach (Transform b in binalar)
        {
            b.gameObject.SetActive(true);
            var rs = b.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) continue;
            Bounds s = rs[0].bounds;
            foreach (var r in rs) s.Encapsulate(r.bounds);
            BinaKur(kok, b.name, s, n++);
            b.gameObject.SetActive(false);
        }
        var olcek = ortam.GetComponent<KorNokta.Gorunum.YolDokuOlcek>();
        if (olcek != null) olcek.Uygula();
        Undo.RegisterCreatedObjectUndo(kok.gameObject, "Gercekci binalar");
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[KorNokta] {n} bina gercekci cepheyle kuruldu.");
    }

    [MenuItem("KorNokta/9b - Eski binalara geri don")]
    static void GeriDon()
    {
        var ortam = GameObject.Find("Ortam");
        if (ortam == null) return;
        var g = ortam.transform.Find("Binalar_Gercekci");
        if (g != null) Object.DestroyImmediate(g.gameObject);
        var binalar = ortam.transform.Find("Binalar");
        if (binalar != null) foreach (Transform b in binalar) b.gameObject.SetActive(true);
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
    }

    static bool Hazirla()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        if (fbx == null) { Debug.LogError("[KorNokta] Cephe kiti yok, once 8 - Gercekci varliklari indir"); return false; }
        parcalar = new Dictionary<string, Transform>();
        foreach (Transform t in fbx.transform) parcalar[t.name] = t;

        malzemeler = new Dictionary<string, Material>
        {
            ["plaster"] = Mat("Cephe_Siva", "plaster", 0.1f, new Color(0.93f, 0.91f, 0.87f)),
            ["trim_01"] = Mat("Cephe_Silme1", "trim_01", 0.15f, Color.white),
            ["trim_02"] = Mat("Cephe_Silme2", "trim_02", 0.15f, Color.white),
            ["objects"] = Mat("Cephe_Dograma", "objects", 0.35f, Color.white),
            ["glass"] = Cam(),
        };
        varyantlar = VaryantlariHazirla();
        return true;
    }

    static Material Mat(string ad, string doku, float parlaklik, Color ton)
    {
        string yol = $"{MatKlasor}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}{doku}_diff_1k.png"));
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}{doku}_nor_gl_1k.png");
        if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
        m.SetColor("_BaseColor", ton);
        m.SetFloat("_Smoothness", parlaklik);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GovdeMat()
    {
        string yol = $"{MatKlasor}/Cephe_Govde.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(malzemeler["plaster"]); AssetDatabase.CreateAsset(m, yol); }
        else { m.CopyPropertiesFromMaterial(malzemeler["plaster"]); EditorUtility.SetDirty(m); }
        return m;
    }

    static Material Cam()
    {
        string yol = $"{MatKlasor}/Cephe_Cam.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", new Color(0.12f, 0.15f, 0.18f));
        m.SetFloat("_Smoothness", 0.95f);
        m.SetFloat("_Metallic", 0.3f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Esle(Material kaynak)
    {
        if (kaynak == null) return aktifSiva ?? malzemeler["plaster"];
        string ad = kaynak.name;
        if (ad.EndsWith("plaster") && aktifSiva != null) return aktifSiva;
        foreach (var k in malzemeler.Keys) if (ad.EndsWith(k)) return malzemeler[k];
        return malzemeler["plaster"];
    }

    // Bir modülü, yuva (slot) çerçevesine göre koyar: x = cephe boyunca, y = yukarı
    static void Koy(Transform ebeveyn, string parca, Vector3 konum, Quaternion yon)
    {
        if (!parcalar.TryGetValue(parca, out var kaynak)) return;
        var mf = kaynak.GetComponent<MeshFilter>();
        var mr = kaynak.GetComponent<MeshRenderer>();
        if (mf == null || mr == null) return;
        var g = new GameObject(parca);
        g.transform.SetParent(ebeveyn, false);
        g.transform.position = konum;
        g.transform.rotation = yon * kaynak.localRotation;
        g.transform.localScale = kaynak.localScale;
        g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        var r = g.AddComponent<MeshRenderer>();
        var ms = mr.sharedMaterials;
        var yeni = new Material[ms.Length];
        for (int i = 0; i < ms.Length; i++) yeni[i] = Esle(ms[i]);
        r.sharedMaterials = yeni;
        g.isStatic = true;
    }

    static void BinaKur(Transform kok, string ad, Bounds s, int sira)
    {
        // Yola en yakın yüzü bul (ana yol z = 0 boyunca, yan yol x = 0 boyunca ve z < 0)
        Vector3[] normaller = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
        float enIyi = float.MaxValue; Vector3 on = Vector3.back;
        foreach (var nrm in normaller)
        {
            Vector3 yuz = s.center + Vector3.Scale(s.extents, nrm);
            float d = Mathf.Abs(yuz.z);
            if (yuz.z < -12f) d = Mathf.Min(d, Mathf.Abs(yuz.x));
            // yüz yola bakmalı: normal yolun olduğu tarafa
            bool yolaBakiyor = (Mathf.Abs(nrm.z) > 0 && Mathf.Sign(-yuz.z) == nrm.z) || (Mathf.Abs(nrm.x) > 0 && Mathf.Sign(-yuz.x) == nrm.x && yuz.z < -12f);
            if (!yolaBakiyor) d += 1000f;
            if (d < enIyi) { enIyi = d; on = nrm; }
        }

        Vector3 sag = Vector3.Cross(Vector3.up, on);          // dışarıdan bakan için sol→sağ
        float genislik = Mathf.Abs(Vector3.Dot(s.size, sag));
        float derinlik = Mathf.Abs(Vector3.Dot(s.size, on));
        int sutun = Mathf.Max(2, Mathf.FloorToInt(genislik / Modul));
        // her 6 parselden biri küçük meydan: çim, saksılar, bank, çalı
        if (sira % 6 == 4) { KorNoktaSokakEsyalari.Meydan(kok, ad, s, on, sag); return; }
        int[] katDesen = { 4, 2, 5, 3, 6, 2, 4, 3, 5, 1, 4, 2 };
        int kat = katDesen[sira % katDesen.Length];
        bool dukkan = sira % 3 != 1;
        Material tente = KorNoktaSokakEsyalari.TenteMat(sira);
        aktifSiva = varyantlar[varyantSirasi[sira % varyantSirasi.Length]];
        float W = sutun * Modul, H = kat * Kat + 0.75f;
        float D = Mathf.Max(6f, derinlik);
        float y0 = s.min.y;

        var bina = new GameObject(ad + "_G").transform;
        bina.SetParent(kok, false);

        Vector3 onMerkez = new Vector3(s.center.x, y0, s.center.z) + on * (Mathf.Abs(Vector3.Dot(s.extents, on)));
        Vector3 solAlt = onMerkez - sag * (W * 0.5f);
        Vector3 icMerkez = onMerkez - on * (D * 0.5f);

        // Gövde: sıvalı kutu (ön yüz modüllerin hemen arkasında)
        var govde = GameObject.CreatePrimitive(PrimitiveType.Cube);
        govde.name = "Govde";
        govde.transform.SetParent(bina, false);
        float Dg = Mathf.Max(3f, D - 0.45f);
        govde.transform.position = onMerkez + Vector3.up * (H * 0.5f) - on * (0.45f + Dg * 0.5f);
        govde.transform.rotation = Quaternion.LookRotation(on);
        govde.transform.localScale = new Vector3(W - 0.1f, H, Dg);
        govde.GetComponent<MeshRenderer>().sharedMaterial = GovdeVaryant(aktifSiva);
        govde.isStatic = true;
        // çarpışma kutusu gövdede kalsın (araçlar binaya girmesin)

        // Modülün dışa bakması için yön: modül yerel +Z'si OnYon ile çarpılır
        Quaternion yuva = Quaternion.LookRotation(on * OnYon, Vector3.up);
        // yuva'nın x ekseni cephe boyunca soldan sağa olmalı
        Vector3 xEkseni = yuva * Vector3.right;
        bool ters = Vector3.Dot(xEkseni, sag) < 0f;

        string[] pencereler = { "window_centered_large_0", "window_centered_double_0", "window_centered_small_0" };
        string[] duvarlar = { "wall_window_centered_large_0", "wall_window_centered_double_0", "wall_window_centered_small_0" };
        int tip = sira % 3;
        int kapi = sutun / 2;

        for (int i = 0; i < sutun; i++)
        {
            // modül pivotu sol-altta; ters ise sağ uçtan başla
            Vector3 x = solAlt + sag * ((ters ? i + 1 : i) * Modul);
            for (int k = 0; k < kat; k++)
            {
                Vector3 p = x + Vector3.up * (0.75f + k * Kat);
                if (k == 0 && dukkan)
                {
                    // zemin katta camlı dükkân cepheleri ve tenteler
                    string v = (i % 2 == 0) ? "3" : "4";
                    Koy(bina, "wall_door_window_small_0" + v, p, yuva);
                    Koy(bina, "door_window_small_0" + v, p, yuva);
                    KorNoktaSokakEsyalari.Tente(bina, x + sag * (ters ? -1.5f : 1.5f) + Vector3.up * 3.65f, on, sag, tente);
                }
                else if (k == 0)
                {
                    if (i == kapi) { Koy(bina, "wall_door_centered_large_01", p, yuva); Koy(bina, "door_centered_large_01", p, yuva); }
                    else { Koy(bina, "wall_window_centered_large_01", p, yuva); Koy(bina, "window_centered_large_01", p, yuva); }
                }
                else
                {
                    int v = k >= kat - 1 ? 3 : (k % 2 == 0 ? 2 : 1);
                    Koy(bina, duvarlar[tip] + v, p, yuva);
                    Koy(bina, pencereler[tip] + v, p, yuva);
                    Koy(bina, "dado_standard_standard_01", p - Vector3.up * 0.25f, yuva);
                }
            }
            Koy(bina, "base_standard_01", x, yuva);
            Koy(bina, "cornice_standard_standard_01", x + Vector3.up * (H - 0.2f), yuva);
            Koy(bina, "crown_standard_standard_01", x + Vector3.up * H, yuva);
        }
        // köşe pilastrları
        for (int k = 0; k < kat; k++)
        {
            Vector3 dy = Vector3.up * (0.75f + k * Kat);
            Koy(bina, "wall_pier_standard_01", solAlt + dy, yuva);
            Koy(bina, "wall_pier_standard_01", solAlt + sag * W + dy, yuva);
        }

    }
}
