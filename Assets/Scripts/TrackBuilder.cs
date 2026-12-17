using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  TRACK & ENVIRONMENT  (Member 2)
//  GRAPHICS CONCEPTS: procedural 3D modelling (road mesh from a spline),
//  primitive modelling, transformations (T/R/S), texture mapping (UVs),
//  materials, point lights, colliders, animated obstacles.
// =====================================================================
public class TrackBuilder : MonoBehaviour
{
    public const float Width = 18f;
    public const int GateCount = 8;
    const float Scale = 1.25f;
    const float RoadY = 0.06f;

    // Closed circuit, control points (x, z). Contains sweepers, an S-bend and a hairpin-ish chicane.
    static readonly Vector2[] Ctrl =
    {
        new Vector2(0,-70),   new Vector2(80,-70),  new Vector2(140,-35), new Vector2(160,30),
        new Vector2(120,85),  new Vector2(55,80),   new Vector2(25,125),  new Vector2(-35,140),
        new Vector2(-95,110), new Vector2(-110,50), new Vector2(-75,5),   new Vector2(-110,-45),
        new Vector2(-65,-85)
    };

    public Vector3[] P, T, R;      // position, tangent, right vector for every sample
    public float[] D;              // distance along the track
    public int N;                  // sample count
    public float Length;
    public int[] GateIdx;
    public Texture2D MiniMap;

    Vector2 mapMin; float mapSize;
    Transform root;
    RaceManager race;

    // ------------------------------------------------------------------
    public void Build(RaceManager raceManager)
    {
        race = raceManager;
        Random.InitState(1234);
        root = new GameObject("Track").transform;
        root.SetParent(transform, false);
        Sample();
        BuildGround();
        BuildRoad();
        BuildBarriers();
        BuildGates();
        BuildPads();
        BuildObstacles();
        BuildLamps();
        BuildScenery();
        BuildMiniMap();
    }

    public void PoseAt(int sample, out Vector3 pos, out Quaternion rot)
    {
        int i = ((sample % N) + N) % N;
        pos = P[i] + Vector3.up * (RoadY + 0.3f);
        rot = Quaternion.LookRotation(T[i], Vector3.up);
    }

    public Vector2 MapUV(Vector3 w)
    {
        return new Vector2((w.x - mapMin.x) / mapSize, (w.z - mapMin.y) / mapSize);
    }

    // ------------------------------------------------------------------
    //  Spline sampling (Catmull-Rom)
    // ------------------------------------------------------------------
    Vector3 C(int i)
    {
        Vector2 v = Ctrl[((i % Ctrl.Length) + Ctrl.Length) % Ctrl.Length];
        return new Vector3(v.x * Scale, 0f, v.y * Scale);
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    void Sample()
    {
        int cs = Ctrl.Length, per = 32;
        N = cs * per;
        P = new Vector3[N]; T = new Vector3[N]; R = new Vector3[N]; D = new float[N];
        for (int s = 0; s < cs; s++)
            for (int k = 0; k < per; k++)
                P[s * per + k] = CatmullRom(C(s - 1), C(s), C(s + 1), C(s + 2), k / (float)per);
        for (int i = 0; i < N; i++)
        {
            Vector3 t = P[(i + 1) % N] - P[(i - 1 + N) % N];
            t.y = 0f;
            T[i] = t.normalized;
            R[i] = Vector3.Cross(Vector3.up, T[i]);
        }
        D[0] = 0f;
        for (int i = 1; i < N; i++) D[i] = D[i - 1] + Vector3.Distance(P[i], P[i - 1]);
        Length = D[N - 1] + Vector3.Distance(P[N - 1], P[0]);
    }

    // ------------------------------------------------------------------
    //  Ground: huge plane with a tiled neon grid texture
    // ------------------------------------------------------------------
    void BuildGround()
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.name = "Ground";
        g.transform.SetParent(root, false);
        g.transform.localScale = new Vector3(200f, 1f, 200f);   // 2000 x 2000 m
        DestroyImmediate(g.GetComponent<Collider>());
        var mat = Mats.Make(Color.white, 0.15f, 0f, Color.white * 0.85f, Tex.Grid(false), Tex.Grid(true),
                            new Vector2(125f, 125f));            // 1 tile = 16 m
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var col = new GameObject("GroundCollider");
        col.transform.SetParent(root, false);
        var bc = col.AddComponent<BoxCollider>();
        bc.size = new Vector3(2400f, 2f, 2400f);
        bc.center = new Vector3(0f, RoadY - 1f, 0f);
    }

