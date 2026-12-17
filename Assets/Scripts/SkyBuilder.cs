using UnityEngine;
using UnityEngine.Rendering;

// =====================================================================
//  SKY & LIGHTING
//  GRAPHICS CONCEPTS: directional light (sun) with shadows, ambient light,
//  exponential fog, vertex-colour gradient mesh, billboard.
// =====================================================================
public static class SkyBuilder
{
    public static readonly Color FogColor = new Color(0.55f, 0.15f, 0.45f);

    static Vector3 Dir(float azDeg, float elDeg)
    {
        float az = azDeg * Mathf.Deg2Rad, el = elDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
    }

    static Color SkyColor(float y)
    {
        Color glow = new Color(1.0f, 0.42f, 0.38f);
        if (y < -0.02f) return FogColor;
        if (y < 0f) return Color.Lerp(FogColor, glow, (y + 0.02f) / 0.02f);
        Color[] c = {
            glow,
            new Color(0.95f, 0.25f, 0.55f),
            new Color(0.5f, 0.12f, 0.6f),
            new Color(0.16f, 0.07f, 0.38f),
            new Color(0.03f, 0.02f, 0.16f)
        };
        float[] s = { 0f, 0.08f, 0.25f, 0.6f, 1f };
        for (int i = 0; i < s.Length - 1; i++)
            if (y <= s[i + 1]) return Color.Lerp(c[i], c[i + 1], Mathf.InverseLerp(s[i], s[i + 1], y));
        return c[c.Length - 1];
    }

    public static void Build(Transform parent, Camera cam)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0013f;
        RenderSettings.fogColor = FogColor;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.34f, 0.22f, 0.5f);
        RenderSettings.skybox = null;

        // Sky dome (vertex-colour gradient, unlit). Drawn just after opaque geometry.
        var dome = new GameObject("SkyDome");
        dome.transform.SetParent(parent, false);
        dome.transform.localScale = Vector3.one * 2500f;
        dome.AddComponent<MeshFilter>().sharedMesh = MeshUtil.SkyDome(SkyColor);
        var dr = dome.AddComponent<MeshRenderer>();
        dr.sharedMaterial = Mats.Sprite(Color.white, null, 2990);
        dr.shadowCastingMode = ShadowCastingMode.Off;
        dr.receiveShadows = false;

        // Striped retro sun (billboard at infinity)
        Vector3 sunDir = Dir(75f, 7f);
        var sun = MeshUtil.Prim(PrimitiveType.Quad, parent, "SunDisc", Vector3.zero, Vector3.one * 380f,
                                Mats.Sprite(Color.white, Tex.Sun(), 3000), false, false);

        // Directional light
        var lg = new GameObject("Sun");
        lg.transform.SetParent(parent, false);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 0.62f, 0.5f);
        l.intensity = 1.25f;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.8f;
        lg.transform.rotation = Quaternion.LookRotation(-Dir(75f, 22f));
        RenderSettings.sun = l;
        QualitySettings.shadowDistance = 160f;

        var f = parent.gameObject.AddComponent<SkyFollow>();
        f.dome = dome.transform; f.sun = sun.transform; f.cam = cam; f.sunDir = sunDir;
    }
}

/// <summary>Keeps the sky centred on the camera so it appears infinitely far away.</summary>
[DefaultExecutionOrder(100)]
public class SkyFollow : MonoBehaviour
{
    public Transform dome, sun;
    public Camera cam;
    public Vector3 sunDir;

    void LateUpdate()
    {
        if (cam == null) return;
        dome.position = cam.transform.position;
        sun.position = cam.transform.position + sunDir * 1800f;
        sun.rotation = cam.transform.rotation;
    }
}
