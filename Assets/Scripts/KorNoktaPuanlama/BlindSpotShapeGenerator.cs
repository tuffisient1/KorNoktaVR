using UnityEngine;

[ExecuteInEditMode]
public class BlindSpotShapeGenerator : MonoBehaviour
{
    [Header("Materyal ve Yükseklik")]
    public Material korNoktaMateryali;
    public float hacimYuksekligi = 1.6f;
    public float yerdenYukseklik = 0.05f;

    [Header("1. Ön Kör Nokta Köþeleri (X, Z)")]
    public Vector2[] onNoktalar = new Vector2[]
    {
        new Vector2(-1.48f, 4.70f),
        new Vector2( 1.48f, 4.70f),
        new Vector2( 1.63f, 6.90f),
        new Vector2(-1.63f, 6.90f)
    };

    [Header("2. Arka Kör Nokta Köþeleri (X, Z)")]
    public Vector2[] arkaNoktalar = new Vector2[]
    {
        new Vector2(-1.48f, -7.90f),
        new Vector2( 1.48f, -7.90f),
        new Vector2( 1.48f, -4.40f),
        new Vector2(-1.48f, -4.40f)
    };

    [Header("3. Sol Kör Nokta Köþeleri (X, Z)")]
    public Vector2[] solNoktalar = new Vector2[]
    {
        new Vector2(-1.48f,  3.10f),
        new Vector2(-1.48f, -3.80f),
        new Vector2(-2.68f,  1.20f)
    };

    [Header("4. Sað Kör Nokta Köþeleri (X, Z)")]
    public Vector2[] sagNoktalar = new Vector2[]
    {
        new Vector2(1.48f,  4.40f),
        new Vector2(3.98f,  2.80f),
        new Vector2(1.48f, -4.40f)
    };

    [Header("Oluþturulan Bölgeler")]
    public Transform generatedRoot;

    [ContextMenu("Kör Nokta Hacimlerini Oluþtur / Güncelle")]
    public void HacimleriOlustur()
    {
        if (generatedRoot == null)
        {
            Transform existing = transform.Find("GeneratedBlindSpotZones");

            if (existing == null)
            {
                GameObject root = new GameObject("GeneratedBlindSpotZones");
                root.transform.SetParent(transform, false);
                generatedRoot = root.transform;
            }
            else
            {
                generatedRoot = existing;
            }
        }

        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = generatedRoot.GetChild(i);
            MeshFilter filter = child.GetComponent<MeshFilter>();

            if (filter != null && filter.sharedMesh != null)
            {
                DestroyImmediate(filter.sharedMesh);
            }

            DestroyImmediate(child.gameObject);
        }

        BolgeYarat("KorNokta_On", BlindSpotType.Front, onNoktalar);
        BolgeYarat("KorNokta_Arka", BlindSpotType.Rear, arkaNoktalar);
        BolgeYarat("KorNokta_Sol", BlindSpotType.Left, solNoktalar);
        BolgeYarat("KorNokta_Sag", BlindSpotType.Right, sagNoktalar);
    }

    private void BolgeYarat(string ad, BlindSpotType tip, Vector2[] tabanNoktalari)
    {
        if (tabanNoktalari == null || tabanNoktalari.Length < 3)
            return;

        GameObject obj = new GameObject(ad);
        obj.transform.SetParent(generatedRoot, false);

        MeshFilter mf = obj.AddComponent<MeshFilter>();
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        MeshCollider mc = obj.AddComponent<MeshCollider>();

        Mesh mesh = PrizmaMeshOlustur(tabanNoktalari, yerdenYukseklik, yerdenYukseklik + hacimYuksekligi);
        mesh.name = ad + "_Mesh";

        mf.sharedMesh = mesh;
        if (korNoktaMateryali != null)
            mr.sharedMaterial = korNoktaMateryali;

        mc.sharedMesh = mesh;
        mc.convex = true;
        mc.isTrigger = true;

        int blindSpotLayer = LayerMask.NameToLayer("BlindSpot");
        if (blindSpotLayer != -1)
            obj.layer = blindSpotLayer;

        BlindSpotZone zone = obj.AddComponent<BlindSpotZone>();
        zone.zoneType = tip;
    }

    private Mesh PrizmaMeshOlustur(Vector2[] pts, float altY, float ustY)
    {
        int n = pts.Length;
        Vector3[] vertices = new Vector3[n * 2];

        for (int i = 0; i < n; i++)
        {
            vertices[i] = new Vector3(pts[i].x, altY, pts[i].y);
            vertices[i + n] = new Vector3(pts[i].x, ustY, pts[i].y);
        }

        float alan = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 p1 = pts[i];
            Vector2 p2 = pts[(i + 1) % n];
            alan += (p2.x - p1.x) * (p2.y + p1.y);
        }
        bool saatYonu = alan > 0f;

        var tris = new System.Collections.Generic.List<int>();

        for (int i = 1; i < n - 1; i++)
        {
            if (saatYonu)
            {
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
                tris.Add(n); tris.Add(n + i); tris.Add(n + i + 1);
            }
            else
            {
                tris.Add(0); tris.Add(i); tris.Add(i + 1);
                tris.Add(n); tris.Add(n + i + 1); tris.Add(n + i);
            }
        }

        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            int b0 = i, b1 = next;
            int t0 = i + n, t1 = next + n;

            if (saatYonu)
            {
                tris.Add(b0); tris.Add(b1); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(t0);
            }
            else
            {
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
            }
        }

        Mesh m = new Mesh();
        m.vertices = vertices;
        m.triangles = tris.ToArray();
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}