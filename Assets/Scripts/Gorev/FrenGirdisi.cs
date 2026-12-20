using KorNokta.Surus;
using UnityEngine;

namespace KorNokta.Gorev
{
    /// <summary>Bitiş çizgisi geçilince aracı yumuşakça durdurur (VR'da ani duruş mide bulandırmasın).</summary>
    public class FrenGirdisi : MonoBehaviour, IAracGirdisi
    {
        public AracHareketi arac;
        public float Direksiyon => 0f;
        public float Gaz => 0f;
        // durunca freni bırakır: basılı kalırsa geri vitese geçer
        public float Fren => arac != null && arac.Hiz > 0.1f ? 0.7f : 0f;
        public bool AnlikDireksiyon => false;
    }
}
