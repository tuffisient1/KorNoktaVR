#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Görüntü kalitesi ayarları ve XR Device Simulator test aracı.
public static class KorNoktaKalite
{
    const string SimulatorYolu = "Assets/Samples/XR Interaction Toolkit/3.3.2/XR Device Simulator/XR Device Simulator.prefab";

    [MenuItem("KorNokta/5 - Goruntu kalitesini iyilestir")]
    public static void KaliteAyarla()
    {
        var sb = new StringBuilder();

        // 1) Kenar yumuşatma (MSAA 4x) ve tam çözünürlük: hem PC hem mobil (Quest) kalite seviyesi
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
        {
            var yol = AssetDatabase.GUIDToAssetPath(guid);
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(yol);
            if (a == null) continue;
            a.msaaSampleCount = 4;
            a.renderScale = 1f;
            EditorUtility.SetDirty(a);
            sb.AppendLine($"{yol}: MSAA 4x, render scale 1");
        }

        // 2) Dokular: uzakta ve eğik açıda bulanıklaşmasın / titreşmesin
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        int sayi = 0;
        foreach (var klasor in new[] { KorNoktaSahneKurucu.SehirKlasoru, KorNoktaSahneKurucu.BisikletKlasoru })
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { klasor }))
            {
                var yol = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(yol) is TextureImporter ti)) continue;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 8;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
                sayi++;
            }
        sb.AppendLine($"{sayi} doku: trilinear + anizotropik 8x + yuksek kalite sikistirma");
        AssetDatabase.SaveAssets();
        KorNoktaSahneKurucu.Yaz(sb.ToString());
    }

    // Gözlüksüz VR testi: sahneye XR Device Simulator ekler / kaldırır.
    // Simülatör yalnızca test içindir; GitHub'a göndermeden önce kaldırın.
    [MenuItem("KorNokta/Test - XR Device Simulator ekle-kaldir")]
    public static void SimulatorDegistir()
    {
        var mevcut = GameObject.Find("XR Device Simulator");
        if (mevcut != null)
        {
            Undo.DestroyObjectImmediate(mevcut);
            KorNoktaSahneKurucu.Yaz("XR Device Simulator kaldirildi");
        }
        else
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorYolu);
            if (p == null) { KorNoktaSahneKurucu.Yaz("HATA: simulator prefab yok, menu 3'u calistirin"); return; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            g.name = "XR Device Simulator";
            Undo.RegisterCreatedObjectUndo(g, "simulator");
            KorNoktaSahneKurucu.Yaz("XR Device Simulator eklendi (test icin)");
        }
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
}
#endif
