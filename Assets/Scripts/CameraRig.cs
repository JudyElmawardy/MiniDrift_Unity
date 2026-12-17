using UnityEngine;

public enum CamMode { Chase, Cockpit, Hood }

// =====================================================================
//  CAMERA SYSTEM  (press C to switch view)
//  GRAPHICS CONCEPTS: view transform (camera follows / sits inside the car),
//  perspective projection (field of view widens with speed), near clip plane.
//  Modes: Chase (third person), Cockpit (driver's eyes), Hood (on the bonnet).
// =====================================================================
public class CameraRig : MonoBehaviour
{
    [HideInInspector] public CarController car;
    [HideInInspector] public RaceManager race;

    public CamMode Mode = CamMode.Chase;
    public float LabelTimer;

    Camera cam;
    float yaw, orbit, shake;
    bool orbiting;

    public string ModeName
    {
        get
        {
            switch (Mode)
            {
                case CamMode.Cockpit: return "COCKPIT";
                case CamMode.Hood: return "HOOD";
                default: return "CHASE";
            }
        }
    }

    void Awake() { cam = GetComponent<Camera>(); }

    public void Kick(float amount) { shake = Mathf.Max(shake, amount); }

    void Update()
    {
        if (GameInput.CameraSwitch)
        {
            Mode = (CamMode)(((int)Mode + 1) % 3);
            LabelTimer = 1.8f;
            if (Mode == CamMode.Chase && car != null) yaw = car.transform.eulerAngles.y;
        }
        if (LabelTimer > 0f) LabelTimer -= Time.deltaTime;
    }

    Vector3 Desired()
    {
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        float t = car.Speed01;
        return car.transform.position + rot * new Vector3(0f, 3.1f + t * 0.5f, -(7.5f + t * 2.2f));
    }

    /// <summary>Jump straight behind the car (no smoothing).</summary>
    public void Snap()
    {
        if (car == null) return;
        yaw = car.transform.eulerAngles.y;
        orbiting = false;
        transform.position = Desired();
        transform.rotation = Quaternion.LookRotation(car.transform.position + Vector3.up * 1.1f - transform.position);
    }

    void LateUpdate()
    {
        if (car == null || race == null || cam == null) return;
        float dt = Time.deltaTime;
        Vector3 carPos = car.transform.position;

        bool wantOrbit = race.State == GameState.Menu || (race.State == GameState.Finished && car.Speed < 3f);
        if (wantOrbit)
        {
            cam.nearClipPlane = 0.5f;
            if (!orbiting)
            {
                orbiting = true;
                orbit = race.State == GameState.Menu ? car.transform.eulerAngles.y + 155f : yaw;
            }
            orbit += 14f * dt;
            Vector3 p = carPos + Quaternion.Euler(0f, orbit, 0f) * new Vector3(0f, 1.9f, -8.5f);
            transform.position = Vector3.Lerp(transform.position, p, 1f - Mathf.Exp(-3f * dt));
            Quaternion orbitLook = Quaternion.LookRotation(carPos + Vector3.up * 0.8f - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, orbitLook, 1f - Mathf.Exp(-6f * dt));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 48f, 1f - Mathf.Exp(-3f * dt));
            return;
        }
        orbiting = false;

        if (Mode != CamMode.Chase && car.visual != null)
        {
            FirstPerson(dt);
            return;
        }

        // ---------------- chase camera ----------------
        cam.nearClipPlane = 0.5f;
        Vector3 carFwd = car.transform.forward;
        Vector3 vel = car.Velocity; vel.y = 0f;
        Vector3 dir = carFwd;
        if (vel.magnitude > 6f && Vector3.Dot(vel, carFwd) > 0f)
            dir = Vector3.Slerp(carFwd, vel.normalized, 0.45f);   // blend heading with velocity so drifts look dynamic
        float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-5f * dt));

        Vector3 desired = Desired();
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-12f * dt));

        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 lookTarget = carPos + rot * Vector3.forward * 4f + Vector3.up * 1.1f;
        Quaternion look = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
        float roll = -car.Steer * car.Speed01 * 2f;
        transform.rotation = look * Quaternion.Euler(0f, 0f, roll);

        if (shake > 0f)
        {
            transform.position += Random.insideUnitSphere * shake * 0.4f;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
        }

        float fov = 58f + car.Speed01 * 16f + (car.Boosting ? 12f : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * dt));
    }

    // ---------------- driver / hood camera ----------------
    void FirstPerson(float dt)
    {
        Transform v = car.visual;
        Vector3 local = Mode == CamMode.Cockpit ? new Vector3(0f, 1.0f, 0.05f) : new Vector3(0f, 1.05f, 0.95f);
        Vector3 pos = v.TransformPoint(local);

        // level car heading + look slightly into the turn + half of the body lean
        Quaternion target = car.transform.rotation
                          * Quaternion.Euler(0f, car.Steer * 7f, 0f)
                          * Quaternion.Slerp(Quaternion.identity, v.localRotation, 0.5f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-18f * dt));

        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.15f;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
        }
        transform.position = pos;

        cam.nearClipPlane = 0.2f;
        float baseFov = Mode == CamMode.Cockpit ? 72f : 68f;
        float fov = baseFov + car.Speed01 * 18f + (car.Boosting ? 10f : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * dt));
    }
}
