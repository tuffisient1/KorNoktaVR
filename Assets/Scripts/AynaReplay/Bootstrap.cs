// Bootstrap.cs

using KorNokta.Surus;
using UnityEngine;

namespace KorNokta.AynaReplay
{
    // sahne dosyasına dokunmamak için (git conflict) her şeyi play'de ekliyor
    public static class Bootstrap
    {

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Setup()
        {

            GameObject truck = GameObject.Find("Kamyon_Sistemi");

            if (truck != null && Object.FindAnyObjectByType<MirrorManager>() == null)
            {
                truck.AddComponent<MirrorManager>();
            }

            var roles = Object.FindAnyObjectByType<RolYoneticisi>();

            if (roles != null && Object.FindAnyObjectByType<CrashReplayManager>() == null)
            {
                roles.gameObject.AddComponent<CrashReplayManager>();
            }

        }

    }
}

// Bootstrap.cs
