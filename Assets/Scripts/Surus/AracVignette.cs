using UnityEngine;
using UnityEngine.XR;

namespace KorNokta.Surus
{
    /// <summary>
    /// Mide bulantısını azaltmak için kenar karartma (tunneling vignette).
    /// Kullanıcının sürdüğü araç dönerken ya da hızını değiştirirken görüş alanının kenarları yumuşakça kararır;
    /// sabit hızda düz giderken tamamen kapalıdır. XRI Starter Assets'teki TunnelingVignette görselini kullanır.
    /// </summary>
    public class AracVignette : MonoBehaviour
    {
        public Renderer vignetteRenderer;
        [Tooltip("Tam etkide görüş açıklığı (1 = kapalı, küçüldükçe daha karanlık)")] [Range(0.3f, 1f)] public float enKucukAciklik = 0.8f;
        [Range(0f, 1f)] public float yumusaklik = 0.45f;
        [Tooltip("Yalnızca gerçek VR gözlüğü takılıyken çalışsın (düz ekranda anlamsız ve rahatsız edici)")] public bool sadeceGozlukte = true;
        [Tooltip("Bu dönüş hızında (derece/sn) tam etki")] public float tamEtkiDonus = 35f;
        [Tooltip("Bu hız değişiminde (m/s²) tam etki")] public float tamEtkiIvme = 3f;
        [Tooltip("Açılma/kapanma hızı")] public float tepkiHizi = 3f;
        public bool acik = true;

        static readonly int Aciklik = Shader.PropertyToID("_ApertureSize");
        static readonly int Yumusak = Shader.PropertyToID("_FeatheringEffect");
        MaterialPropertyBlock blok;
        float etki, oncekiYon, oncekiHiz;
        AracHareketi oncekiArac;

        void Awake() => blok = new MaterialPropertyBlock();

        void LateUpdate()
        {
            if (sadeceGozlukte && (!XRSettings.isDeviceActive || KlavyeGirdisi.SimulatorAcik))
            {
                if (vignetteRenderer != null) vignetteRenderer.enabled = false;
                etki = 0f;
                return;
            }
            var arac = RolYoneticisi.Ornek != null ? RolYoneticisi.Ornek.OyuncuAraci : null;
            float hedef = 0f;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (acik && arac != null)
            {
                float yon = arac.transform.eulerAngles.y;
                if (arac == oncekiArac)
                {
                    float donus = Mathf.Abs(Mathf.DeltaAngle(oncekiYon, yon)) / dt;
                    float ivme = Mathf.Abs(arac.Hiz - oncekiHiz) / dt;
                    hedef = Mathf.Clamp01(Mathf.Max(donus / tamEtkiDonus, ivme / tamEtkiIvme));
                }
                oncekiYon = yon; oncekiHiz = arac.Hiz; oncekiArac = arac;
            }
            etki = Mathf.MoveTowards(etki, hedef, tepkiHizi * dt);

            if (vignetteRenderer == null) return;
            vignetteRenderer.enabled = etki > 0.01f;
            vignetteRenderer.GetPropertyBlock(blok);
            blok.SetFloat(Aciklik, Mathf.Lerp(1f, enKucukAciklik, etki));
            blok.SetFloat(Yumusak, yumusaklik);
            vignetteRenderer.SetPropertyBlock(blok);
        }
    }
}
