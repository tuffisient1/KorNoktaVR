using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BlindSpotShapeGenerator))]
public class BlindSpotShapeGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        BlindSpotShapeGenerator gen = (BlindSpotShapeGenerator)target;
        GUILayout.Space(8);
        if (GUILayout.Button("Kör Nokta Hacimlerini Oluþtur / Güncelle"))
        {
            gen.HacimleriOlustur();
        }
    }

    private void OnSceneGUI()
    {
        BlindSpotShapeGenerator gen = (BlindSpotShapeGenerator)target;
        Transform t = gen.transform;
        float handleY = gen.yerdenYukseklik + gen.hacimYuksekligi;

        bool changed = false;
        changed |= DrawHandles(gen, t, ref gen.onNoktalar, handleY, Color.cyan);
        changed |= DrawHandles(gen, t, ref gen.arkaNoktalar, handleY, Color.yellow);
        changed |= DrawHandles(gen, t, ref gen.solNoktalar, handleY, Color.green);
        changed |= DrawHandles(gen, t, ref gen.sagNoktalar, handleY, Color.red);

        if (changed)
        {
            EditorUtility.SetDirty(gen);
            gen.HacimleriOlustur();
        }
    }

    private bool DrawHandles(BlindSpotShapeGenerator gen, Transform t, ref Vector2[] pts, float y, Color color)
    {
        if (pts == null) return false;

        Handles.color = color;
        bool changed = false;

        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 worldPos = t.TransformPoint(new Vector3(pts[i].x, y, pts[i].y));

            EditorGUI.BeginChangeCheck();
            Vector3 newWorldPos = Handles.FreeMoveHandle(
                worldPos,
                0.2f,
                Vector3.zero,
                Handles.SphereHandleCap
            );

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(gen, "Kör Nokta Köþesi Taþý");
                Vector3 localPos = t.InverseTransformPoint(newWorldPos);
                pts[i] = new Vector2(localPos.x, localPos.z);
                changed = true;
            }
        }

        return changed;
    }
}