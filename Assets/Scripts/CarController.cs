using UnityEngine;

// =====================================================================
//  CAR  (Member 1)
//  Arcade vehicle model on a Rigidbody. Velocity is split into forward
//  and lateral components in the car's LOCAL space (a change of basis /
//  transformation). Lateral grip is what makes the car drift.
// =====================================================================
public class CarController : MonoBehaviour
{
    [Header("Tuning")]
    public float maxSpeed = 42f;       // m/s  (about 151 km/h)
    public float accel = 26f;
    public float brake = 48f;
    public float reverseMax = 12f;
    public float coast = 5f;
    public float steerRate = 85f;      // deg/s at low speed
    public float gripNormal = 11f;
    public float gripDrift = 2.8f;

    [HideInInspector] public bool controlEnabled;
    [HideInInspector] public CameraRig rig;

    // set by CarBuilder
    public Transform visual;
    public Transform steeringWheel;
    [HideInInspector] public Material bodyPaint, stripePaint, neonPaint;
    [HideInInspector] public Light underglowLight;
    public Transform[] frontPivots, spinners;
    public TrailRenderer[] trails;
    public ParticleSystem[] smoke;
    public ParticleSystem flame;
    public AudioSource engineSrc, skidSrc;

    Rigidbody rb;
    float steer, wheelAngle, boostTimer, driftTime, graceTimer, pitch, roll, lastFwd, longAccel;
    float fwdSpeed, latSpeed, throttleIn;

    // Public read-outs for HUD / camera
    public float Pending { get; private set; }
    public int TotalScore { get; private set; }
    public float DriftMult { get; private set; }
    public float SlipDeg { get; private set; }
    public bool IsDrifting { get; private set; }
    public bool Boosting { get { return boostTimer > 0f; } }
    public float Steer { get { return steer; } }
    public float Speed { get { Vector3 v = Vel; v.y = 0f; return v.magnitude; } }
    public float SpeedKMH { get { return Speed * 3.6f; } }
    public float Speed01 { get { return Mathf.Clamp01(Speed / maxSpeed); } }
    public Vector3 Velocity { get { return Vel; } }

