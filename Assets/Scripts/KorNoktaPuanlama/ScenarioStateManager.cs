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
    public bool isTrainingMode = true; // true: Eðitim (kör noktalar görünür), false: Sýnav (gizli)

    [Header("Modül 3 Yöneticileri")]
    public BlindSpotManager blindSpotManager;
    public MirrorScoreManager mirrorScoreManager;
    public BehaviorScoreManager behaviorScoreManager;
    public MirrorLookDetector mirrorLookDetector;
    public CyclistShoulderCheckDetector cyclistShoulderDetector;

    private RolYoneticisi rolYoneticisi;
    private Rol lastSyncedRole;
    private bool hasInitializedRole = false;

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

        // Gerçeðe yakýn kamyon ana aynasý ayarlarý (arka þeridi gösterir, yan dibi göstermez)
        if (KorNokta.AynaReplay.MirrorManager.Instance != null)
        {
            var mirror = KorNokta.AynaReplay.MirrorManager.Instance;
            mirror.rightFov = 35f;      // Sað ayna (hafif dýþbükey, arka sað þeridi rahat görür)
            mirror.leftFov = 32f;       // Sol ayna (arka sol þerit ve kasa hizasý)
            mirror.outwardAngle = 2.5f; 
            mirror.downAngle = 2.5f;   
        }

        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            SetTrainingMode(!isTrainingMode);
            Debug.Log($"[MOD DEÐÝÞTÝ] Aktif Mod: {(isTrainingMode ? "EÐÝTÝM (Kör Noktalar Açýk)" : "SINAV (Kör Noktalar Gizli)")}");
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

    // Senaryo sýfýrlandýðýnda (örneðin kaza replay'i bitip reset atýldýðýnda) mevcut rolü yeniden baþlat
    private void OnScenarioReset()
    {
        if (rolYoneticisi != null)
            SyncWithRolYoneticisi(rolYoneticisi.AktifRol, resetScore: true);
    }

    // 4. Kiþinin UI (Ana Menü / Mod Seçimi) butonlarýndan çaðýracaðý metotlar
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
                    mirrorScoreManager.totalScore = 0;

                if (behaviorScoreManager != null)
                    behaviorScoreManager.StartTrackingForRole(asTruck: true, resetRoleScore: resetScore);

                SetRoleDetectors(isTruck: true, isCyclist: false);
                Debug.Log($"[DURUM] Kamyon Sürücüsü Modu Aktif ({(isTrainingMode ? "Eðitim" : "Sýnav")})");
                break;

            case SimulationState.CyclistMode:
                // Bisikletli rolünde de eðitim modundaysa kör noktalar görünür kalýr, sýnavda gizlenir
                if (blindSpotManager != null)
                    blindSpotManager.SetTrainingMode(isTrainingMode);

                if (mirrorScoreManager != null && resetScore)
                    mirrorScoreManager.totalScore = 0;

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
            ? "MOD: EÐÝTÝM (Kör Noktalar Açýk)\n[M] Tuþu: Sýnav Moduna Geç"
            : "MOD: SINAV (Kör Noktalar Gizli)\n[M] Tuþu: Eðitim Moduna Geç";

        GUI.Box(new Rect(Screen.width - 310, 15, 295, 55), modMetni, style);
    } 

    // Inspector'dan hýzlý test komutlarý
    [ContextMenu("TEST - Eðitim Modunu Aç")]
    public void TestEnableTraining() => SetTrainingMode(true);

    [ContextMenu("TEST - Sýnav Modunu Aç (Kör Noktalar Gizli)")]
    public void TestEnableExam() => SetTrainingMode(false);

    [ContextMenu("TEST - Senaryoyu Bitir ve Karneyi Gör")]
    public void TestFinishScenario() => CompleteScenario();
}

