using UnityEngine;
using UnityEngine.Rendering;

// =====================================================================
//  Everything visual and audible in Mini Drift is generated in code,
//  so the project needs NO imported assets.
//  GRAPHICS CONCEPTS HERE: materials & material properties, texture
//  mapping (procedural textures, UV tiling, emission maps), mesh creation.
// =====================================================================

/// <summary>Material factory. Picks the right shader for Built-in or URP.</summary>
public static class Mats
{
    static Shader litShader, spriteShader;

    static Shader LitShader()
    {
        if (litShader != null) return litShader;
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        litShader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        if (litShader == null) litShader = Shader.Find("Standard");
        if (litShader == null) litShader = Shader.Find("Sprites/Default");
        return litShader;
    }

    /// <summary>Lit PBR material with optional texture and emission (glow).</summary>
    public static Material Make(Color color, float smooth = 0.5f, float metal = 0f,
                                Color? emission = null, Texture albedo = null,
                                Texture emissionMap = null, Vector2? tiling = null)
    {
        var m = new Material(LitShader());
        m.color = color;
        if (albedo != null) m.mainTexture = albedo;
        if (tiling.HasValue) m.mainTextureScale = tiling.Value;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return m;
    }

    /// <summary>Unlit, alpha-blended, vertex-colour material (sky, sun, particles, trails).</summary>
    public static Material Sprite(Color color, Texture tex = null, int queue = -1)
    {
        if (spriteShader == null) spriteShader = Shader.Find("Sprites/Default");
        var m = new Material(spriteShader);
        m.color = color;
        if (tex != null) m.mainTexture = tex;
        if (queue > 0) m.renderQueue = queue;
        return m;
    }

    /// <summary>Zero-friction physics material so the car slides along walls.</summary>
    public static void MakeSlippery(Collider c, float bounce = 0.15f)
    {
#if UNITY_6000_0_OR_NEWER
        var pm = new PhysicsMaterial("Slip");
        pm.dynamicFriction = 0f; pm.staticFriction = 0f; pm.bounciness = bounce;
        pm.frictionCombine = PhysicsMaterialCombine.Minimum;
        pm.bounceCombine = PhysicsMaterialCombine.Maximum;
#else
        var pm = new PhysicMaterial("Slip");
        pm.dynamicFriction = 0f; pm.staticFriction = 0f; pm.bounciness = bounce;
        pm.frictionCombine = PhysicMaterialCombine.Minimum;
        pm.bounceCombine = PhysicMaterialCombine.Maximum;
#endif
        c.sharedMaterial = pm;
    }
}

