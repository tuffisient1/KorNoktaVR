// CrashTrigger.cs

using UnityEngine;

namespace KorNokta.AynaReplay
{
    public class CrashTrigger : MonoBehaviour
    {

        public CrashReplayManager manager;


        void OnTriggerEnter(Collider other)
        {

            if (manager == null)
            {
                return;
            }

            manager.OnTriggerCrash(other);

        }

    }
}

// CrashTrigger.cs
