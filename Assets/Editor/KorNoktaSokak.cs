using UnityEditor;
using UnityEngine;

// Menü: KorNokta/10 - Gercekci sokak (agac, lamba, cim)
// Düşük poligonlu koni ağaçları ve çalıları gizler, sokak lambalarını Poly Haven lambasıyla değiştirir,
// çim zemini yeşillendirir. Eski nesneler silinmez, yalnızca gizlenir.
public static class KorNoktaSokak
{
    const string LambaFbx = "Assets/Gercekci/PolyHaven/Lamba/street_lamp_01_1k.fbx";
    const string LambaTex = "Assets/Gercekci/PolyHaven/Lamba/textures/street_lamp_01_";

    // Lambanın kolunun yerel hangi yöne uzandığını düzeltmek için ek açı (görüntüyle ayarlanır)
    public static float LambaAciEki = 0f;

    [MenuItem("KorNokta/10 - Gercekci sokak (agac, lamba, cim)")]
    static void Uygula()
    {
        var ortam = GameObject.Find("Ortam");
        if (ortam == null) return;

        var agaclar = ortam.transform.Find("Agaclar");
        if (agaclar != null) agaclar.gameObject.SetActive(false);

        Lambalar(ortam.transform);

        var cim = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Yol/Zemin_Cim.mat");
        if (cim != null) { cim.SetColor("_BaseColor", new Color(0.62f, 0.82f, 0.48f)); EditorUtility.SetDirty(cim); }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        AssetDatabase.SaveAssets();
        Debug.Log("[KorNokta] Gercekci sokak uygulandi.");
    }

    static void Lambalar(Transform ortam)
    {
        var eski = ortam.Find("Sokak_Lambalari");
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(LambaFbx);
        if (eski == null || fbx == null) return;

        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Gercekci/Lamba.mat");
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, "Assets/Materials/Gercekci/Lamba.mat"); }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LambaTex + "diff_1k.jpg"));
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(LambaTex + "nor_gl_1k.jpg");
        if (nor != null) { mat.SetTexture("_BumpMap", nor); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Metallic", 0.5f);
        mat.SetFloat("_Smoothness", 0.45f);
        EditorUtility.SetDirty(mat);

        var yeniKok = ortam.Find("Sokak_Lambalari_Gercekci");
        if (yeniKok != null) Object.DestroyImmediate(yeniKok.gameObject);
        yeniKok = new GameObject("Sokak_Lambalari_Gercekci").transform;
        yeniKok.SetParent(ortam, false);

        // FBX'in kendi yüksekliği
        var ornek = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        Bounds fb = Sinir(ornek);
        Object.DestroyImmediate(ornek);

        var rapor = new System.Text.StringBuilder();
        rapor.AppendLine($"fbx bounds {fb.center} {fb.size} eski cocuk {eski.childCount}");
        eski.gameObject.SetActive(true);
        foreach (Transform l in eski)
        {
            Bounds lb = Sinir(l.gameObject);
            if (lb.size.y < 1f) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx, yeniKok);
            g.name = l.name + "_G";
            float olcek = lb.size.y / Mathf.Max(0.01f, fb.size.y);
            g.transform.localScale = g.transform.localScale * olcek;
            g.transform.rotation = l.rotation * Quaternion.Euler(0f, LambaAciEki, 0f) * g.transform.localRotation;
            // tabanı eski lambanın tabanına oturt
            g.transform.position = Vector3.zero;
            Bounds gb = Sinir(g);
            Vector3 eskiTaban = new Vector3(l.position.x, lb.min.y, l.position.z);
            g.transform.position = eskiTaban - new Vector3(0f, gb.min.y, 0f) + (new Vector3(-gb.center.x, 0f, -gb.center.z) * 0f);
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = mat; r.sharedMaterials = ms; }
            // çarpışma kutusu direk için
            var c = g.AddComponent<CapsuleCollider>();
            float ks = g.transform.localScale.y; c.radius = 0.15f / ks; c.height = lb.size.y / ks; c.center = new Vector3(0f, c.height * 0.5f, 0f);
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            rapor.AppendLine($"{l.name} eski {lb.center} {lb.size} rot {l.eulerAngles} | yeni {Sinir(g).center} {Sinir(g).size} olcek {olcek}");
        }
        eski.gameObject.SetActive(false);
        System.IO.File.WriteAllText("Temp/LambaRapor.txt", rapor.ToString());
    }

    static Bounds Sinir(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