    // ------------------------------------------------------------------
    //  Road ribbon mesh (custom vertices, UVs, triangles)
    // ------------------------------------------------------------------
    void BuildRoad()
    {
        int rows = N + 1;
        var v = new Vector3[rows * 2];
        var uv = new Vector2[rows * 2];
        var nrm = new Vector3[rows * 2];
        var tris = new int[N * 6];
        int tiles = Mathf.Max(1, Mathf.RoundToInt(Length / 12f));
        for (int i = 0; i < rows; i++)
        {
            int s = i % N;
            float d = (i == N) ? Length : D[s];
            Vector3 p = P[s] + Vector3.up * RoadY;
            v[i * 2] = p - R[s] * (Width * 0.5f);
            v[i * 2 + 1] = p + R[s] * (Width * 0.5f);
            float vv = d / Length * tiles;
            uv[i * 2] = new Vector2(0f, vv);
            uv[i * 2 + 1] = new Vector2(1f, vv);
            nrm[i * 2] = Vector3.up; nrm[i * 2 + 1] = Vector3.up;
        }
        for (int i = 0; i < N; i++)
        {
            int a = i * 2, b = i * 2 + 1, c = (i + 1) * 2, d = (i + 1) * 2 + 1;
            int k = i * 6;
            tris[k] = a; tris[k + 1] = c; tris[k + 2] = b;
            tris[k + 3] = b; tris[k + 4] = c; tris[k + 5] = d;
        }
        var mesh = new Mesh { name = "RoadMesh" };
        mesh.vertices = v; mesh.uv = uv; mesh.normals = nrm; mesh.triangles = tris;
        mesh.RecalculateBounds();

        var go = new GameObject("Road");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = Mats.Make(Color.white, 0.4f, 0f, Color.white * 1.5f, Tex.Road(false), Tex.Road(true));
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------
    //  Barriers along both edges (solid colliders + neon top strip)
    // ------------------------------------------------------------------
    void BuildBarriers()
    {
        var holder = new GameObject("Barriers");
        holder.transform.SetParent(root, false);
        var body = Mats.Make(new Color(0.06f, 0.05f, 0.12f), 0.4f);
        var cyan = Mats.Make(new Color(0.05f, 0.2f, 0.25f), 0.3f, 0f, new Color(0.1f, 0.95f, 1f) * 2.2f);
        var mag = Mats.Make(new Color(0.25f, 0.05f, 0.18f), 0.3f, 0f, new Color(1f, 0.15f, 0.75f) * 2.2f);
        float off = Width * 0.5f + 0.7f;
        for (int i = 0; i < N; i += 3)
        {
            int j = (i + 3) % N;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pa = P[i] + R[i] * side * off;
                Vector3 pb = P[j] + R[j] * side * off;
                Vector3 dir = pb - pa;
                float len = dir.magnitude + 0.5f;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                Vector3 mid = (pa + pb) * 0.5f;
                var b = MeshUtil.Prim(PrimitiveType.Cube, holder.transform, "Barrier",
                                      mid + Vector3.up * (RoadY + 0.55f), new Vector3(0.8f, 1.1f, len), body, true);
                b.transform.rotation = rot;
                var s = MeshUtil.Prim(PrimitiveType.Cube, holder.transform, "Strip",
                                      mid + Vector3.up * (RoadY + 1.12f), new Vector3(0.9f, 0.12f, len),
                                      side < 0 ? cyan : mag, false, false);
                s.transform.rotation = rot;
            }
        }
        try { StaticBatchingUtility.Combine(holder); } catch { /* optional optimisation */ }
    }

