// MirrorManager.cs

using KorNokta.Surus;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KorNokta.AynaReplay
{
    public class MirrorManager : MonoBehaviour
    {

        public static MirrorManager Instance { get; private set; }

        public string rightMirrorName = "Sag_Ayna";
        public string leftMirrorName = "Sol_Ayna";

        // modelin kendi ayna camının ortası, boyu ve açısı (kamyonun yerel koordinatı), fbx'ten hesapladım
        public Vector3 rightPosition = new Vector3(1.162f, 2.194f, 3.033f);
        public Vector3 leftPosition = new Vector3(-1.287f, 2.194f, 3.033f);

        public Vector2 rightSize = new Vector2(0.205f, 0.597f);
        public Vector2 leftSize = new Vector2(0.205f, 0.597f);

        public float mirrorYaw = 32.7f; // modelin camı şoföre doğru bu kadar dönük
        public float gapFromModel = 0.015f; // modelin camının 1.5 cm önü

        // modeldeki aynalar çöp kasasından daha içerde, oradan arkaya bakınca sadece kasa görünüyo.
        // o yüzden kamera kasanın 20 cm dışında duruyo, görüntüsü aynanın üstüne basılıyo
        public float cameraOutside = 0.2f;

        public float outwardAngle = 9f;
        public float downAngle = 7f;
        public float rightFov = 50f; // sağ ayna bombeli, daha geniş görür
        public float leftFov = 45f;
        public float farClip = 70f;
        public int textureHeight = 512;

        public float activeDistance = 15f; // kafa bundan uzaksa kamera render etmez

        public Transform RightSurface { get; private set; }
        public Transform LeftSurface { get; private set; }
        public Camera RightCamera { get; private set; }
        public Camera LeftCamera { get; private set; }

        RenderTexture rightTexture;
        RenderTexture leftTexture;
        Vector3 eyeLocal;
        float bodyHalfWidth = 1.44f;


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

            if (rightTexture != null) rightTexture.Release();
            if (leftTexture != null) leftTexture.Release();

        }


        void Start()
        {

            Vector3 eye = GetDriverEye();
            eyeLocal = transform.InverseTransformPoint(eye);

            var body = GetComponent<BoxCollider>();

            if (body != null)
            {
                bodyHalfWidth = body.size.x * 0.5f;
            }

            Transform surface;
            Camera cam;

            rightTexture = SetupMirror(rightMirrorName, 1, rightSize, rightFov, eye, out surface, out cam);
            RightSurface = surface;
            RightCamera = cam;

            leftTexture = SetupMirror(leftMirrorName, -1, leftSize, leftFov, eye, out surface, out cam);
            LeftSurface = surface;
            LeftCamera = cam;

        }


        Vector3 GetDriverEye()
        {

            var roles = RolYoneticisi.Ornek;

            // RolYoneticisi koltuğa hizalarken de aynı noktayı kullanıyor
            if (roles != null && roles.kamyon != null && roles.kamyon.koltuk != null)
            {
                return roles.kamyon.koltuk.position + roles.kamyon.koltuk.up * roles.kamyonGozYuksekligi;
            }

            return transform.position + Vector3.up * 2.7f;

        }


        // side: 1 = sağ, -1 = sol
        RenderTexture SetupMirror(string mirrorName, int side, Vector2 size, float fov, Vector3 eye, out Transform surface, out Camera cam)
        {

            surface = null;
            cam = null;

            Transform holder = transform.Find(mirrorName);

            if (holder == null)
            {
                Debug.LogWarning("[MirrorManager] " + mirrorName + " not found", this);
                return null;
            }

            int height = Mathf.Max(64, textureHeight);
            int width = Mathf.Max(32, Mathf.RoundToInt(height * size.x / size.y));

            var texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            texture.name = mirrorName + "_RT";
            texture.Create();

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            // ayna yüzeyi
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = mirrorName + "_Surface";
            Destroy(quad.GetComponent<Collider>()); // araç çarpışmasına karışmasın

            surface = quad.transform;
            surface.SetParent(transform, false);
            surface.position = holder.position;
            surface.rotation = Quaternion.LookRotation(holder.position - eye, transform.up); // quad göze dönük
            surface.localScale = new Vector3(size.x, size.y, 1f);

            var mat = new Material(shader);
            mat.name = mirrorName + "_Mat";
            mat.mainTexture = texture;
            mat.mainTextureScale = new Vector2(-1f, 1f); // ayna = sağ sol ters
            mat.mainTextureOffset = new Vector2(1f, 0f);

            var quadRenderer = quad.GetComponent<MeshRenderer>();
            quadRenderer.sharedMaterial = mat;
            quadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            quadRenderer.receiveShadows = false;

            // çerçeve
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = mirrorName + "_Frame";
            Destroy(frame.GetComponent<Collider>());

            frame.transform.SetParent(surface, false);
            frame.transform.localPosition = new Vector3(0f, 0f, 0.008f); // ayna ile modelin camı arasında
            frame.transform.localScale = new Vector3(1.06f, 1.04f, 0.005f);

            var frameMat = new Material(shader);
            frameMat.color = new Color(0.05f, 0.05f, 0.05f);

            var frameRenderer = frame.GetComponent<MeshRenderer>();
            frameRenderer.sharedMaterial = frameMat;
            frameRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // kamera: arkaya bakıyor, biraz dışa dönük
            // yaw 180 = tam arka, sağ ayna için açıyı azaltınca sağa döner
            var camObject = new GameObject(mirrorName + "_Camera");
            camObject.transform.SetParent(transform, false);
            camObject.transform.position = holder.position;
            camObject.transform.localRotation = Quaternion.Euler(downAngle, 180f - side * outwardAngle, 0f);

            cam = camObject.AddComponent<Camera>();
            cam.targetTexture = texture;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = farClip;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.depth = -10;

            // FPS için
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderShadows = false;
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            camData.requiresDepthOption = CameraOverrideOption.Off;
            camData.requiresColorOption = CameraOverrideOption.Off;

            return texture;

        }


        void LateUpdate()
        {

            Camera mainCam = Camera.main;

            if (mainCam == null)
            {
                return;
            }

            // her frame uyguluyorum ki play modda inspectordan değiştirince hemen görünsün
            PlaceMirror(RightSurface, RightCamera, rightPosition, rightSize, rightFov, 1);
            PlaceMirror(LeftSurface, LeftCamera, leftPosition, leftSize, leftFov, -1);

            UpdateCamera(RightCamera, RightSurface, mainCam.transform.position);
            UpdateCamera(LeftCamera, LeftSurface, mainCam.transform.position);

        }


        void PlaceMirror(Transform surface, Camera cam, Vector3 pos, Vector2 size, float fov, int side)
        {

            if (surface == null || cam == null)
            {
                return;
            }

            // modelin camıyla aynı açı, quad'ın görünen yüzü şoföre bakıyo
            Quaternion rot = Quaternion.Euler(0f, side * mirrorYaw, 0f);

            surface.localRotation = rot;
            surface.localPosition = pos - rot * Vector3.forward * gapFromModel; // camın biraz önü
            surface.localScale = new Vector3(size.x, size.y, 1f);

            cam.transform.localPosition = new Vector3(side * (bodyHalfWidth + cameraOutside), pos.y, pos.z);
            cam.transform.localRotation = Quaternion.Euler(downAngle, 180f - side * outwardAngle, 0f);
            cam.fieldOfView = fov;
            cam.farClipPlane = farClip;

        }


        void UpdateCamera(Camera cam, Transform surface, Vector3 head)
        {

            if (cam == null || surface == null)
            {
                return;
            }

            Vector3 diff = surface.position - head;

            bool inFront = Vector3.Dot(surface.forward, diff) > 0f;
            bool near = diff.sqrMagnitude < activeDistance * activeDistance;

            cam.enabled = inFront && near;

        }

    }
}

// MirrorManager.cs