    Vector3 Vel
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }
    }

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void Start()
    {
        if (engineSrc != null) { engineSrc.clip = SFX.Engine; engineSrc.loop = true; engineSrc.Play(); }
        if (skidSrc != null) { skidSrc.clip = SFX.Noise; skidSrc.loop = true; skidSrc.volume = 0f; skidSrc.Play(); }
    }

    public void Boost(float seconds)
    {
        if (boostTimer <= 0f)
        {
            SFX.Play(SFX.Whoosh, 0.8f);
            if (rig != null) rig.Kick(0.25f);
        }
        boostTimer = Mathf.Max(boostTimer, seconds);
    }

    public void Respawn(Vector3 pos, Quaternion rot)
    {
        Vel = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = pos; rb.rotation = rot;
        transform.SetPositionAndRotation(pos, rot);
        steer = 0f; boostTimer = 0f; Pending = 0f; driftTime = 0f; DriftMult = 1f;
        if (trails != null) foreach (var t in trails) if (t != null) t.Clear();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 lv = transform.InverseTransformDirection(Vel);
        float fwd = lv.z, lat = lv.x;

        float throttle = controlEnabled ? GameInput.Vertical : 0f;
        float rawSteer = controlEnabled ? GameInput.Horizontal : 0f;
        bool hand = controlEnabled && GameInput.Handbrake;
        throttleIn = throttle;

        boostTimer = Mathf.Max(0f, boostTimer - dt);
        bool boosting = boostTimer > 0f;
        float vMax = boosting ? maxSpeed * 1.45f : maxSpeed;

        steer = Mathf.MoveTowards(steer, rawSteer, (Mathf.Abs(rawSteer) > 0.01f ? 5f : 8f) * dt);

        // ---- longitudinal ------------------------------------------------
        if (!controlEnabled)
            fwd = Mathf.MoveTowards(fwd, 0f, 14f * dt);
        else if (throttle > 0.01f)
        {
            if (fwd < vMax)
            {
                fwd += accel * Mathf.Clamp01(1.15f - fwd / vMax) * throttle * dt;
                fwd = Mathf.Min(fwd, vMax);
            }
            else fwd = Mathf.MoveTowards(fwd, vMax, 25f * dt);
        }
        else if (throttle < -0.01f)
        {
            if (fwd > 0.5f) fwd -= brake * dt;
            else fwd = Mathf.Max(fwd - accel * 0.5f * dt, -reverseMax);
        }
        else fwd = Mathf.MoveTowards(fwd, 0f, coast * dt);

        if (boosting && controlEnabled) fwd = Mathf.Min(fwd + accel * 2.4f * dt, vMax);
        if (!boosting && fwd > maxSpeed) fwd = Mathf.MoveTowards(fwd, maxSpeed, 25f * dt);
        if (hand) fwd = Mathf.MoveTowards(fwd, 0f, 6f * dt);

        // ---- steering ----------------------------------------------------
        float speedFactor = Mathf.Clamp01(Mathf.Abs(fwd) / 5f);
        float highSpeed = Mathf.Lerp(1f, 0.55f, Mathf.Abs(fwd) / (maxSpeed * 1.2f));
        float dirSign = fwd >= -0.1f ? 1f : -1f;
        float yawRate = steer * steerRate * speedFactor * highSpeed * (hand ? 1.45f : 1f) * dirSign;

        // ---- lateral grip (drift) -----------------------------------------
        float driftBias = Mathf.Clamp01((Mathf.Abs(steer) * Mathf.Abs(fwd) - 22f) / 14f);
        float grip = hand ? 2.2f : Mathf.Lerp(gripNormal, gripDrift, driftBias);
        float latBefore = lat;
        lat *= Mathf.Exp(-grip * dt);
        if (grip < 5f) fwd += (Mathf.Abs(latBefore) - Mathf.Abs(lat)) * 0.25f * Mathf.Sign(fwd == 0f ? 1f : fwd);

        // ---- apply ------------------------------------------------------
        Vector3 newLocal = new Vector3(lat, lv.y, fwd);
        Vel = transform.TransformDirection(newLocal);
        rb.angularVelocity = new Vector3(0f, yawRate * Mathf.Deg2Rad, 0f);

        longAccel = Mathf.Lerp(longAccel, (fwd - lastFwd) / dt, 0.1f);
        lastFwd = fwd;
        fwdSpeed = fwd; latSpeed = lat;

        // ---- drift score ------------------------------------------------
        SlipDeg = Mathf.Atan2(Mathf.Abs(lat), Mathf.Max(Mathf.Abs(fwd), 0.1f)) * Mathf.Rad2Deg;
        IsDrifting = controlEnabled && fwd > 10f && SlipDeg > 12f;
        if (IsDrifting)
        {
            driftTime += dt;
            graceTimer = 0.4f;
            DriftMult = 1f + Mathf.Min(driftTime, 6f) * 0.5f;
            Pending += SlipDeg * fwd * 0.12f * DriftMult * dt;
        }
        else if (Pending > 0f)
        {
            graceTimer -= dt;
            if (graceTimer <= 0f)
            {
                TotalScore += Mathf.RoundToInt(Pending);
                Pending = 0f; driftTime = 0f; DriftMult = 1f;
            }
        }
    }

    void OnCollisionEnter(Collision c)
    {
        float rel = c.relativeVelocity.magnitude;
        if (rel > 6f)
        {
            if (rig != null) rig.Kick(Mathf.Clamp(rel / 20f, 0.2f, 1f));
            SFX.Play(SFX.Thump, Mathf.Clamp01(rel / 25f));
            Pending = 0f; driftTime = 0f; DriftMult = 1f;     // crash = lose un-banked drift points
            if (rel > 12f) boostTimer = 0f;
        }
    }

    // ---- visuals / audio (per frame) ---------------------------------------
    void Update()
    {
        float dt = Time.deltaTime;

        wheelAngle = Mathf.Repeat(wheelAngle + fwdSpeed / 0.39f * Mathf.Rad2Deg * dt, 360f);
        if (spinners != null) foreach (var s in spinners) s.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);
        if (frontPivots != null) foreach (var f in frontPivots) f.localRotation = Quaternion.Euler(0f, steer * 28f, 0f);

        float targetRoll = steer * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 25f) * 6f - Mathf.Clamp(latSpeed * 0.35f, -5f, 5f);
        float targetPitch = -Mathf.Clamp(longAccel * 0.1f, -3f, 3f);
        float k = 1f - Mathf.Exp(-8f * dt);
        roll = Mathf.Lerp(roll, targetRoll, k);
        pitch = Mathf.Lerp(pitch, targetPitch, k);
        if (visual != null) visual.localRotation = Quaternion.Euler(pitch, 0f, roll);
        if (steeringWheel != null) steeringWheel.localRotation = Quaternion.Euler(0f, 0f, steer * 100f);

        bool slide = controlEnabled && fwdSpeed > 8f && SlipDeg > 10f;
        if (smoke != null)
            foreach (var ps in smoke) { var em = ps.emission; em.rateOverTime = slide ? 45f : 0f; }
        if (trails != null)
            foreach (var t in trails) t.emitting = slide;
        if (flame != null)
        {
            var fe = flame.emission;
            fe.rateOverTime = boostTimer > 0f ? 120f : ((throttleIn > 0.5f && fwdSpeed > 5f) ? 16f : 0f);
        }

        if (engineSrc != null)
        {
            engineSrc.pitch = 0.65f + Speed01 * 1.7f + (boostTimer > 0f ? 0.25f : 0f);
            engineSrc.volume = 0.10f + 0.16f * Mathf.Abs(throttleIn) + 0.08f * Speed01;
        }
        if (skidSrc != null)
        {
            float tv = slide ? Mathf.Clamp01(SlipDeg / 30f) * 0.18f : 0f;
            skidSrc.volume = Mathf.MoveTowards(skidSrc.volume, tv, dt * 1.5f);
        }
    }
}
