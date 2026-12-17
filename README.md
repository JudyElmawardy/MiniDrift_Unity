# MINI DRIFT - Unity 3D Arcade Racer

Everything (track, car, sky, textures, UI, sounds) is generated from C# code, so there are **no assets to import**.

## Controls

| Key | Action |
|---|---|
| W / Up | Accelerate |
| S / Down | Brake, then reverse |
| A D / Left Right | Steer |
| Space / Shift | Handbrake drift |
| R | Respawn at last checkpoint |
| C | Switch camera: chase, cockpit (driver), hood |
| Enter | Start / race again |
| F1 | Graphics debug overlay (live Model, View, Projection matrices) |
| M | Mute |

## Proposal checklist

| Proposal item | Where |
|---|---|
| 3D racing environment: road, barriers, surroundings | `TrackBuilder.cs` (BuildRoad, BuildBarriers, BuildScenery) |
| Car movement: acceleration, braking, steering, drifting | `CarController.cs` (FixedUpdate) |
| Third-person camera | `CameraRig.cs` |
| Speedometer | `HUD.cs` (DrawSpeedo) |
| 3 laps | `RaceManager.cs` |
| Checkpoint gates in the correct order | `TrackBuilder.BuildGates` + `RaceManager.GateEntered` |
| Drifting score | `CarController.cs` (slip angle x speed x combo) |
| Speed boosts | `TrackBuilder.BuildPads`, `BoostPad` in `TrackComponents.cs` |
| Animated obstacles | `TrackBuilder.BuildObstacles`, `MovingObstacle` in `TrackComponents.cs` |
| Start screen, car customization, HUD (timer, laps, score), victory screen | `HUD.cs`, `CarCustomization.cs` |



## Split for presenting 

- **Jana Amr Ahmed, Car:** `CarController.cs`, `CarBuilder.cs`, `CameraRig.cs`
- **Judy Kamal Elmawardy, Track and Environment:** `TrackBuilder.cs`, `TrackComponents.cs`, `ProceduralAssets.cs`, `SkyBuilder.cs`
- **Sama Ahmed Elbahrawy, Game logic and UI:** `RaceManager.cs`, `HUD.cs`, `GameBootstrap.cs`, `GameInput.cs`
