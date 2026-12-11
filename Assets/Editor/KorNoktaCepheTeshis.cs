using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class KorNoktaCepheTeshis
{
    [MenuItem("KorNokta/Teshis - Cephe modulleri")]
    static void Rapor()
    {
        var sb = new StringBuilder();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gercekci/PolyHaven/Cephe/modular_urban_apartments_facade_1k.fbx");
        if (go == null) { Debug.LogError("cephe yok"); return; }
        var imp = (ModelImporter)AssetImporter.GetAtPath("Assets/Gercekci/PolyHaven/Cephe/modular_urban_apartments_facade_1k.fbx");
        sb.AppendLine($"globalScale {imp.globalScale} useFileScale {imp.useFileScale} fileScale {imp.fileScale}");
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var t = mf.transform;
            var r = mf.GetComponent<MeshRenderer>();
            var b = mf.sharedMesh.bounds;
            string mats = "";
            foreach (var m in r.sharedMaterials) mats += (m ? m.name : "null") + ",";
            sb.AppendLine($"{Yol(t)} | pos {t.position} rot {t.eulerAngles} scl {t.lossyScale} | mesh {mf.sharedMesh.name} size {Vector3.Scale(b.size, t.lossyScale)} center {b.center} | tris {mf.sharedMesh.triangles.Length / 3} | {mats}");
        }
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath("Assets/Gercekci/PolyHaven/Cephe/modular_urban_apartments_facade_1k.fbx"))
            if (m is Material mat) sb.AppendLine($"MAT {mat.name} shader {mat.shader.name} tex {(mat.mainTexture ? mat.mainTexture.name : "-")}");
        File.WriteAllText("Temp/CepheRapor.txt", sb.ToString());
        Debug.Log("[KorNokta] Temp/CepheRapor.txt yazildi");
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;
}
