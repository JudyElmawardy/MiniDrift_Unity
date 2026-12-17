using System.Collections.Generic;
using UnityEngine;

public enum GameState { Menu, Customize, Countdown, Racing, Finished }

/// <summary>Game flow: menu -> countdown -> 3 laps with ordered checkpoints -> victory screen.</summary>
public class RaceManager : MonoBehaviour
{
    public GameState State = GameState.Menu;
    public int TotalLaps = 3;
    public int Lap = 1;
    public int NextGate = 1;
    public float RaceTime, LapTime, BestLap = -1f, CountdownLeft, GoFlash;
    public List<float> LapTimes = new List<float>();
    public string Toast = "";
    public float ToastTimer;
    public string Rating = "";

    [HideInInspector] public TrackBuilder track;
    [HideInInspector] public CarController car;
    [HideInInspector] public CameraRig rig;

    int lastShown, lastPassed;

    void Start()
    {
        if (GameBootstrap.SkipMenu) BeginCountdown();
        else State = GameState.Menu;
    }

    public void OpenCustomization()
    {
        if (State == GameState.Menu) State = GameState.Customize;
    }

    public void CloseCustomization()
    {
        if (State == GameState.Customize) State = GameState.Menu;
    }

    public void StartRace()
    {
        if (State == GameState.Menu || State == GameState.Customize) BeginCountdown();
    }

    void BeginCountdown()
    {
        State = GameState.Countdown;
        CountdownLeft = 3f;
        lastShown = 0;
        car.controlEnabled = false;
        rig.Snap();
    }

    public static string Fmt(float t)
    {
        if (t < 0f) return "--:--.--";
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return m + ":" + s.ToString("00.00");
    }

    void Say(string s, float seconds) { Toast = s; ToastTimer = seconds; }

    void Update()
    {
        float dt = Time.deltaTime;
        if (ToastTimer > 0f) ToastTimer -= dt;
        if (GoFlash > 0f) GoFlash -= dt;

        switch (State)
        {
            case GameState.Menu:
                if (GameInput.Confirm) BeginCountdown();
                break;

            case GameState.Customize:
                // The customization screen is controlled by the HUD buttons.
                break;

            case GameState.Countdown:
                CountdownLeft -= dt;
                int shown = Mathf.CeilToInt(CountdownLeft);
                if (shown != lastShown && shown > 0) { lastShown = shown; SFX.Play(SFX.Beep, 0.7f); }
                if (CountdownLeft <= 0f)
                {
                    State = GameState.Racing;
                    car.controlEnabled = true;
                    GoFlash = 1f;
                    SFX.Play(SFX.Go, 0.9f);
                }
                break;

            case GameState.Racing:
                RaceTime += dt;
                LapTime += dt;
                if (GameInput.Respawn) Respawn();
                break;

            case GameState.Finished:
                if (GameInput.Confirm) GameBootstrap.Restart();
                break;
        }
    }

    void Respawn()
    {
        Vector3 p; Quaternion q;
        track.PoseAt(track.GateIdx[lastPassed] + 3, out p, out q);
        car.Respawn(p, q);
        rig.Snap();
    }

    public void GateEntered(int idx)
    {
        if (State != GameState.Racing) return;
        if (idx == NextGate)
        {
            lastPassed = idx;
            if (idx == 0)
            {
                LapTimes.Add(LapTime);
                if (BestLap < 0f || LapTime < BestLap) BestLap = LapTime;
                if (Lap >= TotalLaps) { Finish(); return; }
                Say("LAP " + Lap + " COMPLETE   " + Fmt(LapTime), 2.5f);
                Lap++;
                LapTime = 0f;
                NextGate = 1;
                SFX.Play(SFX.Lap, 0.8f);
            }
            else
            {
                NextGate = (idx + 1) % TrackBuilder.GateCount;
                Say("CHECKPOINT " + idx + " / " + (TrackBuilder.GateCount - 1), 1.5f);
                SFX.Play(SFX.Beep, 0.6f);
            }
        }
        else if (idx != lastPassed)
        {
            Say("WRONG CHECKPOINT - NEXT IS " + (NextGate == 0 ? "THE FINISH" : "#" + NextGate), 1.8f);
        }
    }

    void Finish()
    {
        State = GameState.Finished;
        car.controlEnabled = false;
        float par = track.Length * TotalLaps / 26f;
        if (RaceTime <= par) Rating = "S";
        else if (RaceTime <= par * 1.15f) Rating = "A";
        else if (RaceTime <= par * 1.35f) Rating = "B";
        else Rating = "C";
        Say("FINISH!", 3f);
        SFX.Play(SFX.Lap, 1f);
    }
}
