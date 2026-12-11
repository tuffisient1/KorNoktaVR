#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

// Teşhis: park halindeki araçların görsel ve çarpışma sınırları (dünya koordinatı)
public static class KorNoktaTeshis
{
    // Işıklı geçide doğuya giden (x=70) ve batıya giden sürücünün gözünden bak
    [MenuItem("KorNokta/Teshis - Isikli gecit (doguya giden)")]
    public static void GecitDogu() => Bak(new Vector3(45f, 3f, -2.2f), Quaternion.Euler(5, 90, 0));
    [MenuItem("KorNokta/Teshis - Isikli gecit (batiya giden)")]
    public static void GecitBati() => Bak(new Vector3(95f, 3f, 2.2f), Quaternion.Euler(5, 270, 0));
    [MenuItem("KorNokta/Teshis - Isikli gecit (yukaridan)")]
    public static void GecitUst() => Bak(new Vector3(70f, 22f, -14f), Quaternion.Euler(55, 0, 0));

    static void Bak(Vector3 goz, Quaternion rot)
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        sv.orthographic = false;
        sv.LookAt(goz + rot * Vector3.forward * 0.5f, rot, 0.5f);
        sv.Repaint();
    }

    [MenuItem("KorNokta/Teshis - Park araclari sinirlari")]
    public static void ParkSinirlari()
    {
        var sb = new StringBuilder();
        var g = GameObject.Find("Ortam/Park_Araclari");
        if (g == null) { KorNoktaSahneKurucu.Yaz("Park_Araclari yok"); return; }
        foreach (Transform t in g.transform)
        {
            if (t.position.x < -50 || t.position.x > -10) continue;
            var r = t.GetComponentInChildren<Renderer>();
            var c = t.GetComponent<Collider>();
            sb.AppendLine($"{t.name} pos {KorNoktaSahneKurucu.V(t.position)} rot {t.eulerAngles.y:0} | gorsel min {KorNoktaSahneKurucu.V(r.bounds.min)} max {KorNoktaSahneKurucu.V(r.bounds.max)} | collider min {(c ? KorNoktaSahneKurucu.V(c.bounds.min) : "-")} max {(c ? KorNoktaSahneKurucu.V(c.bounds.max) : "-")} | renderer sayisi {t.GetComponentsInChildren<Renderer>().Length}");
            foreach (var rr in t.GetComponentsInChildren<Renderer>())
                sb.AppendLine($"    {rr.name} min {KorNoktaSahneKurucu.V(rr.bounds.min)} max {KorNoktaSahneKurucu.V(rr.bounds.max)}");
        }
        KorNoktaSahneKurucu.Yaz(sb.ToString());
    }
}
#endif
