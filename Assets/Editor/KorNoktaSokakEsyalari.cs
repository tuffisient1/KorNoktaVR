using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Menü: KorNokta/14 - Sokak esyalari
// Kaldırımlara Poly Haven (CC0) saksı, bank, çöp kutusu, elektrik dolabı koyar.
// Bina kurucunun (menü 9) kullandığı meydan ve tente yardımcıları da burada.
public static class KorNoktaSokakEsyalari
{
    const string Kok = "Assets/Gercekci/PolyHaven/Sokak";
    const string MatKlasor = "Assets/Materials/Gercekci";
    const float Olcek = 1.4f;                 // sahne gerçeğin ~1,4 katı
    const float KaldirimUstu = 0.35f;

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("KorNokta/14 - Sokak esyalari")]
    static void Yerlestir()
    {
        var ortam = GameObject.Find("Ortam");
        if (ortam == null) return;
        mats.Clear();
        var eski = ortam.transform.Find("Sokak_Esyalari");
        if (eski != null) Object.DestroyImmediate(eski.gameObject);
        var kok = new GameObject("Sokak_Esyalari").transform;
        kok.SetParent(ortam.transform, false);

        string[] sira = { "planter_box_02", "painted_wooden_bench", "metal_trash_can", "planter_box_03", "painted_wooden_bench", "planter_box_02", "utility_box_01", "metal_trash_can" };
        float zK = KorNoktaSahneKurucu.AsfaltYariGenislik + KorNoktaSahneKurucu.KaldirimGenisligi * 0.75f;
        int n = 0;
        // ana yol: iki yan kaldırım
        for (float x = -190f; x <= 190f; x += 11f)
        {
            if (Mathf.Abs(x) < 18f) continue;                                    // kavşak
            if (Mathf.Abs(x + 100f) < 9f || Mathf.Abs(x - 70f) < 9f) continue;  // ışıklı geçitler
            foreach (float yan in new[] { 1f, -1f })
            {
                string id = sira[(n++) % sira.Length];
                float kayma = yan > 0 ? 0f : 5.5f;
                var p = new Vector3(x + kayma, KaldirimUstu, yan * zK);
                Esya(id, kok, p, Quaternion.LookRotation(new Vector3(0, 0, -yan)));
            }
        }
        // yan yol
        for (float z = -22f; z >= -160f; z -= 11f)
            foreach (float yan in new[] { 1f, -1f })
            {
                string id = sira[(n++) % sira.Length];
                var p = new Vector3(yan * zK, KaldirimUstu, z + (yan > 0 ? 0f : -5.5f));
                Esya(id, kok, p, Quaternion.LookRotation(new Vector3(-yan, 0, 0)));
            }
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[KorNokta] {n} sokak esyasi yerlestirildi.");
    }

    public static GameObject Esya(string id, Transform ebeveyn, Vector3 konum, Quaternion yon, float ekOlcek = 1f)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kok}/{id}/{id}_1k.fbx");
        if (fbx == null) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx, ebeveyn);
        g.name = id;
        g.transform.rotation = yon * g.transform.localRotation;
        g.transform.localScale = g.transform.localScale * (Olcek * ekOlcek);
        g.transform.position = konum;
        // tabanı zemine oturt
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            g.transform.position += new Vector3(konum.x - b.center.x, konum.y - b.min.y, konum.z - b.center.z);
        }
        var m = Mat(id);
        if (m != null) foreach (var r in rs) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; }
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        return g;
    }

    static Material Mat(string id)
    {
        if (mats.TryGetValue(id, out var hazir) && hazir != null) return hazir;
        bool yaprak = id.StartsWith("shrub");
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(yaprak ? $"{Kok}/{id}/textures/{id}_rgba_1k.png" : $"{Kok}/{id}/textures/{id}_diff_1k.jpg");
        if (diff == null) return null;
        string yol = $"{MatKlasor}/Sokak_{id}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseMap", diff);
        m.SetColor("_BaseColor", Color.white);
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Kok}/{id}/textures/{id}_nor_gl_1k.jpg");
        if (nor != null)
        {
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nor)) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Smoothness", id.Contains("trash") || id.Contains("utility") ? 0.35f : 0.15f);
        if (yaprak)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        EditorUtility.SetDirty(m);
        mats[id] = m;
        return m;
    }

    // ---------- Meydan (bina yerine küçük park) ----------
    public static void Meydan(Transform kok, string ad, Bounds s, Vector3 on, Vector3 sag)
    {
        var m = new GameObject(ad + "_Meydan").transform;
        m.SetParent(kok, false);
        float genislik = Mathf.Abs(Vector3.Dot(s.size, sag));
        float derinlik = Mathf.Abs(Vector3.Dot(s.size, on));
        Vector3 onKenar = new Vector3(s.center.x, s.min.y, s.center.z) + on * (derinlik * 0.5f);
        Quaternion yolaBak = Quaternion.LookRotation(on);
        // ön kenarda saksılar
        for (float t = -genislik * 0.5f + 1.5f; t <= genislik * 0.5f - 1.5f; t += 3f)
            Esya("planter_box_02", m, onKenar - on * 0.8f + sag * t, yolaBak);
        // ortada iki bank yola bakar
        Esya("painted_wooden_bench", m, onKenar - on * 4f - sag * 2.5f, yolaBak);
        Esya("painted_wooden_bench", m, onKenar - on * 4f + sag * 2.5f, yolaBak);
        Esya("metal_trash_can", m, onKenar - on * 4f, yolaBak);
        // arkada çalılar
        for (float t = -genislik * 0.5f + 3f; t <= genislik * 0.5f - 3f; t += 6f)
            Esya("shrub_02", m, onKenar - on * (derinlik - 2f) + sag * t, yolaBak, 0.8f);
    }

    // ---------- Dükkân tenteleri ----------
    static readonly Color[] tenteRenkleri =
    {
        new Color(0.70f, 0.14f, 0.12f), new Color(0.13f, 0.42f, 0.24f), new Color(0.14f, 0.28f, 0.58f),
        new Color(0.85f, 0.45f, 0.10f), new Color(0.48f, 0.10f, 0.18f), new Color(0.10f, 0.45f, 0.48f),
    };

    public static Material TenteMat(int sira)
    {
        int i = sira % tenteRenkleri.Length;
        string yol = $"{MatKlasor}/Tente_{i}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", tenteRenkleri[i]);
        m.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static void Tente(Transform ebeveyn, Vector3 cepheUstOrta, Vector3 on, Vector3 sag, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Tente";
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.rotation = Quaternion.LookRotation(on) * Quaternion.Euler(20f, 0f, 0f);
        g.transform.localScale = new Vector3(2.7f, 0.05f, 1.2f);
        g.transform.position = cepheUstOrta + g.transform.forward * 0.6f;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        g.isStatic = true;
    }
}