    // ------------------------------------------------------------------
    //  Checkpoint gates (gate 0 = start/finish with chequered banner)
    // ------------------------------------------------------------------
    void BuildGates()
    {
        GateIdx = new int[GateCount];
        var holder = new GameObject("Gates");
        holder.transform.SetParent(root, false);
        var white = Mats.Make(new Color(0.8f, 0.8f, 0.8f), 0.3f, 0f, Color.white * 2f);
        var cyan = Mats.Make(new Color(0.05f, 0.2f, 0.25f), 0.3f, 0f, new Color(0.1f, 0.95f, 1f) * 2.5f);
        var mag = Mats.Make(new Color(0.25f, 0.05f, 0.18f), 0.3f, 0f, new Color(1f, 0.15f, 0.75f) * 2.5f);
        var checker = Tex.Checker();
        var bannerMat = Mats.Make(Color.white, 0.2f, 0f, Color.white * 0.7f, checker, checker, new Vector2(3f, 1f));
        var lineMat = Mats.Make(Color.white, 0.2f, 0f, Color.white * 0.5f, checker, checker, new Vector2(1.9f, 1f));

        for (int k = 0; k < GateCount; k++)
        {
            int idx = (k * N / GateCount) % N;
            GateIdx[k] = idx;
            var g = new GameObject("Gate" + k);
            g.transform.SetParent(holder.transform, false);
            g.transform.SetPositionAndRotation(P[idx], Quaternion.LookRotation(T[idx], Vector3.up));
            Material pm = k == 0 ? white : (k % 2 == 0 ? cyan : mag);
            float px = Width * 0.5f + 1.2f;
            MeshUtil.Prim(PrimitiveType.Cube, g.transform, "PillarL", new Vector3(-px, 4f, 0f), new Vector3(0.9f, 8f, 0.9f), pm, false, false);
            MeshUtil.Prim(PrimitiveType.Cube, g.transform, "PillarR", new Vector3(px, 4f, 0f), new Vector3(0.9f, 8f, 0.9f), pm, false, false);
            MeshUtil.Prim(PrimitiveType.Cube, g.transform, "Beam", new Vector3(0f, 8.2f, 0f), new Vector3(Width + 3.6f, 0.9f, 0.9f), pm, false, false);
            if (k == 0)
            {
                MeshUtil.Prim(PrimitiveType.Cube, g.transform, "Banner", new Vector3(0f, 6.7f, 0f), new Vector3(Width + 1.6f, 1.6f, 0.3f), bannerMat, false, false);
                var line = MeshUtil.Prim(PrimitiveType.Quad, g.transform, "StartLine", new Vector3(0f, 0.09f, 0f), new Vector3(Width, 1.2f, 1f), lineMat, false, false);
                line.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            var bc = g.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(Width + 4f, 10f, 3f);
            bc.center = new Vector3(0f, 4.5f, 0f);
            var cg = g.AddComponent<CheckpointGate>();
            cg.index = k; cg.race = race;
        }
    }

    // ------------------------------------------------------------------
    //  Speed-boost pads
    // ------------------------------------------------------------------
    void BuildPads()
    {
        float[] f = { 0.06f, 0.19f, 0.31f, 0.44f, 0.56f, 0.69f, 0.82f, 0.94f };
        float[] off = { 0f, -4f, 4f, 0f, -4f, 4f, 0f, -3f };
        var albedo = Tex.Pad(false); var glow = Tex.Pad(true);
        var holder = new GameObject("BoostPads");
        holder.transform.SetParent(root, false);
        Color emis = new Color(1f, 0.7f, 0.2f) * 1.6f;
        for (int k = 0; k < f.Length; k++)
        {
            int idx = Mathf.Clamp((int)(f[k] * N), 0, N - 1);
            Vector3 pos = P[idx] + R[idx] * off[k] + Vector3.up * (RoadY + 0.03f);
            var go = new GameObject("BoostPad" + k);
            go.transform.SetParent(holder.transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(T[idx], Vector3.up));
            var mat = Mats.Make(Color.white, 0.3f, 0f, emis, albedo, glow);
            var q = MeshUtil.Prim(PrimitiveType.Quad, go.transform, "Arrows", Vector3.zero, new Vector3(5.5f, 10f, 1f), mat, false, false);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(5.5f, 4f, 10f);
            bc.center = new Vector3(0f, 1.5f, 0f);
            var bp = go.AddComponent<BoostPad>();
            bp.mat = mat; bp.baseEmission = emis;
        }
    }

    // ------------------------------------------------------------------
    //  Animated obstacles: sliding blocks and spinning bars
    // ------------------------------------------------------------------
    void BuildObstacles()
    {
        float[] f = { 0.14f, 0.29f, 0.47f, 0.62f, 0.77f, 0.90f };
        var dark = Mats.Make(new Color(0.12f, 0.05f, 0.05f), 0.4f);
        var glow = Mats.Make(new Color(0.3f, 0.08f, 0.02f), 0.3f, 0f, new Color(1f, 0.3f, 0.05f) * 2.5f);
        var holder = new GameObject("Obstacles");
        holder.transform.SetParent(root, false);
        for (int k = 0; k < f.Length; k++)
        {
            int idx = Mathf.Clamp((int)(f[k] * N), 0, N - 1);
            bool slider = (k % 2 == 0);
            Vector3 c = P[idx] + Vector3.up * RoadY;
            var go = new GameObject(slider ? "Slider" + k : "Spinner" + k);
            go.transform.SetParent(holder.transform, false);
            go.transform.SetPositionAndRotation(c, Quaternion.LookRotation(T[idx], Vector3.up));
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var mo = go.AddComponent<MovingObstacle>();
            if (slider)
            {
                MeshUtil.Prim(PrimitiveType.Cube, go.transform, "Block", new Vector3(0f, 0.95f, 0f), new Vector3(4.2f, 1.9f, 1.3f), dark, true);
                MeshUtil.Prim(PrimitiveType.Cube, go.transform, "GlowTop", new Vector3(0f, 1.95f, 0f), new Vector3(4.3f, 0.14f, 1.4f), glow, false, false);
                MeshUtil.Prim(PrimitiveType.Cube, go.transform, "GlowFront", new Vector3(0f, 1.0f, 0.66f), new Vector3(3.6f, 0.2f, 0.05f), glow, false, false);
                MeshUtil.Prim(PrimitiveType.Cube, go.transform, "GlowBack", new Vector3(0f, 1.0f, -0.66f), new Vector3(3.6f, 0.2f, 0.05f), glow, false, false);
                mo.Init(true, c, R[idx], Width * 0.5f - 3.3f, 0.9f + 0.12f * k, k * 1.7f, 0f);
            }
            else
            {
                MeshUtil.Prim(PrimitiveType.Cube, go.transform, "Bar", new Vector3(0f, 0.9f, 0f), new Vector3(9f, 1.3f, 0.9f), dark, true);
                MeshUtil.Prim(PrimitiveType.Cube, go.transform, "BarGlow", new Vector3(0f, 1.58f, 0f), new Vector3(9.1f, 0.1f, 1f), glow, false, false);
                MeshUtil.Prim(PrimitiveType.Sphere, go.transform, "CapL", new Vector3(-4.5f, 1.0f, 0f), Vector3.one * 1.4f, glow, false, false);
                MeshUtil.Prim(PrimitiveType.Sphere, go.transform, "CapR", new Vector3(4.5f, 1.0f, 0f), Vector3.one * 1.4f, glow, false, false);
                MeshUtil.Prim(PrimitiveType.Cylinder, go.transform, "Post", new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 0.8f, 1.6f), dark, false);
                mo.Init(false, c, R[idx], 0f, 0f, 0f, (k % 4 == 1 ? 75f : -75f));
            }
        }
    }

