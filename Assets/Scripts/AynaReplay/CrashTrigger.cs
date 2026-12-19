using KorNokta.Surus;
using UnityEngine;

namespace KorNokta.AynaReplay
{
    public class CrashTrigger : MonoBehaviour
    {

        public CrashReplayManager manager;
        public AracHareketi owner;


        void OnTriggerEnter(Collider other)
        {

            if (manager == null)
            {
                return;
            }

            manager.OnTriggerCrash(other, owner);

        }

    }
}