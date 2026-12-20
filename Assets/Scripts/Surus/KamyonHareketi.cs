using System.Collections.Generic;
using UnityEngine;

namespace KorNokta.Surus
{
    /// <summary>
    /// Kamyon: tekerlekleri döndürür, ön tekerlekleri yönlendirir ve kabindeki direksiyon simidini çevirir.
    /// Tekerlekler isimlerinden bulunur (Wheel_FL, Wheel_FR = ön; diğer Wheel_* = arka).
    /// </summary>
    public class KamyonHareketi : AracHareketi
    {
        [Header("Görsel")]
        public Transform model;
        public float tekerYaricapi = 0.53f;
        [Tooltip("Kabindeki direksiyon simidi (yerel Z ekseninde döner)")] public Transform direksiyonSimidi;
        [Tooltip("Direksiyon tam kırıldığında simidin döndüğü açı")] public float simitMaxAci = 270f;

        readonly List<Transform> onTekerler = new List<Transform>();
        readonly List<Transform> arkaTekerler = new List<Transform>();
        readonly Dictionary<Transform, Quaternion> ilkDonus = new Dictionary<Transform, Quaternion>();
        Quaternion simitIlk;
        float tekerDonme;

        [Header("Geri vites ikazı")]
        public bool geriIkazi = true;
        [Range(0f, 1f)] public float geriIkazSesi = 0.15f;
        AudioSource ikazSesi;

        protected override void Awake()
        {
            base.Awake();
            if (model == null) model = transform;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Wheel_")) continue;
                ilkDonus[t] = t.localRotation;
                (t.name.StartsWith("Wheel_F") ? onTekerler : arkaTekerler).Add(t);
            }
            if (direksiyonSimidi != null) simitIlk = direksiyonSimidi.localRotation;

            // geri giderken "bip bip" (ses dosyası gerektirmez)
            ikazSesi = gameObject.AddComponent<AudioSource>();
            ikazSesi.clip = BipSesi();
            ikazSesi.loop = true;
            ikazSesi.playOnAwake = false;
            ikazSesi.spatialBlend = 1f;
            ikazSesi.minDistance = 3f;
            ikazSesi.maxDistance = 40f;
            ikazSesi.volume = geriIkazSesi;
        }

        void Update()
        {
            if (ikazSesi == null) return;
            bool cal = geriIkazi && GeriGidiyor;
            ikazSesi.volume = geriIkazSesi;   // Play sırasında Inspector'dan ayarlanabilsin
            if (cal && !ikazSesi.isPlaying) ikazSesi.Play();
            else if (!cal && ikazSesi.isPlaying) ikazSesi.Stop();
        }

        // 1 sn'lik döngü: 0.45 sn 1 kHz bip + sessizlik
        static AudioClip BipSesi()
        {
            const int hz = 44100;
            var veri = new float[hz];
            for (int i = 0; i < hz; i++)
            {
                float t = (float)i / hz;
                if (t < 0.45f)
                {
                    float zarf = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.45f - t) / 0.01f);
                    veri[i] = Mathf.Sin(2f * Mathf.PI * 1000f * t) * 0.35f * zarf;
                }
            }
            var c = AudioClip.Create("GeriVitesIkazi", hz, 1, hz, false);
            c.SetData(veri, 0);
            return c;
        }

        protected override void GorselGuncelle(float bukareYol)
        {
            tekerDonme = (tekerDonme + bukareYol / tekerYaricapi * Mathf.Rad2Deg) % 360f;
            var donme = Quaternion.Euler(tekerDonme, 0f, 0f);
            var yon = Quaternion.Euler(0f, TekerAcisi, 0f);
            foreach (var t in onTekerler) t.localRotation = yon * donme * ilkDonus[t];
            foreach (var t in arkaTekerler) t.localRotation = donme * ilkDonus[t];

            // sağa dönüşte simit saat yönünde döner (sürücünün gözünden)
            if (direksiyonSimidi != null)
                direksiyonSimidi.localRotation = simitIlk * Quaternion.Euler(0f, 0f, -DireksiyonDegeri * simitMaxAci);
        }
    }
}
