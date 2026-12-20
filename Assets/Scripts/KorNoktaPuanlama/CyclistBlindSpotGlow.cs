using UnityEngine;

public class CyclistBlindSpotGlow : MonoBehaviour
{
    [Header("Yöneticiler")]
    public BlindSpotManager blindSpotManager;
    public ScenarioStateManager scenarioStateManager;

    [Header("Parlama Ayarlarý")]
    public Color glowColor = new Color(1f, 0.75f, 0f); // Parlak Sarý-Turuncu 
    public float glowIntensity = 2.0f;
    public float pulseSpeed = 4.0f;

    private Renderer[] renderers;
    private MaterialPropertyBlock propBlock;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        propBlock = new MaterialPropertyBlock();

       
        foreach (var r in renderers)
        {
            foreach (var mat in r.materials)
            {
                mat.EnableKeyword("_EMISSION");
            }
        }
    }

    private void Update()
    {
        if (blindSpotManager == null || scenarioStateManager == null)
            return;

        bool isInBlindSpot = blindSpotManager.frontOccupied ||
                             blindSpotManager.rearOccupied ||
                             blindSpotManager.leftOccupied ||
                             blindSpotManager.rightOccupied;

        // Sadece Eðitim Modu'nda ve kör noktadayken 
        bool shouldGlow = scenarioStateManager.isTrainingMode && isInBlindSpot;

        Color finalColor = Color.black;
        if (shouldGlow)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            finalColor = glowColor * (glowIntensity * (0.6f + 0.4f * pulse));
        }

        foreach (var r in renderers)
        {
            r.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionColorId, finalColor);
            r.SetPropertyBlock(propBlock);
        }
    }
}