using UnityEngine;

namespace KorNokta.Surus
{
    /// <summary>
    /// Kullanıcının sürdüğü araç için VR ve klavye girdilerini birleştirir:
    /// hangisi daha güçlü basılıyorsa o kullanılır. Böylece aynı sahne gözlükle de gözlüksüz de test edilir.
    /// </summary>
    public class OyuncuGirdisi : MonoBehaviour, IAracGirdisi
    {
        public VRSurusGirdisi vr;
        public KlavyeGirdisi klavye;

        bool VRDireksiyonda => vr != null && vr.AnlikDireksiyon;

        public float Direksiyon
        {
            get
            {
                if (VRDireksiyonda) return vr.Direksiyon;
                float k = klavye != null ? klavye.Direksiyon : 0f;
                float v = vr != null ? vr.Direksiyon : 0f;
                return Mathf.Abs(k) > Mathf.Abs(v) ? k : v;
            }
        }
        public float Gaz => Mathf.Max(vr != null ? vr.Gaz : 0f, klavye != null ? klavye.Gaz : 0f);
        public float Fren => Mathf.Max(vr != null ? vr.Fren : 0f, klavye != null ? klavye.Fren : 0f);
        public bool AnlikDireksiyon => VRDireksiyonda;
    }
}
