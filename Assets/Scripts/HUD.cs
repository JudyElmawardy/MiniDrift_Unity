using System.Text;
using UnityEngine;

// =====================================================================
//  USER INTERFACE (immediate-mode GUI, resolution independent)
//  Start screen, countdown, speedometer, timer, lap counter, score,
//  mini-map, victory screen. F1 = live Model/View/Projection matrices.
// =====================================================================
public class HUD : MonoBehaviour
{
    [HideInInspector] public RaceManager race;
    [HideInInspector] public CarController car;
    [HideInInspector] public TrackBuilder track;
    [HideInInspector] public Camera cam;
    [HideInInspector] public CameraRig rig;

    GUIStyle st;
    Texture2D soft;
    Font mono;
    Matrix4x4 baseM;
    float W, H;
    bool debug;
    int pointLights, spotLights;

    static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);
    static readonly Color Pink = new Color(1f, 0.18f, 0.65f);
    static readonly Color Amber = new Color(1f, 0.78f, 0.2f);

    void Start()
    {
        soft = Tex.Soft();
#if UNITY_2023_1_OR_NEWER
        var ls = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
        var ls = FindObjectsOfType<Light>();
#endif
        foreach (var l in ls)
        {
            if (l.type == LightType.Point) pointLights++;
            if (l.type == LightType.Spot) spotLights++;
        }
    }

    void Update()
    {
        if (GameInput.DebugToggle) debug = !debug;
    }

    // ---------------------------------------------------------------- helpers
    void Box(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Txt(float x, float y, float w, float h, string s, int size, Color c,
             TextAnchor a = TextAnchor.MiddleCenter, FontStyle fs = FontStyle.Bold, bool glow = true)
    {
        st.fontSize = size; st.alignment = a; st.fontStyle = fs;
        if (glow)
        {
            Color g = c; g.a = c.a * 0.22f;
            st.normal.textColor = g;
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI / 3f;
                GUI.Label(new Rect(x + Mathf.Cos(ang) * 4f, y + Mathf.Sin(ang) * 4f, w, h), s, st);
            }
        }
        st.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.55f);
        GUI.Label(new Rect(x + 3f, y + 3f, w, h), s, st);
        st.normal.textColor = c;
        GUI.Label(new Rect(x, y, w, h), s, st);
    }

    void Rot(float deg, Vector2 p)
    {
        GUI.matrix = baseM * Matrix4x4.TRS(new Vector3(p.x, p.y, 0f), Quaternion.Euler(0f, 0f, deg), Vector3.one)
                          * Matrix4x4.TRS(new Vector3(-p.x, -p.y, 0f), Quaternion.identity, Vector3.one);
    }

    // ---------------------------------------------------------------- main
    void OnGUI()
    {
        if (race == null || car == null) return;
        if (st == null) { st = new GUIStyle(); st.clipping = TextClipping.Overflow; st.wordWrap = false; }

        float s = Screen.height / 1080f;
        baseM = Matrix4x4.Scale(new Vector3(s, s, 1f));
        GUI.matrix = baseM;
        W = Screen.width / s; H = 1080f;

        switch (race.State)
        {
            case GameState.Menu: DrawMenu(); break;
            case GameState.Customize: DrawCustomization(); break;
            case GameState.Countdown: DrawRaceHud(); DrawCountdown(); break;
            case GameState.Racing: DrawRaceHud(); break;
            case GameState.Finished: DrawRaceHud(); DrawFinish(); break;
        }
        if (debug) DrawDebug();

        GUI.matrix = Matrix4x4.identity;
        GUI.color = Color.white;
    }

    // ---------------------------------------------------------------- screens
    void DrawMenu()
    {
        Box(0, 0, W, H, new Color(0.05f, 0f, 0.15f, 0.35f));
        Box(0, 0, W, 130, new Color(0f, 0f, 0.05f, 0.55f));
        Box(0, H - 260, W, 260, new Color(0f, 0f, 0.05f, 0.55f));

        float cx = W * 0.5f;
        Txt(cx - 900, 210, 888, 220, "MINI", 190, Cyan, TextAnchor.MiddleRight, FontStyle.BoldAndItalic);
        Txt(cx + 12, 210, 900, 220, "DRIFT", 190, Pink, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
        Txt(0, 420, W, 50, "3D ARCADE RACING   -   3 LAPS   -   DRIFT FOR POINTS", 34, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold, false);

        float a = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
        Color oldColor = GUI.color;
        GUI.color = new Color(0.1f, 0.85f, 1f, 0.95f);
        if (GUI.Button(new Rect(W * 0.5f - 220, 550, 440, 72), "START RACE")) race.StartRace();
        GUI.color = new Color(1f, 0.2f, 0.65f, 0.95f);
        if (GUI.Button(new Rect(W * 0.5f - 220, 640, 440, 65), "CUSTOMIZE CAR")) race.OpenCustomization();
        GUI.color = oldColor;
        Txt(0, 725, W, 45, "PRESS ENTER TO START", 25, new Color(1f, 0.95f, 0.4f, a));

        Color dim = new Color(1f, 1f, 1f, 0.8f);
        Txt(0, H - 235, W, 40, "W / UP  ACCELERATE        S / DOWN  BRAKE - REVERSE        A D / LEFT RIGHT  STEER", 28, dim, TextAnchor.MiddleCenter, FontStyle.Bold, false);
        Txt(0, H - 190, W, 40, "SPACE / SHIFT  HANDBRAKE DRIFT        R  RESPAWN AT LAST CHECKPOINT", 28, dim, TextAnchor.MiddleCenter, FontStyle.Bold, false);
        Txt(0, H - 145, W, 40, "C  CHANGE CAMERA        F1  GRAPHICS DEBUG (MVP MATRICES)        M  MUTE", 28, dim, TextAnchor.MiddleCenter, FontStyle.Bold, false);
        Txt(0, H - 90, W, 40, "Pass the checkpoints in order  -  Boost pads give speed  -  Dodge the moving obstacles", 24, new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f), TextAnchor.MiddleCenter, FontStyle.Normal, false);
    }

    void DrawCustomization()
    {
        Box(0, 0, W, H, new Color(0.015f, 0.005f, 0.06f, 0.78f));
        Txt(0, 90, W, 100, "CUSTOMIZE YOUR CAR", 72, Cyan, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
        Txt(0, 190, W, 45, "CHOOSE YOUR PAINT AND NEON STYLE", 27, new Color(1f, 1f, 1f, 0.8f));

        Color old = GUI.color;
        GUI.color = Color.white;
        Txt(W * 0.5f - 390, 315, 250, 55, "BODY COLOR", 30, Color.white);
        if (GUI.Button(new Rect(W * 0.5f - 360, 380, 90, 58), "<")) { CarCustomization.ChangeBody(-1); CarCustomization.Apply(car); }
        GUI.color = CarCustomization.BodyColor;
        GUI.Box(new Rect(W * 0.5f - 245, 380, 180, 58), " ");
        GUI.color = Color.white;
        if (GUI.Button(new Rect(W * 0.5f - 40, 380, 90, 58), ">")) { CarCustomization.ChangeBody(1); CarCustomization.Apply(car); }

        Txt(W * 0.5f - 390, 485, 250, 55, "STRIPE COLOR", 30, Color.white);
        if (GUI.Button(new Rect(W * 0.5f - 360, 550, 90, 58), "<")) { CarCustomization.ChangeStripe(-1); CarCustomization.Apply(car); }
        GUI.color = CarCustomization.StripeColor;
        GUI.Box(new Rect(W * 0.5f - 245, 550, 180, 58), " ");
        GUI.color = Color.white;
        if (GUI.Button(new Rect(W * 0.5f - 40, 550, 90, 58), ">")) { CarCustomization.ChangeStripe(1); CarCustomization.Apply(car); }

        Txt(W * 0.5f + 100, 315, 300, 55, "NEON COLOR", 30, Color.white);
        if (GUI.Button(new Rect(W * 0.5f + 120, 380, 90, 58), "<")) { CarCustomization.ChangeNeon(-1); CarCustomization.Apply(car); }
        GUI.color = CarCustomization.NeonColor;
        GUI.Box(new Rect(W * 0.5f + 235, 380, 180, 58), " ");
        GUI.color = Color.white;
        if (GUI.Button(new Rect(W * 0.5f + 440, 380, 90, 58), ">")) { CarCustomization.ChangeNeon(1); CarCustomization.Apply(car); }

        GUI.color = new Color(1f, 0.2f, 0.65f, 0.95f);
        if (GUI.Button(new Rect(W * 0.5f - 230, 735, 210, 65), "BACK")) race.CloseCustomization();
        GUI.color = new Color(0.1f, 0.85f, 1f, 0.95f);
        if (GUI.Button(new Rect(W * 0.5f + 20, 735, 210, 65), "START RACE")) race.StartRace();
        GUI.color = old;
        Txt(0, 840, W, 45, "Your choices are applied instantly to the car.", 24, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Normal, false);
    }

    void DrawCountdown()
    {
        int n = Mathf.CeilToInt(race.CountdownLeft);
        if (n < 1) return;
        float frac = race.CountdownLeft - Mathf.Floor(race.CountdownLeft);
        int size = (int)(260 + (1f - frac) * 40f);
        Color c = n == 1 ? Pink : (n == 2 ? Amber : Cyan);
        c.a = 0.4f + frac * 0.6f;
        Txt(0, 260, W, 400, n.ToString(), size, c);
    }

    void DrawRaceHud()
    {
        // ---- top-left: lap / time ----
        Box(40, 40, 400, 190, new Color(0f, 0f, 0.05f, 0.5f));
        Box(40, 40, 6, 190, Cyan);
        Txt(66, 46, 200, 30, "LAP", 24, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleLeft, FontStyle.Bold, false);
        Txt(66, 70, 300, 90, Mathf.Min(race.Lap, race.TotalLaps) + " / " + race.TotalLaps, 78, Color.white, TextAnchor.MiddleLeft);
        Txt(66, 150, 380, 40, "TIME  " + RaceManager.Fmt(race.RaceTime), 34, Cyan, TextAnchor.MiddleLeft, FontStyle.Bold, false);
        Txt(66, 188, 380, 34, "BEST LAP  " + RaceManager.Fmt(race.BestLap), 24, Amber, TextAnchor.MiddleLeft, FontStyle.Bold, false);

        string next = race.NextGate == 0 ? "FINISH LINE" : ("CHECKPOINT " + race.NextGate + " / " + (TrackBuilder.GateCount - 1));
        Txt(40, 240, 420, 34, "NEXT:  " + next, 22, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft, FontStyle.Bold, false);

        // ---- toast ----
        if (race.ToastTimer > 0f)
        {
            float a = Mathf.Clamp01(race.ToastTimer * 2f);
            Txt(0, 120, W, 90, race.Toast, 54, new Color(1f, 0.95f, 0.4f, a));
        }

        // ---- GO flash ----
        if (race.GoFlash > 0f)
            Txt(0, 260, W, 400, "GO!", 280, new Color(0.3f, 1f, 0.5f, Mathf.Clamp01(race.GoFlash * 1.5f)));

        // ---- minimap ----
        float mx = W - 340f, my = 40f, ms = 300f;
        Box(mx, my, ms, ms, new Color(0f, 0f, 0.05f, 0.5f));
        Box(mx, my, ms, 5f, Pink);
        if (track != null && track.MiniMap != null)
        {
            GUI.DrawTexture(new Rect(mx + 10f, my + 10f, ms - 20f, ms - 20f), track.MiniMap);
            Vector2 uv = track.MapUV(car.transform.position);
            float px = mx + 10f + uv.x * (ms - 20f), py = my + 10f + (1f - uv.y) * (ms - 20f);
            GUI.color = new Color(1f, 1f, 1f, 1f);
            GUI.DrawTexture(new Rect(px - 9f, py - 9f, 18f, 18f), soft);
            GUI.color = Pink;
            GUI.DrawTexture(new Rect(px - 7f, py - 7f, 14f, 14f), soft);
            GUI.color = Color.white;
        }

        // ---- speedometer ----
        DrawSpeedo(W - 250f, H - 250f, 170f);

        // ---- drift score ----
        Box(40, H - 250, 520, 210, new Color(0f, 0f, 0.05f, 0.5f));
        Box(40, H - 250, 6, 210, Pink);
        Txt(66, H - 245, 400, 30, "SCORE", 24, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleLeft, FontStyle.Bold, false);
        Txt(66, H - 218, 480, 80, car.TotalScore.ToString(), 70, Color.white, TextAnchor.MiddleLeft);
        if (car.Pending > 1f)
        {
            Txt(66, H - 135, 480, 50, "DRIFT  +" + Mathf.RoundToInt(car.Pending), 40, Pink, TextAnchor.MiddleLeft);
            Txt(66, H - 90, 480, 40, "COMBO x" + car.DriftMult.ToString("0.0"), 30, Amber, TextAnchor.MiddleLeft, FontStyle.Bold, false);
        }
        else
            Txt(66, H - 135, 480, 40, "DRIFT TO EARN POINTS", 24, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft, FontStyle.Bold, false);

        // ---- camera mode hint ----
        if (rig != null)
        {
            float ca = rig.LabelTimer > 0f ? Mathf.Clamp01(rig.LabelTimer * 2f) : 0.35f;
            Txt(0, H - 70, W, 40, "[C]  CAMERA:  " + rig.ModeName, 26, new Color(1f, 1f, 1f, ca), TextAnchor.MiddleCenter, FontStyle.Bold, false);
        }

        // ---- boost ----
        if (car.Boosting)
        {
            float f = 0.6f + 0.4f * Mathf.Sin(Time.time * 18f);
            Txt(0, H - 330, W, 90, "BOOST!", 70, new Color(1f, 0.7f, 0.15f, f));
        }
    }

    void DrawSpeedo(float cx, float cy, float R)
    {
        GUI.color = new Color(0f, 0f, 0.05f, 0.65f);
        GUI.DrawTexture(new Rect(cx - R * 1.35f, cy - R * 1.35f, R * 2.7f, R * 2.7f), soft);
        GUI.color = Color.white;

        const int n = 44;
        const float arc = 250f;
        float frac = Mathf.Clamp01(car.SpeedKMH / 240f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            float ang = -arc * 0.5f + arc * t;
            bool lit = t <= frac + 0.001f;
            Color c;
            if (!lit) c = new Color(1f, 1f, 1f, 0.12f);
            else if (car.Boosting) c = Amber;
            else if (t < 0.5f) c = Color.Lerp(Cyan, Pink, t / 0.5f);
            else c = Color.Lerp(Pink, new Color(1f, 0.35f, 0.2f), (t - 0.5f) / 0.5f);
            float len = (i % 5 == 0) ? 34f : 22f;
            Rot(ang, new Vector2(cx, cy));
            GUI.color = c;
            GUI.DrawTexture(new Rect(cx - 3f, cy - R, 6f, len), Texture2D.whiteTexture);
        }
        GUI.matrix = baseM;
        GUI.color = Color.white;

        Txt(cx - 130, cy - 70, 260, 120, Mathf.RoundToInt(car.SpeedKMH).ToString(), 100, Color.white);
        Txt(cx - 100, cy + 35, 200, 40, "KM/H", 30, Cyan, TextAnchor.MiddleCenter, FontStyle.Bold, false);
    }

    void DrawFinish()
    {
        Box(0, 0, W, H, new Color(0.03f, 0f, 0.1f, 0.55f));
        float x = W * 0.5f - 460f;
        Box(x, 130, 920, 800, new Color(0f, 0f, 0.06f, 0.78f));
        Box(x, 130, 920, 8, Pink);
        Txt(x, 150, 920, 150, "FINISH!", 130, Amber, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);

        Txt(x + 60, 320, 560, 50, "TOTAL TIME   " + RaceManager.Fmt(race.RaceTime), 40, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false);
        Txt(x + 60, 375, 560, 50, "BEST LAP   " + RaceManager.Fmt(race.BestLap), 36, Amber, TextAnchor.MiddleLeft, FontStyle.Bold, false);
        Txt(x + 60, 430, 560, 50, "DRIFT SCORE   " + car.TotalScore, 36, Pink, TextAnchor.MiddleLeft, FontStyle.Bold, false);

        Color rc = race.Rating == "S" ? Amber : (race.Rating == "A" ? Cyan : (race.Rating == "B" ? Color.white : new Color(1f, 1f, 1f, 0.6f)));
        Txt(x + 600, 310, 280, 40, "RATING", 26, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold, false);
        Txt(x + 600, 340, 280, 200, race.Rating, 170, rc, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);

        for (int i = 0; i < race.LapTimes.Count; i++)
        {
            bool best = Mathf.Approximately(race.LapTimes[i], race.BestLap);
            Txt(x + 60, 540 + i * 50, 600, 46, "LAP " + (i + 1) + "     " + RaceManager.Fmt(race.LapTimes[i]) + (best ? "   (BEST)" : ""),
                32, best ? Amber : new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Bold, false);
        }

        float a = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
        Txt(x, 830, 920, 70, "PRESS  ENTER  TO  RACE  AGAIN", 46, new Color(1f, 0.95f, 0.4f, a));
    }

    // ---------------------------------------------------------------- debug
    static string M(Matrix4x4 m)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < 4; r++)
        {
            Vector4 v = m.GetRow(r);
            sb.AppendFormat("{0,9:0.00} {1,9:0.00} {2,9:0.00} {3,9:0.00}\n", v.x, v.y, v.z, v.w);
        }
        return sb.ToString();
    }

    void DrawDebug()
    {
        if (cam == null) return;
        if (mono == null) mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Menlo", "DejaVu Sans Mono" }, 16);
        Font old = st.font;
        st.font = mono;

        Matrix4x4 model = car.transform.localToWorldMatrix;
        Matrix4x4 view = cam.worldToCameraMatrix;
        Matrix4x4 proj = cam.projectionMatrix;
        Vector4 clip = proj * view * model * new Vector4(0f, 0f, 0f, 1f);
        Vector3 ndc = clip.w != 0f ? new Vector3(clip.x, clip.y, clip.z) / clip.w : Vector3.zero;

        var sb = new StringBuilder();
        sb.AppendLine("GRAPHICS DEBUG  (F1 to hide)");
        sb.AppendLine("--------------------------------------------");
        sb.AppendLine("MODEL matrix M  (car local -> world)  = T * R * S");
        sb.Append(M(model));
        sb.AppendLine("VIEW matrix V  (world -> camera)");
        sb.Append(M(view));
        sb.AppendLine("PROJECTION matrix P  (perspective)");
        sb.Append(M(proj));
        sb.AppendLine("clip = P * V * M * (0,0,0,1)");
        sb.AppendFormat("     = ({0:0.00}, {1:0.00}, {2:0.00}, {3:0.00})\n", clip.x, clip.y, clip.z, clip.w);
        sb.AppendFormat("NDC  = clip.xyz / clip.w = ({0:0.00}, {1:0.00}, {2:0.00})\n", ndc.x, ndc.y, ndc.z);
        sb.AppendLine();
        sb.AppendFormat("Car position {0}\nCar rotation {1}\nCar scale    {2}\n", car.transform.position.ToString("0.0"), car.transform.eulerAngles.ToString("0"), car.transform.lossyScale.ToString("0.0"));
        sb.AppendFormat("Camera FOV {0:0.0} deg   aspect {1:0.00}   near {2}  far {3}\n", cam.fieldOfView, cam.aspect, cam.nearClipPlane, cam.farClipPlane);
        sb.AppendFormat("Lights: 1 directional (sun) + {0} point + {1} spot\n", pointLights, spotLights);
        sb.AppendLine("Shading: PBR lit materials, texture maps, emission maps, fog");

        Box(20, 280, 800, 560, new Color(0f, 0f, 0.05f, 0.82f));
        st.fontSize = 16; st.alignment = TextAnchor.UpperLeft; st.fontStyle = FontStyle.Normal;
        st.normal.textColor = new Color(0.6f, 1f, 0.8f, 1f);
        GUI.Label(new Rect(34, 290, 780, 540), sb.ToString(), st);
        st.font = old;
    }
}
