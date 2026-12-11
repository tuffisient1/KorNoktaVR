using KorNokta.Gorunum;
using UnityEditor;
using UnityEngine;

// Menü: KorNokta/13 - Yol cizgisi ve asfalt duzeltmesi
// Ortamı baştan kurmadan (menü 2) mevcut sahnedeki çizgileri düzeltir:
// ana yolun orta şeridi kavşakta kesilmez, kuzey park çizgisi süreklidir, yan yoldaki dur çizgisi kalkar,
// yan yolun orta çizgisi yaya geçidinden 3 m geride başlar. Asfalt dokusu 8 m'de bir tekrarlanır.
public static class KorNoktaDuzeltme
{
    [MenuItem("KorNokta/13 - Yol cizgisi ve asfalt duzeltmesi")]
    static void Duzelt()
    {
        var ortam = GameObject.Find("Ortam");
        if (ortam == null) return;
        var c = ortam.transform.Find("Yollar/Cizgiler");
        if (c == null) { Debug.LogError("[KorNokta] Ortam/Yollar/Cizgiler yok"); return; }

        Material cizgi = null; float cY = 0f, enYakinOrta = float.MaxValue;
        var silinecek = new System.Collections.Generic.List<GameObject>();
        foreach (Transform t in c)
        {
            if (t.name == "Orta")
            {
                if (cizgi == null) { cizgi = t.GetComponent<Renderer>().sharedMaterial; cY = t.position.y; }
                enYakinOrta = Mathf.Min(enYakinOrta, Mathf.Abs(t.position.x));
                if (Mathf.Abs(t.position.x) < 10f && Mathf.Abs(t.position.z) < 1f) silinecek.Add(t.gameObject);   // önceki çalıştırmadan kalan
            }
            if (t.name == "Dur_Cizgisi") silinecek.Add(t.gameObject);
            if (t.name == "Orta_Yan" && t.position.z > -19f) silinecek.Add(t.gameObject);
            if (t.name == "Park_Cizgisi_K" && Mathf.Abs(t.position.x) < 1f) silinecek.Add(t.gameObject);
        }
        foreach (var g in silinecek) Undo.DestroyObjectImmediate(g);
        if (cizgi == null) return;

        float cizgiBas = enYakinOrta - 2f;   // kuruluşta ilk kesik çizgi cizgiBas + 2'de
        foreach (float x in new[] { -8.15f, 0f, 8.15f })
            Blok(c, "Orta", new Vector3(x, cY, 0f), new Vector3(4f, 0.01f, 0.18f), cizgi);
        Blok(c, "Park_Cizgisi_K", new Vector3(0f, cY, KorNoktaSahneKurucu.SeritGenisligi), new Vector3(cizgiBas * 2f, 0.01f, 0.14f), cizgi);

        var olcek = ortam.GetComponent<YolDokuOlcek>();
        if (olcek != null) { olcek.asfaltMetre = 6f; olcek.Uygula(); EditorUtility.SetDirty(olcek); }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[KorNokta] Cizgiler duzeltildi ({silinecek.Count} parca kaldirildi).");
    }

    static void Blok(Transform ebeveyn, string ad, Vector3 merkez, Vector3 boyut, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.position = merkez;
        g.transform.localScale = boyut;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        g.isStatic = true;
        Undo.RegisterCreatedObjectUndo(g, ad);
    }
}
