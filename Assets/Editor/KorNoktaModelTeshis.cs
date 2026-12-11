using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class KorNoktaModelTeshis
{
    static readonly string[] Yollar =
    {
        "Assets/Garbage_Truck/Prefab/Garbage_truck_no_damage.prefab",
    };

    [MenuItem("KorNokta/Teshis - Yeni arac modelleri")]
    static void Rapor()
    {
        var sb = new StringBuilder();
        foreach (var yol in Yollar)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (p == null) { sb.AppendLine("YOK " + yol); continue; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            g.transform.position = new Vector3(0, -500, 0);
            sb.AppendLine("== " + yol + " root rot " + g.transform.eulerAngles + " scl " + g.transform.localScale);
            Bounds b = default; bool ilk = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var rb = r.bounds; rb.center -= g.transform.position;
                if (ilk) { b = rb; ilk = false; } else b.Encapsulate(rb);
                string mats = ""; foreach (var m in r.sharedMaterials) mats += (m ? m.name + "/" + m.shader.name : "null") + ",";
                sb.AppendLine($"  {Yol(r.transform, g.transform)} | c {rb.center} s {rb.size} | {mats}");
            }
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                if (t.GetComponent<Renderer>() == null) sb.AppendLine($"  [bos] {Yol(t, g.transform)} lp {t.localPosition}");
            sb.AppendLine($"  TOPLAM c {b.center} s {b.size}");
            Object.DestroyImmediate(g);
        }
        File.WriteAllText("Temp/ModelRapor.txt", sb.ToString());
        Debug.Log("[KorNokta] Temp/ModelRapor.txt");
    }

    [MenuItem("KorNokta/Teshis - Kamyon ve park sahne durumu")]
    static void Sahne()
    {
        var sb = new StringBuilder();
        foreach (var ad in new[] { "Kamyon_Sistemi", "Ortam" })
        {
            var g = GameObject.Find(ad);
            if (g == null) { sb.AppendLine("YOK " + ad); continue; }
            foreach (Transform c in g.transform)
            {
                var rs = c.GetComponentsInChildren<Renderer>(false);
                int acik = 0; Bounds b = default; bool ilk = true;
                foreach (var r in rs) { if (!r.enabled) continue; acik++; if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
                sb.AppendLine($"{ad}/{c.name} aktif {c.gameObject.activeInHierarchy} cocuk {c.childCount} renderer {acik} sinir {b.center} {b.size}");
            }
        }
        var ks = GameObject.Find("Kamyon_Sistemi");
        if (ks != null) { var k = ks.transform.Find("Kabin_Ic/Sofor_Koltugu"); if (k != null) sb.AppendLine("koltuk " + k.position); sb.AppendLine("kamyon " + ks.transform.position + " " + ks.transform.eulerAngles); }
        File.WriteAllText("Temp/SahneRapor.txt", sb.ToString());
    }

    static string Yol(Transform t, Transform kok) => t == kok ? t.name : Yol(t.parent, kok) + "/" + t.name;
}
