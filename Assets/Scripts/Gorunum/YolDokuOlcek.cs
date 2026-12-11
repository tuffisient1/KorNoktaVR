using UnityEngine;

namespace KorNokta.Gorunum
{
    /// <summary>
    /// Yol, kaldırım ve bordür küplerinin dokusunu gerçek metreye göre döşer.
    /// Küpler farklı boyda olduğu için her biri kendi döşeme sayısını alır; aksi halde doku gerilir.
    /// </summary>
    [ExecuteAlways]
    public class YolDokuOlcek : MonoBehaviour
    {
        [Tooltip("Asfalt dokusunun kapladığı kenar uzunluğu (m)")] public float asfaltMetre = 3f;
        [Tooltip("Kaldırım ve bordür dokusunun kapladığı kenar uzunluğu (m)")] public float kaldirimMetre = 2f;
        [Tooltip("Çim dokusunun kapladığı kenar uzunluğu (m)")] public float cimMetre = 4f;

        void OnEnable() { Uygula(); }

        [ContextMenu("Uygula")]
        public void Uygula()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null) continue;
                float metre;
                if (m.name == "Yol_Asfalt") metre = asfaltMetre;
                else if (m.name == "Yol_Kaldirim" || m.name == "Yol_Bordur") metre = kaldirimMetre;
                else if (m.name == "Zemin_Cim") metre = cimMetre;
                else if (m.name.StartsWith("Cephe_Govde")) metre = 3f;
                else continue;

                Vector3 s = r.transform.lossyScale;
                var blok = new MaterialPropertyBlock();
                r.GetPropertyBlock(blok);
                blok.SetVector("_BaseMap_ST", new Vector4(Mathf.Max(0.01f, s.z / metre), Mathf.Max(0.01f, s.x / metre), 0f, 0f));
                r.SetPropertyBlock(blok);
            }
        }
    }
}
