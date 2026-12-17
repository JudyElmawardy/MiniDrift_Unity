using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Keyboard input that works whether the project uses the old Input Manager
/// or the new Input System package (Unity 6 default).
/// </summary>
public static class GameInput
{
#if ENABLE_INPUT_SYSTEM
    static bool Held(Key k)   { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
    static bool Tapped(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }

    public static float Vertical   { get { return ((Held(Key.W) || Held(Key.UpArrow)) ? 1f : 0f) - ((Held(Key.S) || Held(Key.DownArrow)) ? 1f : 0f); } }
    public static float Horizontal { get { return ((Held(Key.D) || Held(Key.RightArrow)) ? 1f : 0f) - ((Held(Key.A) || Held(Key.LeftArrow)) ? 1f : 0f); } }
    public static bool Handbrake   { get { return Held(Key.Space) || Held(Key.LeftShift) || Held(Key.RightShift); } }
    public static bool Confirm     { get { return Tapped(Key.Enter) || Tapped(Key.NumpadEnter); } }
    public static bool Respawn     { get { return Tapped(Key.R); } }
    public static bool DebugToggle { get { return Tapped(Key.F1); } }
    public static bool Mute        { get { return Tapped(Key.M); } }
    public static bool CameraSwitch { get { return Tapped(Key.C); } }
#else
    static bool Held(KeyCode k)   { return Input.GetKey(k); }
    static bool Tapped(KeyCode k) { return Input.GetKeyDown(k); }

    public static float Vertical   { get { return ((Held(KeyCode.W) || Held(KeyCode.UpArrow)) ? 1f : 0f) - ((Held(KeyCode.S) || Held(KeyCode.DownArrow)) ? 1f : 0f); } }
    public static float Horizontal { get { return ((Held(KeyCode.D) || Held(KeyCode.RightArrow)) ? 1f : 0f) - ((Held(KeyCode.A) || Held(KeyCode.LeftArrow)) ? 1f : 0f); } }
    public static bool Handbrake   { get { return Held(KeyCode.Space) || Held(KeyCode.LeftShift) || Held(KeyCode.RightShift); } }
    public static bool Confirm     { get { return Tapped(KeyCode.Return) || Tapped(KeyCode.KeypadEnter); } }
    public static bool Respawn     { get { return Tapped(KeyCode.R); } }
    public static bool DebugToggle { get { return Tapped(KeyCode.F1); } }
    public static bool Mute        { get { return Tapped(KeyCode.M); } }
    public static bool CameraSwitch { get { return Tapped(KeyCode.C); } }
#endif
}
