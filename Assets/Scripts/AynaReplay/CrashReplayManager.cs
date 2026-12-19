using System;
using System.Collections;
using KorNokta.Surus;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace KorNokta.AynaReplay
{
    public class CrashInfo
    {
        public string type; // "Vehicle", "Door" veya "Obstacle"
        public AracHareketi hitter;
        public AracHareketi hitVehicle; // kapı/engel kazasında null
        public Collider hitObject; // kapı/engel kazasında çarpılan collider
        public float speedKmh;
        public float time;
    }


    public class CrashReplayManager : MonoBehaviour
    {

        public static CrashReplayManager Instance { get; private set; }

        public static event Action<CrashInfo> OnCrash; // puanlama burayı dinleyebilir
        public static event Action<CrashInfo> OnReplayStarted;
        public static event Action<CrashInfo> OnReplayFinished; // sonuç ekranı burayı dinleyebilir

        public float bufferSeconds = 7f;
        public float minCrashSpeedKmh = 3f;
        public string doorName = "Kapi";

        [Header("Engel / Daralma Ayarları")]
        [Tooltip("Arızalı araç ve üçgen reflektör gibi çarpışmada kaza sayılacak obje adları (kısmi eşleşme).")]
        public string[] obstacleNames = new string[] { "Arizali", "Ucgen_Reflektor" };

        public float replaySeconds = 3f; // her kamerada kazadan önceki süre
        public float slowMotion = 0.7f; // timeScale
        public float freezeSeconds = 1f;
        public bool resetAfterReplay = true;

        [Header("Dooring Ayarları")]
        [Tooltip("Açılış hareketinin kaydedilip tekrar oynatılacağı Kapi_Mentese objesi.")]
        public Transform doorHinge;
        [Tooltip("Boş bırakılırsa kapı kazasında sadece bisikletlinin gözünden oynatılır.")]
        public Transform doorReplayCamera;

        public bool IsReplaying { get; private set; }
        public CrashInfo LastCrash { get; private set; }

        struct Frame
        {
            public float time;
            public Vector3 truckPos;
            public Quaternion truckRot;
            public Vector3 bikePos;
            public Quaternion bikeRot;
            public bool hasDoor;
            public Quaternion doorLocalRot;
        }

        // circular buffer
        Frame[] frames;
        int writeIndex;
        int frameCount;

        RolYoneticisi roles;
        AracHareketi truck;
        AracHareketi bike;
        TextMesh label;


        void Awake()
        {

            Instance = this;

        }


        void OnDestroy()
        {

            if (Instance == this)
            {
                Instance = null;
            }

            AracHareketi.HerhangiBirAracCarpismasi -= OnVehicleCrash;

            if (bike != null) bike.EngeleCarpti -= OnBikeHitObstacle;
            if (truck != null) truck.EngeleCarpti -= OnTruckHitObstacle;
            if (roles != null) roles.SenaryoSifirlandi -= ClearBuffer;

            Time.timeScale = 1f;

        }


        void Start()
        {

            roles = RolYoneticisi.Ornek;

            if (roles == null || roles.kamyon == null || roles.bisiklet == null || roles.kamyon.arac == null || roles.bisiklet.arac == null)
            {
                Debug.LogWarning("[CrashReplayManager] RolYoneticisi or vehicles not found", this);
                enabled = false;
                return;
            }

            truck = roles.kamyon.arac;
            bike = roles.bisiklet.arac;

            int size = Mathf.CeilToInt(bufferSeconds / Time.fixedDeltaTime) + 1; // 7 sn = ~350 frame
            frames = new Frame[size];

            AracHareketi.HerhangiBirAracCarpismasi += OnVehicleCrash;
            bike.EngeleCarpti += OnBikeHitObstacle;
            truck.EngeleCarpti += OnTruckHitObstacle;
            roles.SenaryoSifirlandi += ClearBuffer;

            SetupTrigger(bike);
            SetupTrigger(truck);

        }


        // kinematic araçlarda OnCollisionEnter çalışmıyo, trigger çalışıyo
        void SetupTrigger(AracHareketi target)
        {

            if (target == null)
            {
                return;
            }

            var body = target.GetComponent<BoxCollider>();

            var triggerObject = new GameObject("CrashTrigger");
            triggerObject.transform.SetParent(target.transform, false);

            var box = triggerObject.AddComponent<BoxCollider>();
            box.isTrigger = true;

            if (body != null)
            {
                box.center = body.center;
                box.size = body.size + new Vector3(0.1f, 0.1f, 0.1f);
            }
            else if (target == bike)
            {
                box.center = new Vector3(0f, 0.9f, 0f);
                box.size = new Vector3(0.7f, 1.9f, 1.9f);
            }
            else
            {
                box.center = new Vector3(0f, 1.5f, 0f);
                box.size = new Vector3(2.6f, 3.0f, 7.0f);
            }

            var trigger = triggerObject.AddComponent<CrashTrigger>();
            trigger.manager = this;
            trigger.owner = target;

        }


        void ClearBuffer()
        {

            if (IsReplaying)
            {
                return;
            }

            frameCount = 0;
            writeIndex = 0;

        }


        void FixedUpdate()
        {

            if (IsReplaying || frames == null)
            {
                return;
            }

            Frame frame = new Frame();
            frame.time = Time.time;

            if (truck != null)
            {
                frame.truckPos = truck.transform.position;
                frame.truckRot = truck.transform.rotation;
            }

            if (bike != null)
            {
                frame.bikePos = bike.transform.position;
                frame.bikeRot = bike.transform.rotation;
            }

            if (doorHinge == null)
            {
                GameObject hingeObj = GameObject.Find("Kapi_Mentese");
                if (hingeObj != null)
                {
                    doorHinge = hingeObj.transform;
                }
            }

            if (doorHinge != null && doorHinge.gameObject.activeInHierarchy)
            {
                frame.hasDoor = true;
                frame.doorLocalRot = doorHinge.localRotation;
            }

            frames[writeIndex] = frame;

            writeIndex = (writeIndex + 1) % frames.Length; // dolunca en eskinin üstüne yazıyor
            frameCount = Mathf.Min(frameCount + 1, frames.Length);

        }


        // 0 = en eski, frameCount - 1 = en yeni
        Frame GetFrame(int index)
        {

            int oldest = (writeIndex - frameCount + frames.Length) % frames.Length;

            return frames[(oldest + index) % frames.Length];

        }


        public void OnTriggerCrash(Collider other)
        {

            OnTriggerCrash(other, bike);

        }


        public void OnTriggerCrash(Collider other, AracHareketi owner)
        {

            if (other.isTrigger)
            {
                return; // kör nokta hacmi de trigger, onu sayma
            }

            if (owner == null)
            {
                owner = bike;
            }

            Rigidbody rb = other.attachedRigidbody;
            AracHareketi vehicle = rb != null ? rb.GetComponent<AracHareketi>() : null;

            if (vehicle == owner)
            {
                return;
            }

            // Araç değilse arızalı araç veya üçgen reflektör gibi engel mi kontrol et
            if (vehicle == null)
            {
                if (IsObstacle(other.transform))
                {
                    TriggerObstacleCrash(owner, other, Mathf.Abs(owner.Hiz));
                }
                return;
            }

            float speed = Mathf.Max(Mathf.Abs(vehicle.Hiz), Mathf.Abs(owner.Hiz));

            CrashInfo info = new CrashInfo();
            info.type = "Vehicle";
            info.hitter = vehicle == bike ? owner : vehicle;
            info.hitVehicle = info.hitter == owner ? vehicle : owner;
            info.speedKmh = speed * 3.6f;
            info.time = Time.time;

            StartCrash(info);

        }


        // Ünal'ın sürüş kodundan gelen event
        void OnVehicleCrash(AracHareketi hitter, AracHareketi hitVehicle, float speed)
        {

            CrashInfo info = new CrashInfo();
            info.type = "Vehicle";
            info.hitter = hitter;
            info.hitVehicle = hitVehicle;
            info.speedKmh = speed * 3.6f;
            info.time = Time.time;

            StartCrash(info);

        }


        void OnBikeHitObstacle(Collider other, float speed)
        {

            HandleObstacleHit(bike, other, speed);

        }


        void OnTruckHitObstacle(Collider other, float speed)
        {

            HandleObstacleHit(truck, other, speed);

        }


        void HandleObstacleHit(AracHareketi hitter, Collider other, float speed)
        {

            if (hitter == null || other == null)
            {
                return;
            }

            // Engel kontrolünü kapıdan önce yap: Arizali_Arac altındaki olası "Kapi" adlarını Door sanmasın
            if (IsObstacle(other.transform))
            {
                TriggerObstacleCrash(hitter, other, Mathf.Abs(speed));
                return;
            }

            if (hitter == bike && IsDoor(other.transform))
            {
                CrashInfo info = new CrashInfo();
                info.type = "Door";
                info.hitter = bike;
                info.hitObject = other;
                info.speedKmh = Mathf.Abs(speed) * 3.6f;
                info.time = Time.time;

                StartCrash(info);
            }

        }


        void TriggerObstacleCrash(AracHareketi hitter, Collider other, float speed)
        {

            // Yapay zeka aracı engele sürterse oyuncuya kaza yazma ve kamerasını açma
            if (roles != null && roles.OyuncuAraci != null && hitter != roles.OyuncuAraci)
            {
                return;
            }

            CrashInfo info = new CrashInfo();
            info.type = "Obstacle";
            info.hitter = hitter;
            info.hitObject = other;
            info.speedKmh = speed * 3.6f;
            info.time = Time.time;

            StartCrash(info);

        }


        bool IsObstacle(Transform t)
        {

            if (obstacleNames == null || obstacleNames.Length == 0)
            {
                return false;
            }

            // Alt mesh collider'ları için parent zincirinde yukarı çık
            for (int i = 0; i < 6 && t != null; i++)
            {
                for (int j = 0; j < obstacleNames.Length; j++)
                {
                    string key = obstacleNames[j];
                    if (!string.IsNullOrEmpty(key) && t.name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }

                t = t.parent;
            }

            return false;

        }


        bool IsDoor(Transform t)
        {

            // collider kapının alt objesinde olabilir, 2 parent yukarı bak
            for (int i = 0; i < 3 && t != null; i++)
            {
                if (t.name.IndexOf(doorName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }

                t = t.parent;
            }

            return false;

        }


        void StartCrash(CrashInfo info)
        {

            if (IsReplaying || info.speedKmh < minCrashSpeedKmh)
            {
                return;
            }

            LastCrash = info;

            Debug.Log("[CrashReplayManager] Crash (" + info.type + ") " + info.hitter.name + " " + info.speedKmh.ToString("0") + " km/h", this);

            if (OnCrash != null)
            {
                OnCrash(info);
            }

            // reset atılır atılmaz kaza olursa kayıt yok, replay atla
            if (frameCount < 2)
            {
                return;
            }

            StartCoroutine(Replay(info));

        }


        IEnumerator Replay(CrashInfo info)
        {

            IsReplaying = true;

            bool isDoorCrash = info.type == "Door";
            bool isVehicleCrash = info.type == "Vehicle";
            bool isObstacleCrash = info.type == "Obstacle";

            bool truckActive = truck != null && truck.gameObject.activeInHierarchy;
            // Kamyon sahnede aktifse kayıttan oynat ki replay sırasında kendi kendine sürmesin
            bool replayTruckPose = !isDoorCrash && truckActive;
            // İki açılı (kamyon + bisiklet) replay yalnızca ikisi çarpıştığında oynar
            bool showBothAngles = isVehicleCrash && truckActive;
            bool showTruckOnly = isObstacleCrash && info.hitter == truck && truckActive;
            bool useDoor = isDoorCrash && doorHinge != null && doorHinge.gameObject.activeInHierarchy;

            AracHareketi[] vehicles = replayTruckPose ? new[] { truck, bike } : new[] { bike };
            RigidbodyInterpolation[] oldInterpolation = new RigidbodyInterpolation[vehicles.Length];

            for (int i = 0; i < vehicles.Length; i++)
            {
                vehicles[i].enabled = false; // sürüş durur, araçları kayıt oynatıyor

                Rigidbody rb = vehicles[i].GetComponent<Rigidbody>();
                if (rb != null)
                {
                    oldInterpolation[i] = rb.interpolation;
                    rb.interpolation = RigidbodyInterpolation.None; // yoksa unity pozisyonu geri çekiyo
                }
            }

            Rigidbody[] doorRbs = useDoor ? doorHinge.GetComponentsInChildren<Rigidbody>(true) : Array.Empty<Rigidbody>();
            RigidbodyInterpolation[] oldDoorInterp = new RigidbodyInterpolation[doorRbs.Length];

            for (int i = 0; i < doorRbs.Length; i++)
            {
                oldDoorInterp[i] = doorRbs[i].interpolation;
                doorRbs[i].interpolation = RigidbodyInterpolation.None;
            }

            Frame last = GetFrame(frameCount - 1);

            ShowLabel("KAZA!");

            yield return new WaitForSecondsRealtime(freezeSeconds);

            if (OnReplayStarted != null)
            {
                OnReplayStarted(info);
            }

            Time.timeScale = slowMotion;

            if (showBothAngles)
            {
                MoveHead(Rol.KamyonSoforu);
                ShowLabel("Tekrar 1/2: Kamyon şoförünün gözünden");
                yield return PlayFrames(last.time, replayTruckPose, false);

                MoveHead(Rol.Bisikletli);
                ShowLabel("Tekrar 2/2: Bisikletlinin gözünden");
                yield return PlayFrames(last.time, replayTruckPose, false);
            }
            else if (showTruckOnly)
            {
                MoveHead(Rol.KamyonSoforu);
                ShowLabel("Tekrar: Kamyon şoförünün gözünden");
                yield return PlayFrames(last.time, replayTruckPose, false);
            }
            else if (isDoorCrash && doorReplayCamera != null && doorReplayCamera.gameObject.activeInHierarchy)
            {
                AlignHead(doorReplayCamera, 0f);
                ShowLabel("Tekrar 1/2: Araç sürücüsünün gözünden");
                yield return PlayFrames(last.time, false, useDoor);

                MoveHead(Rol.Bisikletli);
                ShowLabel("Tekrar 2/2: Bisikletlinin gözünden");
                yield return PlayFrames(last.time, false, useDoor);
            }
            else
            {
                MoveHead(Rol.Bisikletli);
                ShowLabel("Tekrar: Bisikletlinin gözünden");
                yield return PlayFrames(last.time, replayTruckPose, useDoor);
            }

            Time.timeScale = 1f;
            ShowLabel(null);

            ApplyFrame(last, replayTruckPose, useDoor); // araçlar ve kapı kaza anındaki hâlinde kalsın

            for (int i = 0; i < vehicles.Length; i++)
            {
                Rigidbody rb = vehicles[i].GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.interpolation = oldInterpolation[i];
                }
                vehicles[i].enabled = true;
            }

            for (int i = 0; i < doorRbs.Length; i++)
            {
                if (doorRbs[i] != null)
                {
                    doorRbs[i].interpolation = oldDoorInterp[i];
                }
            }

            Rol returnRole = (roles.AktifRol == Rol.KamyonSoforu && !IsRoleActive(Rol.KamyonSoforu))
                ? Rol.Bisikletli
                : roles.AktifRol;
            MoveHead(returnRole);

            IsReplaying = false;
            ClearBuffer(); // aynı kaza tekrar oynamasın

            if (OnReplayFinished != null)
            {
                OnReplayFinished(info);
            }

            if (resetAfterReplay)
            {
                roles.Sifirla();
            }

        }


        // timeScale düşük olduğu için Time.deltaTime ile ilerleyince yavaş oynuyor
        IEnumerator PlayFrames(float endTime, bool includeTruck, bool includeDoor)
        {

            float t = Mathf.Max(endTime - replaySeconds, GetFrame(0).time);
            int index = 0;

            while (true)
            {
                while (index < frameCount - 2 && GetFrame(index + 1).time <= t)
                {
                    index++;
                }

                Frame a = GetFrame(index);
                Frame b = GetFrame(Mathf.Min(index + 1, frameCount - 1));

                float k = 1f;

                if (b.time > a.time)
                {
                    k = Mathf.Clamp01((t - a.time) / (b.time - a.time));
                }

                // iki kayıt arası lerp
                Frame frame = new Frame();
                if (includeTruck)
                {
                    frame.truckPos = Vector3.Lerp(a.truckPos, b.truckPos, k);
                    frame.truckRot = Quaternion.Slerp(a.truckRot, b.truckRot, k);
                }

                frame.bikePos = Vector3.Lerp(a.bikePos, b.bikePos, k);
                frame.bikeRot = Quaternion.Slerp(a.bikeRot, b.bikeRot, k);

                if (includeDoor)
                {
                    if (a.hasDoor && b.hasDoor)
                    {
                        frame.hasDoor = true;
                        frame.doorLocalRot = Quaternion.Slerp(a.doorLocalRot, b.doorLocalRot, k);
                    }
                    else if (b.hasDoor)
                    {
                        frame.hasDoor = true;
                        frame.doorLocalRot = b.doorLocalRot;
                    }
                    else if (a.hasDoor)
                    {
                        frame.hasDoor = true;
                        frame.doorLocalRot = a.doorLocalRot;
                    }
                }

                ApplyFrame(frame, includeTruck, includeDoor);

                if (t >= endTime)
                {
                    break;
                }

                yield return null;

                t = Mathf.Min(t + Time.deltaTime, endTime);
            }

            yield return new WaitForSecondsRealtime(0.8f);

        }


        void ApplyFrame(Frame frame, bool includeTruck, bool includeDoor)
        {

            if (includeTruck && truck != null && truck.gameObject.activeInHierarchy)
            {
                SetVehicle(truck, frame.truckPos, frame.truckRot);
            }

            if (bike != null && bike.gameObject.activeInHierarchy)
            {
                SetVehicle(bike, frame.bikePos, frame.bikeRot);
            }

            if (includeDoor && frame.hasDoor && doorHinge != null && doorHinge.gameObject.activeInHierarchy)
            {
                doorHinge.localRotation = frame.doorLocalRot;
            }

        }


        void SetVehicle(AracHareketi vehicle, Vector3 pos, Quaternion rot)
        {

            Rigidbody rb = vehicle.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = pos;
                rb.rotation = rot;
            }

            vehicle.transform.SetPositionAndRotation(pos, rot);

        }


        bool IsRoleActive(Rol role)
        {

            RolYoneticisi.AracBaglantisi target = role == Rol.KamyonSoforu ? roles.kamyon : roles.bisiklet;
            return target != null && target.koltuk != null && target.koltuk.gameObject.activeInHierarchy;

        }


        // RolYoneticisi.KoltugaHizala ile aynı, RolSec çağırmıyorum çünkü senaryoyu resetliyor
        void MoveHead(Rol role)
        {

            RolYoneticisi.AracBaglantisi target = role == Rol.KamyonSoforu ? roles.kamyon : roles.bisiklet;

            if (roles.xrOrigin == null || target == null || target.koltuk == null || !target.koltuk.gameObject.activeInHierarchy)
            {
                return;
            }

            float eyeHeight = role == Rol.KamyonSoforu ? roles.kamyonGozYuksekligi : roles.bisikletGozYuksekligi;
            AlignHead(target.koltuk, eyeHeight);

        }


        void AlignHead(Transform target, float eyeHeight)
        {

            if (roles.xrOrigin == null || target == null || !target.gameObject.activeInHierarchy)
            {
                return;
            }

            roles.xrOrigin.SetParent(target, false);
            roles.xrOrigin.localPosition = Vector3.zero;
            roles.xrOrigin.localRotation = Quaternion.identity;

            var mouseLook = roles.GetComponent<MasaustuBakis>();

            if (mouseLook != null && MasaustuBakis.Aktif)
            {
                mouseLook.OneBak();
            }

            var origin = roles.xrOrigin.GetComponent<XROrigin>();

            if (origin == null || origin.Camera == null)
            {
                return;
            }

            Vector3 up = target.up;
            Vector3 camForward = Vector3.ProjectOnPlane(origin.Camera.transform.forward, up);
            Vector3 seatForward = Vector3.ProjectOnPlane(target.forward, up);

            if (camForward.sqrMagnitude > 0.0001f)
            {
                origin.RotateAroundCameraUsingOriginUp(Vector3.SignedAngle(camForward, seatForward, up));
            }

            origin.MoveCameraToWorldLocation(target.position + up * eyeHeight);

        }


        // kameranın önünde yazı, null = gizle
        void ShowLabel(string text)
        {

            Camera cam = Camera.main;

            if (label == null && cam != null)
            {
                var labelObject = new GameObject("ReplayLabel");

                label = labelObject.AddComponent<TextMesh>();
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                labelObject.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;

                label.fontSize = 64;
                label.characterSize = 0.012f;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.color = new Color(1f, 0.85f, 0.2f);
            }

            if (label == null)
            {
                return;
            }

            if (cam != null)
            {
                label.transform.SetParent(cam.transform, false);
                label.transform.localPosition = new Vector3(0f, -0.25f, 1.5f);
                label.transform.localRotation = Quaternion.identity;
            }

            label.gameObject.SetActive(text != null);

            if (text != null)
            {
                label.text = text;
            }

        }

    }
}