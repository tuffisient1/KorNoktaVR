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