    // ------------------------------------------------------------------
    //  Street lamps: real point lights alongside the road
    // ------------------------------------------------------------------
    void BuildLamps()
    {
        var holder = new GameObject("Lamps");
        holder.transform.SetParent(root, false);
        var pole = Mats.Make(new Color(0.08f, 0.07f, 0.12f), 0.5f, 0.4f);
        Color[] cols = { new Color(1f, 0.25f, 0.7f), new Color(0.15f, 0.9f, 1f) };
        int n = 0;
        for (int i = 8; i < N; i += 16)
        {
            int side = (n % 2 == 0) ? 1 : -1;
            Color lc = cols[n % 2];
            Vector3 b = P[i] + R[i] * side * (Width * 0.5f + 3.6f);
            var bulbMat = Mats.Make(lc * 0.3f, 0.3f, 0f, lc * 3f);
            MeshUtil.Prim(PrimitiveType.Cylinder, holder.transform, "Pole", b + Vector3.up * 3.5f, new Vector3(0.4f, 3.5f, 0.4f), pole);
            Vector3 armDir = -R[i] * side;
            Vector3 top = b + Vector3.up * 7f;
            var arm = MeshUtil.Prim(PrimitiveType.Cube, holder.transform, "Arm", top + armDir * 1.2f, new Vector3(0.2f, 0.2f, 2.6f), pole, false, false);
            arm.transform.rotation = Quaternion.LookRotation(armDir, Vector3.up);
            var bulb = MeshUtil.Prim(PrimitiveType.Sphere, holder.transform, "Bulb", top + armDir * 2.4f, Vector3.one * 0.9f, bulbMat, false, false);
            var lg = new GameObject("LampLight");
            lg.transform.SetParent(bulb.transform, false);
            lg.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = lc; l.range = 34f; l.intensity = 2.3f; l.shadows = LightShadows.None;
            n++;
        }
    }