/// <summary>Procedurally painted textures (texture mapping).</summary>
public static class Tex
{
    static Texture2D Build(int w, int h, System.Func<int, int, Color> f,
                           TextureWrapMode wrap = TextureWrapMode.Repeat,
                           bool mips = true, FilterMode fm = FilterMode.Bilinear)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, mips);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.wrapMode = wrap;
        t.filterMode = fm;
        t.anisoLevel = 8;
        t.Apply(mips);
        return t;
    }

    static float Hash(int a, int b, int c)
    {
        float s = Mathf.Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f;
        return s - Mathf.Floor(s);
    }

    static Color Dim(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, 1f); }

    /// <summary>Asphalt with neon edge lines (left cyan, right magenta) and a dashed centre line.
    /// u = across the road, v = along the road.</summary>
    public static Texture2D Road(bool glow)
    {
        Color cyan = new Color(0.1f, 0.95f, 1f), mag = new Color(1f, 0.15f, 0.75f);
        return Build(128, 256, (x, y) =>
        {
            float u = (x + 0.5f) / 128f, v = (y + 0.5f) / 256f;
            bool left = u < 0.035f, right = u > 0.965f;
            bool dash = Mathf.Abs(u - 0.5f) < 0.012f && v < 0.5f;
            bool inner = (u > 0.075f && u < 0.082f) || (u > 0.918f && u < 0.925f);
            if (left) return cyan;
            if (right) return mag;
            if (dash) return glow ? new Color(1f, 0.85f, 1f) : Color.white;
            if (inner) return glow ? new Color(0.25f, 0.15f, 0.4f) : new Color(0.4f, 0.35f, 0.5f);
            if (glow) return Color.black;
            float g = 0.07f + Random.value * 0.035f;
            return new Color(g, g * 0.95f, g * 1.5f, 1f);
        });
    }

    /// <summary>Synthwave floor grid. One tile = two grid cells.</summary>
    public static Texture2D Grid(bool glow)
    {
        return Build(256, 256, (x, y) =>
        {
            bool line = x < 3 || y < 3 || (x >= 128 && x < 131) || (y >= 128 && y < 131);
            if (glow) return line ? new Color(1f, 0.25f, 0.9f) : Color.black;
            return line ? new Color(0.85f, 0.2f, 0.9f) : new Color(0.06f, 0.025f, 0.11f, 1f);
        });
    }

    /// <summary>Night-time building facade with randomly lit windows.</summary>
    public static Texture2D Windows(int variant, bool glow)
    {
        return Build(64, 128, (x, y) =>
        {
            int cx = x / 8, cy = y / 8, px = x % 8, py = y % 8;
            bool inWin = px >= 1 && px <= 6 && py >= 2 && py <= 5;
            float h = Hash(cx, cy, variant);
            bool lit = inWin && h > 0.55f;
            Color wc = h > 0.9f ? new Color(1f, 0.8f, 0.3f) : (h > 0.72f ? new Color(1f, 0.25f, 0.75f) : new Color(0.2f, 0.9f, 1f));
            if (glow) return lit ? wc : Color.black;
            Color body = variant == 0 ? new Color(0.07f, 0.05f, 0.16f, 1f)
                       : variant == 1 ? new Color(0.05f, 0.06f, 0.17f, 1f)
                                      : new Color(0.10f, 0.04f, 0.14f, 1f);
            if (inWin) return lit ? wc : Dim(body, 0.5f);
            return body;
        });
    }

    /// <summary>Speed-boost pad: chevrons pointing along +v (forward).</summary>
    public static Texture2D Pad(bool glow)
    {
        Color on = new Color(1f, 0.72f, 0.15f);
        return Build(128, 256, (x, y) =>
        {
            float u = (x + 0.5f) / 128f - 0.5f, v = (y + 0.5f) / 256f;
            float a = Mathf.Abs(u);
            bool chev = Mathf.Repeat(v * 3f + a * 0.9f, 1f) < 0.32f && a < 0.46f;
            bool border = a > 0.465f;
            bool lit = chev || border;
            if (glow) return lit ? on : Color.black;
            return lit ? on : new Color(0.06f, 0.045f, 0.03f, 1f);
        });
    }

    /// <summary>Black and white chequered flag pattern, 8x2 cells.</summary>
    public static Texture2D Checker()
    {
        return Build(64, 16, (x, y) => (((x / 8) + (y / 8)) % 2 == 0) ? Color.white : new Color(0.04f, 0.04f, 0.06f, 1f),
                     TextureWrapMode.Repeat, false, FilterMode.Point);
    }

    /// <summary>Soft round blob (smoke particles, lamp discs).</summary>
    public static Texture2D Soft()
    {
        return Build(64, 64, (x, y) =>
        {
            float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01(1f - d);
            a *= a;
            return new Color(1f, 1f, 1f, a);
        }, TextureWrapMode.Clamp, false);
    }

    /// <summary>Retro striped sunset disc.</summary>
    public static Texture2D Sun()
    {
        return Build(512, 512, (x, y) =>
        {
            float dx = x - 255.5f, dy = y - 255.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01((250f - d) / 3f);
            if (y < 256)
            {
                float t = (256f - y) / 256f;
                if ((y % 28) < t * 20f) a = 0f;
            }
            Color top = new Color(1f, 0.92f, 0.35f), bot = new Color(1f, 0.15f, 0.55f);
            Color c = Color.Lerp(bot, top, y / 512f);
            c.a = a;
            return c;
        }, TextureWrapMode.Clamp, false);
    }
}

