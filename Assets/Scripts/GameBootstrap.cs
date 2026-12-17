using UnityEngine;

/// <summary>
/// ENTRY POINT. You do not need to add this to a scene: it starts itself when you press Play
/// (see AutoStart). It builds the camera, sky, track, car, UI and game logic from code.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance;
    public static bool SkipMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        if (Instance == null)
        {
            SkipMenu = false;
            new GameObject("MiniDrift").AddComponent<GameBootstrap>();
        }
    }

    public static void Restart()
    {
        SkipMenu = true;
        if (Instance != null)
        {
            Instance.gameObject.SetActive(false);
            Destroy(Instance.gameObject);
        }
        Instance = null;
        new GameObject("MiniDrift").AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Build();
    }

    void DisableSceneDefaults()
    {
#if UNITY_2023_1_OR_NEWER
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
#else
        foreach (var c in FindObjectsOfType<Camera>()) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsOfType<Light>()) l.gameObject.SetActive(false);
#endif
    }

    void Build()
    {
        DisableSceneDefaults();
        Time.fixedDeltaTime = 0.01f;

        // Camera
        var camGO = new GameObject("Main Camera");
        camGO.transform.SetParent(transform, false);
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyBuilder.FogColor;
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 3500f;
        cam.fieldOfView = 60f;
        camGO.AddComponent<AudioListener>();
        var rig = camGO.AddComponent<CameraRig>();

        SFX.Init(camGO);
        SkyBuilder.Build(transform, cam);

        // Game logic + track
        var race = gameObject.AddComponent<RaceManager>();
        var trackGO = new GameObject("TrackBuilder");
        trackGO.transform.SetParent(transform, false);
        var track = trackGO.AddComponent<TrackBuilder>();
        track.Build(race);

        // Car on the grid, a few metres after the start line
        Vector3 p; Quaternion q;
        track.PoseAt(3, out p, out q);
        var car = CarBuilder.Build(transform, p, q);
        car.rig = rig;

        rig.car = car; rig.race = race;
        race.track = track; race.car = car; race.rig = rig;

        var hud = gameObject.AddComponent<HUD>();
        hud.race = race; hud.car = car; hud.track = track; hud.cam = cam; hud.rig = rig;

        rig.Snap();
    }

    void Update()
    {
        if (GameInput.Mute) AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;
    }
}
