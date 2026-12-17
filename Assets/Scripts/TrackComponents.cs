using UnityEngine;

/// <summary>Checkpoint trigger. Reports to the RaceManager when the car drives through.</summary>
public class CheckpointGate : MonoBehaviour
{
    public int index;
    public RaceManager race;

    void OnTriggerEnter(Collider other)
    {
        var car = other.GetComponentInParent<CarController>();
        if (car != null && race != null) race.GateEntered(index);
    }
}

/// <summary>Speed-boost pad (trigger). Pulses its glow in real time.</summary>
public class BoostPad : MonoBehaviour
{
    public Material mat;
    public Color baseEmission;

    void Update()
    {
        if (mat == null) return;
        float pulse = 0.9f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
        mat.SetColor("_EmissionColor", baseEmission * pulse);
    }

    void OnTriggerEnter(Collider other)
    {
        var car = other.GetComponentInParent<CarController>();
        if (car != null) car.Boost(2.2f);
    }
}

/// <summary>Animated obstacle: a block sliding across the road, or a spinning bar.
/// Uses a kinematic Rigidbody so the car collides with it properly.</summary>
public class MovingObstacle : MonoBehaviour
{
    bool slider;
    Vector3 center, right;
    float amp, speed, phase, spinSpeed, angle;
    Rigidbody rb;

    public void Init(bool isSlider, Vector3 c, Vector3 r, float amplitude, float spd, float ph, float spin)
    {
        slider = isSlider; center = c; right = r;
        amp = amplitude; speed = spd; phase = ph; spinSpeed = spin;
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        if (slider)
            rb.MovePosition(center + right * Mathf.Sin(Time.time * speed + phase) * amp);
        else
        {
            angle += spinSpeed * Time.fixedDeltaTime;
            rb.MoveRotation(Quaternion.Euler(0f, angle, 0f));
        }
    }
}

/// <summary>Rotates and bobs floating neon decorations.</summary>
public class Spin : MonoBehaviour
{
    public float speed = 60f, bobAmount = 0.6f, bobSpeed = 1.2f;
    Vector3 basePos;
    float offset;

    void Start() { basePos = transform.position; offset = Random.value * 10f; }

    void Update()
    {
        transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.World);
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * bobSpeed + offset) * bobAmount;
    }
}
