using UnityEngine;
using KorNokta.Surus;
using UnityEngine.InputSystem;
public enum SimulationState
{
    MainMenu,
    TruckDriverMode,
    CyclistMode,
    ScenarioCompleted
}

public class ScenarioStateManager : MonoBehaviour
{
    [Header("Mevcut Durum")]
    public SimulationState currentState = SimulationState.MainMenu;
    public bool isTrainingMode = true; // true: Eğitim (kör noktalar görünür), false: Sınav (gizli)

    [Header("Modül 3 Yöneticileri")]
    public BlindSpotManager blindSpotManager;
    public MirrorScoreManager mirrorScoreManager;
    public BehaviorScoreManager behaviorScoreManager;
    public MirrorLookDetector mirrorLookDetector;
    public CyclistShoulderCheckDetector cyclistShoulderDetector;

    private RolYoneticisi rolYoneticisi;
    private Rol lastSyncedRole;
    private bool hasInitializedRole = false;

    void Awake()
    {
        // sahnede boş bırakılmışsa bul (ayna sayaçları ve kör nokta bilgisi için gerekli)
        if (mirrorScoreManager == null) mirrorScoreManager = FindFirstObjectByType<MirrorScoreManager>();
        if (blindSpotManager == null) blindSpotManager = FindFirstObjectByType<BlindSpotManager>();
    }

    void Start()
    {
        rolYoneticisi = RolYoneticisi.Ornek;

        if (rolYoneticisi != null)
        {
            rolYoneticisi.SenaryoSifirlandi += OnScenarioReset;
            SyncWithRolYoneticisi(rolYoneticisi.AktifRol, resetScore: true);
        }
        else
        {
            
            StartTruckScenario(isTrainingMode);
        }
    }

    void OnDestroy()
    {
        if (rolYoneticisi != null)
            rolYoneticisi.SenaryoSifirlandi -= OnScenarioReset;
    }

    void Update()
    {

        // Gerçeğe yakın kamyon ana aynası ayarları (arka şeridi gösterir, yan dibi göstermez)
        if (KorNokta.AynaReplay.MirrorManager.Instance != null)
        {
            var mirror = KorNokta.AynaReplay.MirrorManager.Instance;
            mirror.rightFov = 35f;      // Sağ ayna (hafif dışbükey, arka sağ şeridi rahat görür)
            mirror.leftFov = 32f;       // Sol ayna (arka sol şerit ve kasa hizası)
            mirror.outwardAngle = 2.5f; 
            mirror.downAngle = 2.5f;   
        }

        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            SetTrainingMode(!isTrainingMode);
            Debug.Log($"[MOD DEĞİŞTİ] Aktif Mod: {(isTrainingMode ? "EĞİTİM (Kör Noktalar Açık)" : "SINAV (Kör Noktalar Gizli)")}");
        } 
       
        if (rolYoneticisi == null)
        {
            rolYoneticisi = RolYoneticisi.Ornek;
            if (rolYoneticisi != null)
                rolYoneticisi.SenaryoSifirlandi += OnScenarioReset;
        }

