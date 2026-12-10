using UnityEngine;

namespace KorNokta.Surus
{
    /// <summary>
    /// Bisiklet: gidonu (Steer) kendi eğik ekseni etrafında çevirir, ön tekerleği gidonla birlikte döndürür,
    /// tekerlekleri ve pedalları hıza göre döndürür. Parça isimleri "Low-Poly Bicycle # 5" modelindekilerdir.
    /// </summary>
    public class BisikletHareketi : AracHareketi
    {
        [Header("Görsel")]
        public Transform model;
        [Tooltip("Tekerlek yarıçapı (dünya ölçeğinde, m)")] public float tekerYaricapi = 0.31f;
        [Tooltip("Pedal bir tur dönerken teker kaç tur döner")] public float vitesOrani = 2.5f;

        Transform gidon, onTeker, arkaTeker, aynakol, pedalSol, pedalSag;
        Quaternion gidonIlk, onTekerIlk, arkaTekerIlk, aynakolIlk;
        Vector3 gidonEkseni, gidonPivot, onTekerIlkKonum;
        Vector3 pedalSolIlk, pedalSagIlk;
        float tekerDonme, pedalDonme;

        protected override void Awake()
        {
            base.Awake();
            if (model == null) model = transform;
            gidon = model.Find("Steer");
            onTeker = model.Find("Wheel_F");
            arkaTeker = model.Find("Wheel_B");
            aynakol = model.Find("Pedal");
            pedalSol = model.Find("Pedal_L");
            pedalSag = model.Find("Pedal_R");

            if (gidon != null)
            {
                gidonIlk = gidon.localRotation;
                gidonPivot = gidon.localPosition;
                gidonEkseni = gidon.localRotation * Vector3.up;   // eğik gidon borusu ekseni
            }
            if (onTeker != null) { onTekerIlk = onTeker.localRotation; onTekerIlkKonum = onTeker.localPosition; }
            if (arkaTeker != null) arkaTekerIlk = arkaTeker.localRotation;
            if (aynakol != null) aynakolIlk = aynakol.localRotation;
            if (pedalSol != null) pedalSolIlk = pedalSol.localPosition;
            if (pedalSag != null) pedalSagIlk = pedalSag.localPosition;
        }

        protected override void GorselGuncelle(float bukareYol)
        {
            tekerDonme = (tekerDonme + bukareYol / tekerYaricapi * Mathf.Rad2Deg) % 360f;
            pedalDonme = (pedalDonme + bukareYol / tekerYaricapi * Mathf.Rad2Deg / vitesOrani) % 360f;
            var tekerQ = Quaternion.Euler(tekerDonme, 0f, 0f);

            var gidonQ = Quaternion.AngleAxis(TekerAcisi, gidonEkseni);
            if (gidon != null) gidon.localRotation = gidonQ * gidonIlk;
            if (onTeker != null)
            {
                onTeker.localPosition = gidonPivot + gidonQ * (onTekerIlkKonum - gidonPivot);
                onTeker.localRotation = gidonQ * tekerQ * onTekerIlk;
            }
            if (arkaTeker != null) arkaTeker.localRotation = tekerQ * arkaTekerIlk;

            // aynakol ve pedallar aynakol merkezinde döner; pedallar yere paralel kalır
            if (aynakol != null)
            {
                var pedalQ = Quaternion.Euler(pedalDonme, 0f, 0f);
                aynakol.localRotation = pedalQ * aynakolIlk;
                Vector3 merkez = aynakol.localPosition;
                if (pedalSol != null) pedalSol.localPosition = merkez + pedalQ * (pedalSolIlk - merkez);
                if (pedalSag != null) pedalSag.localPosition = merkez + pedalQ * (pedalSagIlk - merkez);
            }
        }
    }
}
