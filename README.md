# MINI DRIFT - Unity 3D Arcade Racer

Everything (track, car, sky, textures, UI, sounds) is generated from C# code, so there are **no assets to import**.

## Run it (2 minutes)

1. Create a new Unity project: **3D (Built-in)** or **3D (URP)**. Unity 2021.3 LTS or newer, Unity 6 is fine.
2. Copy the `Assets/Scripts` folder from this zip into your project's `Assets` folder.
3. Open any scene (an empty one is fine) and press **Play**.

The game starts itself (`GameBootstrap.cs`). It switches off the default Main Camera and Directional Light and builds its own.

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

## Graphics concepts checklist (for the report and discussion)

| Concept | Where to point |
|---|---|
| 3D modelling with primitives and custom meshes | Car: `CarBuilder.cs` (cubes, cylinders). Road: custom `Mesh` built from vertices, UVs and triangles in `BuildRoad`. Mountains: `MeshUtil.Pyramid`. Sky: `MeshUtil.SkyDome` |
| Translation, rotation, scaling | Every `Prim(...)` call sets position and scale. Rotations in `BuildBarriers`, gates and pads. The car is a transform hierarchy: wheel pivot (steer) then wheel spin (roll) |
| Model, view, projection | Press **F1** in game: it prints M (car), V (camera) and P (perspective) and computes `clip = P*V*M*v`, then NDC. The camera is `CameraRig.cs` |
| Third-person camera and perspective projection | `CameraRig.cs`: follows behind the car, looks ahead, FOV widens with speed (58 to 74, plus boost) |
| Lighting and shading | `SkyBuilder.cs`: directional sun with soft shadows, ambient light, fog. `BuildLamps`: real point lights. `CarBuilder`: headlight spot light, underglow and tail point lights. Materials are PBR (smoothness, metallic, emission) |
| Texture mapping and material properties | `ProceduralAssets.cs`: road, grid, windows, boost arrows and chequered flag are painted in code, then UV-mapped and tiled. Emission maps make them glow |
| Real-time animation | Wheels spin and steer, body roll and pitch, sliding blocks and spinning bars, pulsing boost pads, floating crystals |
| Keyboard input and collision detection | `GameInput.cs`. Colliders on the car, barriers and obstacles. Trigger colliders on gates and pads |

## Split for presenting (3 members)

- **Member 1, Car:** `CarController.cs`, `CarBuilder.cs`, `CameraRig.cs`
- **Member 2, Track and Environment:** `TrackBuilder.cs`, `TrackComponents.cs`, `ProceduralAssets.cs`, `SkyBuilder.cs`
- **Member 3, Game logic and UI:** `RaceManager.cs`, `HUD.cs`, `GameBootstrap.cs`, `GameInput.cs`

Each file starts with a comment block naming the graphics concepts it demonstrates.

## Car customization

From the start screen choose **CUSTOMIZE CAR**. Use the left/right buttons to change body paint, stripe paint and neon lighting. Changes preview instantly and are used when the race starts.

## Easy tweaks

- Car feel: fields at the top of `CarController.cs` (`maxSpeed`, `accel`, `steerRate`, `gripNormal`, `gripDrift`).
- Track shape: the `Ctrl` array at the top of `TrackBuilder.cs`. Keep it a closed loop that doesn't cross itself.
- Number or position of pads and obstacles: the `f[]` arrays in `BuildPads` and `BuildObstacles`.
- Laps: `TotalLaps` in `RaceManager.cs`.

## Troubleshooting

- **Pink or black materials:** the project is probably HDRP. Use the 3D (Built-in) or URP template.
- **Compile errors:** copy the exact message from the Console. Make sure all 11 `.cs` files are in `Assets/Scripts`.
- **Input errors:** `GameInput.cs` handles both the old and new Input System. If you see an input error, send the message.
- **Making a standalone build:** in Project Settings > Graphics > Always Included Shaders, add `Standard` (or `Universal Render Pipeline/Lit`) and `Sprites/Default`. Otherwise materials can turn pink in the build.
- **Extra glow (optional):** with URP, add a Global Volume with Bloom (Threshold ~1, Intensity ~1.5) and tick *Post Processing* on the camera. The game looks good without it.