        //if (rolYoneticisi != null && (!hasInitializedRole || rolYoneticisi.AktifRol != lastSyncedRole)) degistirildi
        if (currentState != SimulationState.MainMenu && rolYoneticisi != null && (!hasInitializedRole || rolYoneticisi.AktifRol != lastSyncedRole))
        {
            SyncWithRolYoneticisi(rolYoneticisi.AktifRol, resetScore: true);
        }
    }

    private void SyncWithRolYoneticisi(Rol activeRole, bool resetScore)
    {
        lastSyncedRole = activeRole;
        hasInitializedRole = true;

        if (activeRole == Rol.KamyonSoforu)
        {
            ChangeState(SimulationState.TruckDriverMode, resetScore);
        }
        else if (activeRole == Rol.Bisikletli)
        {
            ChangeState(SimulationState.CyclistMode, resetScore);
        }
    }

    // Senaryo sıfırlandığında (örneğin kaza replay'i bitip reset atıldığında) mevcut rolü yeniden başlat
    private void OnScenarioReset()
    {
        if (rolYoneticisi != null)
            SyncWithRolYoneticisi(rolYoneticisi.AktifRol, resetScore: true);
    }

    // 4. Kişinin UI (Ana Menü / Mod Seçimi) butonlarından çağıracağı metotlar
    public void SetTrainingMode(bool training)
    {
        isTrainingMode = training;
        if (blindSpotManager != null)
            blindSpotManager.SetTrainingMode(isTrainingMode);
    }

    public void StartTruckScenario(bool training)
    {
        isTrainingMode = training;
        ChangeState(SimulationState.TruckDriverMode, resetScore: true);
    }

    public void SwitchToCyclistRole()
    {
        ChangeState(SimulationState.CyclistMode, resetScore: true);
    }

    public void CompleteScenario()
    {
        ChangeState(SimulationState.ScenarioCompleted, resetScore: false);
    }

    public void ChangeState(SimulationState newState, bool resetScore = true)
    {
        currentState = newState;

        switch (currentState)
        {
            case SimulationState.MainMenu:
                if (behaviorScoreManager != null) behaviorScoreManager.StopTracking();
                SetRoleDetectors(isTruck: false, isCyclist: false);
                break;

            case SimulationState.TruckDriverMode:
                if (blindSpotManager != null)
                    blindSpotManager.SetTrainingMode(isTrainingMode);

                if (mirrorScoreManager != null && resetScore)
                    mirrorScoreManager.ResetChecks();

                if (behaviorScoreManager != null)
                    behaviorScoreManager.StartTrackingForRole(asTruck: true, resetRoleScore: resetScore);

                SetRoleDetectors(isTruck: true, isCyclist: false);
                Debug.Log($"[DURUM] Kamyon Sürücüsü Modu Aktif ({(isTrainingMode ? "Eğitim" : "Sınav")})");
                break;

            case SimulationState.CyclistMode:
                // Bisikletli rolünde de eğitim modundaysa kör noktalar görünür kalır, sınavda gizlenir
                if (blindSpotManager != null)
                    blindSpotManager.SetTrainingMode(isTrainingMode);

                if (mirrorScoreManager != null && resetScore)
                    mirrorScoreManager.ResetChecks();

                if (behaviorScoreManager != null)
                    behaviorScoreManager.StartTrackingForRole(asTruck: false, resetRoleScore: resetScore);

                SetRoleDetectors(isTruck: false, isCyclist: true);
                Debug.Log("[DURUM] Bisikletli Rolü Aktif!");
                break;

            case SimulationState.ScenarioCompleted:
                if (behaviorScoreManager != null)
                    behaviorScoreManager.FinishEvaluation();

                SetRoleDetectors(isTruck: false, isCyclist: false);
                break;
        }
    }

    private void SetRoleDetectors(bool isTruck, bool isCyclist)
    {
        if (mirrorLookDetector != null)
            mirrorLookDetector.isTruckDriverMode = isTruck;

        if (cyclistShoulderDetector != null)
            cyclistShoulderDetector.isCyclistMode = isCyclist;
    }
    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 16;
        style.normal.textColor = isTrainingMode ? Color.green : Color.yellow;
        style.alignment = TextAnchor.MiddleCenter;

        string modMetni = isTrainingMode
            ? "MOD: EĞİTİM (Kör Noktalar Açık)\n[M] Tuşu: Sınav Moduna Geç"
            : "MOD: SINAV (Kör Noktalar Gizli)\n[M] Tuşu: Eğitim Moduna Geç";

        GUI.Box(new Rect(Screen.width - 310, 15, 295, 55), modMetni, style);
    } 

    // Inspector'dan hızlı test komutları
    [ContextMenu("TEST - Eğitim Modunu Aç")]
    public void TestEnableTraining() => SetTrainingMode(true);

    [ContextMenu("TEST - Sınav Modunu Aç (Kör Noktalar Gizli)")]
    public void TestEnableExam() => SetTrainingMode(false);

    [ContextMenu("TEST - Senaryoyu Bitir ve Karneyi Gör")]
    public void TestFinishScenario() => CompleteScenario();
}

