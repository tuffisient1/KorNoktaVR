using System.Collections.Generic;
using UnityEngine;

namespace KorNokta.Gorev
{
    /// <summary>
    /// Gece sokak lambalarını yakar: lamba camı parlar, yakındaki lambalar yolu aydınlatır.
    /// Başarım için yalnızca kameraya yakın lambaların ışığı açıktır (gölgesiz); uzaktakilerin camı yine parlar.
    /// SenaryoYoneticisi tarafından otomatik eklenir.
    /// </summary>
    public class SokakLambalari : MonoBehaviour
    {
        public Color isikRengi = new Color(1f, 0.76f, 0.45f);
        public float isikSiddeti = 45f;
        [Tooltip("Işığın ulaştığı uzaklık (m)")] public float menzil = 18f;
        [Tooltip("Bu uzaklığa kadar tam parlak (m)")] public float tamMesafe = 50f;
        [Tooltip("Bu uzaklıkta tamamen kapanır (m)")] public float sonMesafe = 70f;

        const float FenerYuksekligi = 0.86f;   // fenerin direk boyuna oranı

        class Lamba { public MeshRenderer govde; public Material[] gunduz, gece; public Light isik; }
        readonly List<Lamba> lambalar = new List<Lamba>();
        bool hazir, yaniyor;

        public void Ayarla(bool yak)
        {
            if (yak && !hazir) Hazirla();
            if (yak == yaniyor) return;
            yaniyor = yak;
            foreach (var l in lambalar)
            {
                l.govde.sharedMaterials = yak ? l.gece : l.gunduz;
                if (!yak) l.isik.enabled = false;
            }
        }

        void Hazirla()
        {
            hazir = true;
            var ortam = GameObject.Find("Ortam");
            var kok = ortam != null ? ortam.transform.Find("Sokak_Lambalari_Gercekci") : null;
            var cam = Resources.Load<Material>("KorNokta/Mat_LambaCami_Gece");
            if (kok == null || cam == null) { Debug.LogWarning("[GECE] Sokak lambaları bulunamadı."); return; }

            foreach (Transform t in kok)
            {
                if (!t.name.Contains("Street Light")) continue;
                var r = t.GetComponentInChildren<MeshRenderer>();
                if (r == null) continue;
                var l = new Lamba { govde = r, gunduz = r.sharedMaterials, gece = r.sharedMaterials };
                for (int i = 1; i < l.gece.Length; i++) l.gece[i] = cam;   // modelde 0 = direk, 1 = cam, 2 = ampul

                var g = new GameObject("Lamba_Isigi");
                g.transform.SetParent(transform, false);
                Bounds b = r.bounds;
                g.transform.position = new Vector3(b.center.x, b.min.y + b.size.y * FenerYuksekligi, b.center.z);
                l.isik = g.AddComponent<Light>();
                l.isik.type = LightType.Point;
                l.isik.shadows = LightShadows.None;
                l.isik.enabled = false;
                lambalar.Add(l);
            }
        }

        void LateUpdate()
        {
            if (!yaniyor) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            foreach (var l in lambalar)
            {
                float guc = Mathf.InverseLerp(sonMesafe, tamMesafe, Vector3.Distance(p, l.isik.transform.position));
                l.isik.enabled = guc > 0f;
                if (guc <= 0f) continue;
                l.isik.color = isikRengi;
                l.isik.range = menzil;
                l.isik.intensity = isikSiddeti * guc;
            }
        }
    }
}
