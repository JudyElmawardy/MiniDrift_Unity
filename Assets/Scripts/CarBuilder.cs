using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// =====================================================================
//  CAR MODEL (hierarchical modelling from primitives)
//  GRAPHICS CONCEPTS: parent/child transform hierarchy, Translation /
//  Rotation / Scale, materials, spot + point lights, animated wheels.
// =====================================================================
public static class CarBuilder
{
    public static CarController Build(Transform parent, Vector3 pos, Quaternion rot)
    {
        var root = new GameObject("Car");
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(pos, rot);

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = 1200f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.centerOfMass = new Vector3(0f, 0.2f, 0f);
        rb.sleepThreshold = 0f;

        var bc = root.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.9f, 0.9f, 4.1f);
        bc.center = new Vector3(0f, 0.45f, 0f);
        Mats.MakeSlippery(bc, 0.3f);

        var car = root.AddComponent<CarController>();

        // ---- materials --------------------------------------------------
        var body = Mats.Make(new Color(0.95f, 0.1f, 0.55f), 0.85f, 0.6f);
        var dark = Mats.Make(new Color(0.03f, 0.03f, 0.05f), 0.7f, 0.3f);
        var glass = Mats.Make(new Color(0.02f, 0.04f, 0.08f), 0.95f, 0.5f, new Color(0.05f, 0.35f, 0.5f) * 0.7f);
        var cyan = Mats.Make(new Color(0.05f, 0.2f, 0.25f), 0.3f, 0f, new Color(0.1f, 0.95f, 1f) * 2.6f);
        var white = Mats.Make(Color.white, 0.3f, 0f, new Color(1f, 0.95f, 0.8f) * 3f);
        var red = Mats.Make(new Color(0.3f, 0f, 0f), 0.3f, 0f, new Color(1f, 0.05f, 0.1f) * 3f);
        var stripe = Mats.Make(Color.white, 0.6f, 0.2f);
        var tire = Mats.Make(new Color(0.02f, 0.02f, 0.02f), 0.2f);

        car.bodyPaint = body;
        car.stripePaint = stripe;
        car.neonPaint = cyan;

        var vis = new GameObject("Visual").transform;
        vis.SetParent(root.transform, false);
        car.visual = vis;