    // ------------------------------------------------------------------
    //  Scenery: neon city, low-poly mountains, floating neon crystals
    // ------------------------------------------------------------------
    float DistToTrack(Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < N; i++)
        {
            float dx = P[i].x - p.x, dz = P[i].z - p.z;
            float d = dx * dx + dz * dz;
            if (d < best) best = d;
        }
        return Mathf.Sqrt(best);
    }

    void BuildScenery()
    {
        var holder = new GameObject("Scenery");
        holder.transform.SetParent(root, false);

        // Buildings with lit-window textures
        var winA = new Texture2D[3]; var winE = new Texture2D[3];
        for (int v = 0; v < 3; v++) { winA[v] = Tex.Windows(v, false); winE[v] = Tex.Windows(v, true); }
        var capPink = Mats.Make(Color.black, 0.3f, 0f, new Color(1f, 0.15f, 0.75f) * 2.2f);
        var capCyan = Mats.Make(Color.black, 0.3f, 0f, new Color(0.1f, 0.95f, 1f) * 2.2f);
        var placed = new List<Vector3>();
        int tries = 0;
        while (placed.Count < 55 && tries < 600)
        {
            tries++;
            Vector3 p = new Vector3(Random.Range(-420f, 460f), 0f, Random.Range(-360f, 420f));
            if (DistToTrack(p) < 42f) continue;
            bool ok = true;
            for (int i = 0; i < placed.Count; i++)
                if ((placed[i] - p).sqrMagnitude < 28f * 28f) { ok = false; break; }
            if (!ok) continue;
            placed.Add(p);
            float w = Random.Range(14f, 26f), d = Random.Range(14f, 26f), h = Random.Range(25f, 110f);
            int variant = Random.Range(0, 3);
            var mat = Mats.Make(Color.white, 0.35f, 0.1f, Color.white * 1.3f, winA[variant], winE[variant], new Vector2(w / 12f, h / 24f));
            var b = MeshUtil.Prim(PrimitiveType.Cube, holder.transform, "Building", p + Vector3.up * (h * 0.5f), new Vector3(w, h, d), mat, true);
            b.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
            var cap = MeshUtil.Prim(PrimitiveType.Cube, holder.transform, "RoofGlow", p + Vector3.up * (h + 0.3f), new Vector3(w + 0.4f, 0.6f, d + 0.4f),
                                    Random.value > 0.5f ? capPink : capCyan, false, false);
            cap.transform.rotation = b.transform.rotation;
        }

        // Low-poly mountains on the horizon
        var mtnMesh = MeshUtil.Pyramid(5);
        Vector3 center = Vector3.zero;
        for (int i = 0; i < N; i += 8) center += P[i];
        center /= Mathf.Ceil(N / 8f); center.y = 0f;
        for (int i = 0; i < 30; i++)
        {
            float a = i * Mathf.PI * 2f / 30f + Random.Range(-0.05f, 0.05f);
            float r = Random.Range(650f, 880f);
            float w = Random.Range(260f, 420f), h = Random.Range(90f, 230f);
            var g = new GameObject("Mountain");
            g.transform.SetParent(holder.transform, false);
            g.transform.position = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            g.transform.localScale = new Vector3(w, h, w);
            g.AddComponent<MeshFilter>().sharedMesh = mtnMesh;
            var mr = g.AddComponent<MeshRenderer>();
            float t = Random.value;
            mr.sharedMaterial = Mats.Make(Color.Lerp(new Color(0.12f, 0.04f, 0.25f), new Color(0.25f, 0.06f, 0.35f), t), 0.1f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Floating neon crystals (animated) - kept out of static batching because they move
        try { StaticBatchingUtility.Combine(holder); } catch { }
        var deco = new GameObject("Crystals");
        deco.transform.SetParent(root, false);
        for (int i = 0; i < 16; i++)
        {
            int idx = Random.Range(0, N);
            int side = Random.value > 0.5f ? 1 : -1;
            Vector3 p = P[idx] + R[idx] * side * (Width * 0.5f + Random.Range(10f, 24f)) + Vector3.up * Random.Range(7f, 13f);
            Color c = Random.value > 0.5f ? new Color(1f, 0.15f, 0.75f) : new Color(0.1f, 0.95f, 1f);
            var m = Mats.Make(c * 0.3f, 0.6f, 0.2f, c * 2.2f);
            var pivot = new GameObject("Crystal");
            pivot.transform.SetParent(deco.transform, false);
            pivot.transform.position = p;
            var cube = MeshUtil.Prim(PrimitiveType.Cube, pivot.transform, "Mesh", Vector3.zero, Vector3.one * Random.Range(1.8f, 3.2f), m, false, false);
            cube.transform.localRotation = Quaternion.Euler(45f, 0f, 35f);
            var sp = pivot.AddComponent<Spin>();
            sp.speed = Random.Range(40f, 90f);
        }
    }

    // ------------------------------------------------------------------
    //  Mini-map texture for the HUD
    // ------------------------------------------------------------------
    void BuildMiniMap()
    {
        const int S = 256;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < N; i++)
        {
            min.x = Mathf.Min(min.x, P[i].x); min.y = Mathf.Min(min.y, P[i].z);
            max.x = Mathf.Max(max.x, P[i].x); max.y = Mathf.Max(max.y, P[i].z);
        }
        mapSize = Mathf.Max(max.x - min.x, max.y - min.y) + 50f;
        Vector2 c = (min + max) * 0.5f;
        mapMin = c - Vector2.one * mapSize * 0.5f;

        var px = new Color[S * S];
        for (int pass = 0; pass < 2; pass++)
        {
            int r = pass == 0 ? 5 : 3;
            Color col = pass == 0 ? new Color(0.1f, 0.15f, 0.4f, 0.9f) : new Color(0.4f, 0.95f, 1f, 1f);
            for (int i = 0; i < N; i++)
            {
                Vector2 uv = MapUV(P[i]);
                int cx = (int)(uv.x * S), cy = (int)(uv.y * S);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int x = cx + dx, y = cy + dy;
                        if (x < 0 || y < 0 || x >= S || y >= S) continue;
                        px[y * S + x] = col;
                    }
            }
        }
        MiniMap = new Texture2D(S, S, TextureFormat.RGBA32, false);
        MiniMap.SetPixels(px);
        MiniMap.filterMode = FilterMode.Bilinear;
        MiniMap.wrapMode = TextureWrapMode.Clamp;
        MiniMap.Apply(false);
    }
}