/// <summary>Mesh and primitive helpers.</summary>
public static class MeshUtil
{
    public static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos,
                                  Vector3 localScale, Material mat, bool collider = false, bool castShadow = true)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = localScale;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        if (!castShadow) r.shadowCastingMode = ShadowCastingMode.Off;
        if (!collider)
        {
            var c = g.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return g;
    }

    /// <summary>Flat-shaded low-poly pyramid, base radius 0.5, height 1.</summary>
    public static Mesh Pyramid(int sides)
    {
        var verts = new Vector3[sides * 3];
        var tris = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 b0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
            Vector3 b1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
            verts[i * 3] = new Vector3(0f, 1f, 0f);
            verts[i * 3 + 1] = b1;
            verts[i * 3 + 2] = b0;
            tris[i * 3] = i * 3; tris[i * 3 + 1] = i * 3 + 1; tris[i * 3 + 2] = i * 3 + 2;
        }
        var m = new Mesh();
        m.vertices = verts; m.triangles = tris;
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// <summary>Unit sphere with per-vertex gradient colour (for the sky dome).</summary>
    public static Mesh SkyDome(System.Func<float, Color> gradient, int rings = 64, int segs = 40)
    {
        int vc = (rings + 1) * (segs + 1);
        var v = new Vector3[vc]; var col = new Color[vc];
        for (int r = 0; r <= rings; r++)
        {
            float t = 2f * r / rings - 1f;
            float lat = (Mathf.PI * 0.5f) * Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), 1.6f);
            float y = Mathf.Sin(lat), rad = Mathf.Cos(lat);
            for (int s = 0; s <= segs; s++)
            {
                float ang = s * Mathf.PI * 2f / segs;
                int i = r * (segs + 1) + s;
                v[i] = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                col[i] = gradient(y);
            }
        }
        var tris = new int[rings * segs * 6];
        int k = 0;
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int i0 = r * (segs + 1) + s, i1 = i0 + 1, i2 = i0 + segs + 1, i3 = i2 + 1;
                tris[k++] = i0; tris[k++] = i2; tris[k++] = i1;
                tris[k++] = i1; tris[k++] = i2; tris[k++] = i3;
            }
        var m = new Mesh();
        m.vertices = v; m.colors = col; m.triangles = tris;
        m.RecalculateBounds();
        return m;
    }
}

/// <summary>Procedurally synthesised sound effects (no audio files needed).</summary>
public static class SFX
{
    const int SR = 44100;
    static AudioSource src;
    public static AudioClip Engine, Noise, Beep, Go, Lap, Thump, Whoosh;

    public static void Init(GameObject host)
    {
        src = host.AddComponent<AudioSource>();
        src.spatialBlend = 0f; src.playOnAwake = false;
        Engine = MakeEngine(); Noise = MakeNoise();
        Beep = Tone("beep", 660f, 0.16f, 0.5f);
        Go = Tone("go", 990f, 0.5f, 0.5f);
        Lap = Tone("lap", 520f, 0.45f, 0.5f, 1040f);
        Thump = Tone("thump", 95f, 0.35f, 0.95f, 38f);
        Whoosh = MakeWhoosh();
    }

    public static void Play(AudioClip c, float vol = 1f)
    {
        if (src != null && c != null) src.PlayOneShot(c, vol);
    }

    static AudioClip Tone(string name, float f, float dur, float vol, float f2 = 0f)
    {
        int n = (int)(SR * dur);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            float ff = f2 > 0f ? Mathf.Lerp(f, f2, k) : f;
            phase += 2f * Mathf.PI * ff / SR;
            d[i] = Mathf.Sin(phase) * (1f - k) * vol;
        }
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeEngine()
    {
        int n = SR / 2, cycles = 30;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float th = 2f * Mathf.PI * cycles * i / n;
            float s = 0f;
            for (int h = 1; h <= 6; h++) s += Mathf.Sin(th * h) / h;
            d[i] = s * 0.35f;
        }
        var c = AudioClip.Create("engine", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeNoise()
    {
        int n = SR;
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            lp += (Random.value * 2f - 1f - lp) * 0.35f;
            d[i] = lp * 0.8f;
        }
        var c = AudioClip.Create("noise", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip MakeWhoosh()
    {
        int n = (int)(SR * 0.7f);
        var d = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            float a = Mathf.Lerp(0.05f, 0.5f, k);
            lp += (Random.value * 2f - 1f - lp) * a;
            d[i] = lp * Mathf.Sin(Mathf.PI * k) * 0.9f;
        }
        var c = AudioClip.Create("whoosh", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }
}