        // ---- body ---------------------------------------------------------
        MeshUtil.Prim(PrimitiveType.Cube, vis, "Body", new Vector3(0f, 0.52f, 0f), new Vector3(1.9f, 0.48f, 4.1f), body);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "Stripe", new Vector3(0f, 0.771f, 0f), new Vector3(0.35f, 0.02f, 4.1f), stripe, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "Cabin", new Vector3(0f, 0.93f, -0.3f), new Vector3(1.5f, 0.42f, 1.9f), glass);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "Splitter", new Vector3(0f, 0.3f, 2.1f), new Vector3(2.0f, 0.08f, 0.5f), dark);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "Diffuser", new Vector3(0f, 0.3f, -2.05f), new Vector3(1.9f, 0.1f, 0.4f), dark);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "StrutL", new Vector3(-0.6f, 0.95f, -1.85f), new Vector3(0.08f, 0.5f, 0.18f), dark);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "StrutR", new Vector3(0.6f, 0.95f, -1.85f), new Vector3(0.08f, 0.5f, 0.18f), dark);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "Wing", new Vector3(0f, 1.22f, -1.9f), new Vector3(2.1f, 0.07f, 0.6f), dark);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "WingGlow", new Vector3(0f, 1.23f, -2.2f), new Vector3(2.1f, 0.05f, 0.06f), cyan, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "HeadL", new Vector3(-0.68f, 0.62f, 2.06f), new Vector3(0.45f, 0.16f, 0.1f), white, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "HeadR", new Vector3(0.68f, 0.62f, 2.06f), new Vector3(0.45f, 0.16f, 0.1f), white, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "LightBar", new Vector3(0f, 0.5f, 2.07f), new Vector3(1.0f, 0.05f, 0.06f), cyan, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "TailStrip", new Vector3(0f, 0.66f, -2.06f), new Vector3(1.7f, 0.12f, 0.06f), red, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "SkirtL", new Vector3(-0.97f, 0.3f, 0f), new Vector3(0.05f, 0.07f, 2.6f), cyan, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, vis, "SkirtR", new Vector3(0.97f, 0.3f, 0f), new Vector3(0.05f, 0.07f, 2.6f), cyan, false, false);

        // ---- steering wheel (visible in cockpit view, turns with the steering) ----
        var column = new GameObject("SteeringColumn").transform;
        column.SetParent(vis, false);
        column.localPosition = new Vector3(0f, 0.82f, 0.35f);
        column.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var swheel = new GameObject("SteeringWheel").transform;
        swheel.SetParent(column, false);
        for (int i = 0; i < 14; i++)
        {
            float a = i * 360f / 14f;
            float ar = a * Mathf.Deg2Rad;
            var seg = MeshUtil.Prim(PrimitiveType.Cube, swheel, "Rim" + i,
                                    new Vector3(Mathf.Cos(ar) * 0.17f, Mathf.Sin(ar) * 0.17f, 0f),
                                    new Vector3(0.13f, 0.045f, 0.045f), i == 0 ? cyan : dark, false, false);
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, a + 90f);
        }
        MeshUtil.Prim(PrimitiveType.Cube, swheel, "Hub", Vector3.zero, new Vector3(0.1f, 0.1f, 0.05f), dark, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, swheel, "SpokeH", Vector3.zero, new Vector3(0.34f, 0.035f, 0.035f), dark, false, false);
        MeshUtil.Prim(PrimitiveType.Cube, swheel, "SpokeV", new Vector3(0f, -0.085f, 0f), new Vector3(0.035f, 0.17f, 0.035f), dark, false, false);
        car.steeringWheel = swheel;

        // ---- wheels (pivot = steering, spin = rolling) -------------------------
        var fronts = new List<Transform>();
        var spins = new List<Transform>();
        float[] xs = { -0.98f, 0.98f };
        float[] zs = { 1.3f, -1.3f };
        foreach (float z in zs)
            foreach (float x in xs)
            {
                var pivot = new GameObject("WheelPivot").transform;
                pivot.SetParent(vis, false);
                pivot.localPosition = new Vector3(x, 0.39f, z);
                var spin = new GameObject("WheelSpin").transform;
                spin.SetParent(pivot, false);
                var t = MeshUtil.Prim(PrimitiveType.Cylinder, spin, "Tire", Vector3.zero, new Vector3(0.78f, 0.14f, 0.78f), tire);
                t.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var rim = MeshUtil.Prim(PrimitiveType.Cylinder, spin, "Rim", Vector3.zero, new Vector3(0.5f, 0.16f, 0.5f), dark, false, false);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                MeshUtil.Prim(PrimitiveType.Cube, spin, "SpokeA", Vector3.zero, new Vector3(0.33f, 0.55f, 0.07f), cyan, false, false);
                MeshUtil.Prim(PrimitiveType.Cube, spin, "SpokeB", Vector3.zero, new Vector3(0.33f, 0.07f, 0.55f), cyan, false, false);
                spins.Add(spin);
                if (z > 0f) fronts.Add(pivot);
            }
        car.frontPivots = fronts.ToArray();
        car.spinners = spins.ToArray();

        // ---- lights ---------------------------------------------------------
        car.underglowLight = AddLight(vis, "Underglow", new Vector3(0f, 0.2f, 0f), LightType.Point, new Color(0.1f, 0.95f, 1f), 9f, 2.5f);
        CarCustomization.Apply(car);
        AddLight(vis, "TailLight", new Vector3(0f, 0.7f, -2.1f), LightType.Point, new Color(1f, 0.1f, 0.15f), 6f, 1.2f);
        var head = AddLight(vis, "Headlights", new Vector3(0f, 0.7f, 2.0f), LightType.Spot, new Color(1f, 0.95f, 0.85f), 55f, 3.5f);
        head.spotAngle = 55f;
        head.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);

        // ---- particles & trails ---------------------------------------------
        Texture2D soft = Tex.Soft();
        var smokeList = new List<ParticleSystem>();
        var trailList = new List<TrailRenderer>();
        Material trailMat = Mats.Sprite(Color.white);
        foreach (float x in xs)
        {
            smokeList.Add(MakeParticles(root.transform, new Vector3(x, 0.15f, -1.3f), Quaternion.Euler(-90f, 0f, 0f),
                                        soft, new Color(0.9f, 0.55f, 1f, 0.55f), new Color(0.4f, 0.2f, 0.8f, 0f), 1.1f, 1.3f, 0.6f, 2.5f));
            var tg = new GameObject("SkidTrail");
            tg.transform.SetParent(root.transform, false);
            tg.transform.localPosition = new Vector3(x, 0.08f, -1.3f);
            tg.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var tr = tg.AddComponent<TrailRenderer>();
            tr.time = 2.5f; tr.widthMultiplier = 0.45f; tr.minVertexDistance = 0.3f;
            tr.alignment = LineAlignment.TransformZ;
            tr.sharedMaterial = trailMat;
            tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false;
            var g = new Gradient();
            Color tc = x < 0f ? new Color(0.1f, 0.95f, 1f) : new Color(1f, 0.15f, 0.75f);
            g.SetKeys(new[] { new GradientColorKey(tc, 0f), new GradientColorKey(tc, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.emitting = false;
            trailList.Add(tr);
        }
        car.smoke = smokeList.ToArray();
        car.trails = trailList.ToArray();
        car.flame = MakeParticles(root.transform, new Vector3(0f, 0.45f, -2.15f), Quaternion.Euler(0f, 180f, 0f),
                                  soft, new Color(0.4f, 0.9f, 1f, 0.9f), new Color(1f, 0.2f, 0.8f, 0f), 0.35f, 0.8f, 9f, 0.2f);

        // ---- audio sources -----------------------------------------------------
        car.engineSrc = root.AddComponent<AudioSource>();
        car.engineSrc.spatialBlend = 0f; car.engineSrc.playOnAwake = false;
        car.skidSrc = root.AddComponent<AudioSource>();
        car.skidSrc.spatialBlend = 0f; car.skidSrc.playOnAwake = false;

        return car;
    }

    static Light AddLight(Transform parent, string name, Vector3 lp, LightType type, Color c, float range, float intensity)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp;
        var l = g.AddComponent<Light>();
        l.type = type; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        return l;
    }

    static ParticleSystem MakeParticles(Transform parent, Vector3 lp, Quaternion lr, Texture2D tex, Color c0, Color c1,
                                        float life, float size, float speed, float grow)
    {
        var go = new GameObject("Particles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = lp;
        go.transform.localRotation = lr;
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = c0;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        var em = ps.emission;
        em.rateOverTime = 0f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 18f; sh.radius = 0.1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) },
                  new[] { new GradientAlphaKey(c0.a, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, grow));

        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = Mats.Sprite(Color.white, tex);
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }
}
