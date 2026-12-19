using UnityEditor;
using UnityEngine;

public static class UcgenReflektorOlusturucu
{
    const string KlasorYolu = "Assets/UcgenReflektor";

    [MenuItem("KorNokta/Üçgen Reflektör Oluştur")]
    public static void Olustur()
    {
        if (!AssetDatabase.IsValidFolder(KlasorYolu))
        {
            AssetDatabase.CreateFolder("Assets", "UcgenReflektor");
        }

        // Gerçek reflektör oranları (metre)
        float disKenar = 0.44f;
        float kirmiziKalinlik = 0.035f;
        float turuncuKalinlik = 0.040f;
        float tabanYuksekligi = 0.035f;

        float sqrt3 = Mathf.Sqrt(3f);
        float rDis = disKenar / (2f * sqrt3);
        float rOrta = rDis - kirmiziKalinlik;
        float rIc = rOrta - turuncuKalinlik;
        float merkezY = tabanYuksekligi + rDis;

        Mesh kirmiziMesh = UcgenHalkaOlustur("Ucgen_DisKirmizi", merkezY, rDis, rOrta, 0.018f, disKenar);
        Mesh turuncuMesh = UcgenHalkaOlustur("Ucgen_IcTuruncu", merkezY, rOrta + 0.001f, rIc, 0.010f, disKenar);

        kirmiziMesh = MeshiKaydet(kirmiziMesh, KlasorYolu + "/Ucgen_DisKirmizi.asset");
        turuncuMesh = MeshiKaydet(turuncuMesh, KlasorYolu + "/Ucgen_IcTuruncu.asset");

        Material kirmiziMat = MateryalHazirla(
            KlasorYolu + "/Mat_Reflektor_Kirmizi.mat",
            new Color(0.75f, 0.03f, 0.03f, 1f),
            0.78f,
            0.15f,
            new Color(0.95f, 0.05f, 0.03f)
        );

        Material turuncuMat = MateryalHazirla(
            KlasorYolu + "/Mat_Reflektor_Turuncu.mat",
            new Color(1f, 0.25f, 0.02f, 1f),
            0.42f,
            0.0f,
            new Color(0.85f, 0.22f, 0.01f)
        );

        Material metalMat = MateryalHazirla(
            KlasorYolu + "/Mat_Reflektor_Ayak.mat",
            new Color(0.18f, 0.19f, 0.22f, 1f),
            0.55f,
            0.75f,
            null
        );

        Material telMat = MateryalHazirla(
            KlasorYolu + "/Mat_Reflektor_Tel.mat",
            new Color(0.62f, 0.64f, 0.67f, 1f),
            0.65f,
            0.85f,
            null
        );

        GameObject root = new GameObject("Ucgen_Reflektor");

        ParcaEkle(root.transform, "Dis_Kirmizi", kirmiziMesh, kirmiziMat);
        ParcaEkle(root.transform, "Ic_Turuncu", turuncuMesh, turuncuMat);

        // Alt siyah taşıyıcı bar ve yere basan metal ayaklar
        KutuEkle(root.transform, "Alt_Cerceve", new Vector3(0f, 0.024f, 0f), new Vector3(disKenar, 0.028f, 0.026f), metalMat);
        KutuEkle(root.transform, "Ayak_Sol", new Vector3(-0.17f, 0.005f, 0f), new Vector3(0.016f, 0.010f, 0.24f), telMat);
        KutuEkle(root.transform, "Ayak_Sag", new Vector3(0.17f, 0.005f, 0f), new Vector3(0.016f, 0.010f, 0.24f), telMat);
        KutuEkle(root.transform, "On_Tel", new Vector3(0f, 0.007f, -0.095f), new Vector3(0.35f, 0.006f, 0.008f), telMat);
        KutuEkle(root.transform, "Arka_Tel", new Vector3(0f, 0.007f, 0.095f), new Vector3(0.35f, 0.006f, 0.008f), telMat);

        // Kök objeye tek bir collider
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.21f, 0f);
        col.size = new Vector3(disKenar + 0.02f, 0.42f, 0.24f);

        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 pivot = SceneView.lastActiveSceneView.pivot;
            root.transform.position = new Vector3(pivot.x, 0f, pivot.z);
        }

        string prefabYolu = KlasorYolu + "/Ucgen_Reflektor.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefabYolu, InteractionMode.AutomatedAction);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = root;
        SceneView.FrameLastActiveSceneView();
        Debug.Log("[UcgenReflektor] Oluşturuldu: " + prefabYolu);
    }

    static Mesh UcgenHalkaOlustur(string ad, float merkezY, float rDis, float rIc, float kalinlik, float uvOlcek)
    {
        float sqrt3 = Mathf.Sqrt(3f);
        float zOn = -kalinlik * 0.5f;
        float zArka = kalinlik * 0.5f;

        Vector2[] dis = {
            new Vector2(-rDis * sqrt3, merkezY - rDis),
            new Vector2( rDis * sqrt3, merkezY - rDis),
            new Vector2( 0f,           merkezY + 2f * rDis)
        };

        Vector2[] ic = {
            new Vector2(-rIc * sqrt3, merkezY - rIc),
            new Vector2( rIc * sqrt3, merkezY - rIc),
            new Vector2( 0f,          merkezY + 2f * rIc)
        };

        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();

        for (int i = 0; i < 3; i++)
        {
            int j = (i + 1) % 3;

            Vector3 o0f = new Vector3(dis[i].x, dis[i].y, zOn);
            Vector3 o1f = new Vector3(dis[j].x, dis[j].y, zOn);
            Vector3 i0f = new Vector3(ic[i].x, ic[i].y, zOn);
            Vector3 i1f = new Vector3(ic[j].x, ic[j].y, zOn);

            Vector3 o0b = new Vector3(dis[i].x, dis[i].y, zArka);
            Vector3 o1b = new Vector3(dis[j].x, dis[j].y, zArka);
            Vector3 i0b = new Vector3(ic[i].x, ic[i].y, zArka);
            Vector3 i1b = new Vector3(ic[j].x, ic[j].y, zArka);

            // Ön yüz (-Z)
            DortgenEkle(verts, uvs, tris, o0f, i0f, i1f, o1f, uvOlcek);
            // Arka yüz (+Z)
            DortgenEkle(verts, uvs, tris, o0b, o1b, i1b, i0b, uvOlcek);
            // Dış yan yüzey
            DortgenEkle(verts, uvs, tris, o0f, o1f, o1b, o0b, uvOlcek);
            // İç yan yüzey (boşluğa bakan)
            DortgenEkle(verts, uvs, tris, i0f, i0b, i1b, i1f, uvOlcek);
        }

        Mesh mesh = new Mesh { name = ad };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void DortgenEkle(
        System.Collections.Generic.List<Vector3> verts,
        System.Collections.Generic.List<Vector2> uvs,
        System.Collections.Generic.List<int> tris,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uvOlcek)
    {
        int s = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);

        uvs.Add(new Vector2((a.x + uvOlcek * 0.5f) / uvOlcek, a.y / uvOlcek));
        uvs.Add(new Vector2((b.x + uvOlcek * 0.5f) / uvOlcek, b.y / uvOlcek));
        uvs.Add(new Vector2((c.x + uvOlcek * 0.5f) / uvOlcek, c.y / uvOlcek));
        uvs.Add(new Vector2((d.x + uvOlcek * 0.5f) / uvOlcek, d.y / uvOlcek));

        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
        tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
    }

    static void ParcaEkle(Transform parent, string ad, Mesh mesh, Material mat)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void KutuEkle(Transform parent, string ad, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = ad;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static Mesh MeshiKaydet(Mesh mesh, string yol)
    {
        Mesh mevcut = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        if (mevcut != null)
        {
            mevcut.Clear();
            EditorUtility.CopySerialized(mesh, mevcut);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(mevcut);
            return mevcut;
        }
        AssetDatabase.CreateAsset(mesh, yol);
        return mesh;
    }

    static Material MateryalHazirla(string yol, Color renk, float smoothness, float metallic, Color? emission)
    {
        Material mevcut = AssetDatabase.LoadAssetAtPath<Material>(yol);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = mevcut != null ? mevcut : new Material(shader);
        if (mevcut != null) mat.shader = shader;

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", renk);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", renk);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

        if (emission.HasValue && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }

        if (mevcut == null) AssetDatabase.CreateAsset(mat, yol);
        else EditorUtility.SetDirty(mat);

        return mat;
    }
}