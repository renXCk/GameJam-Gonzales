# Rudolph the Red-Nosed (Game) Render

A third-person 3D parkour chase for Windows. You play Rudolph and sprint, slide and climb through a Christmas village, across a frozen river, through a pine forest, over a mountain pass and across the Elf Toy Factory rooftops to the Reindeer Refuge, with Santa chasing you the whole way. He lunges when close, throws a candy-cane hook at mid range and throws presents when far behind. Collect golden bells and finish fast for a high score. Difficulty (Easy / Normal / Hard) is in Settings.

- **Engine:** Unity **6000.3.9f1**, Universal Render Pipeline, Input System
- **Scenes:** `Assets/Scenes/MainMenu.unity` (first in the build) and `Assets/Scenes/RudolphEscape.unity`
- **Documentation:**
  - [Technical Design Document](Assets/Documentation/TechnicalDesignDocument.md)
  - [Player User Manual](Assets/Documentation/PlayerUserManual.md)

## Playing

- **Built game:** the Windows build is not stored in this repository. Unzip `RudolphTheRedNosed-Windows.zip` and run `RudolphTheRedNosed.exe`, or build it yourself with **Rudolph ▸ Build Windows Player** (output: `Builds/Windows/RudolphTheRedNosed.exe`).
- **In the editor:** open `Assets/Scenes/MainMenu.unity` and press Play.
- **Play length:** about 4 minutes for a player who knows the route on Normal, and over 5 minutes on Hard. First-time players take longer.

**Controls:**

| Action | Input |
|---|---|
| Run | WASD / arrow keys |
| Look | Mouse |
| Jump | Space (hold for a higher jump) |
| Sprint | Left Shift (4 s of stamina; emptying it exhausts you) |
| Slide | Left Ctrl or C while running |
| Climb a ledge | Jump at it while holding forward (automatic) |
| Look back at Santa | Q / right mouse button |
| Pause | Esc |

## Project tools (menu **Rudolph**)

The scenes, prefabs, materials, meshes, textures and post-processing profile are generated from code by the editor builder in `Assets/Editor/RudolphBuilder`.

| Menu item | What it does |
|---|---|
| **Build Game (Generate Assets + Scenes)** | Regenerates all generated assets and both scenes, and sets the build and player settings. **This overwrites manual edits to the generated scenes and assets**: make lasting changes in the builder code. |
| **Build Windows Player** | Builds `Builds/Windows/RudolphTheRedNosed.exe` |
| **Capture Preview Screenshots** | Renders gameplay viewpoints and all UI screens to `Screenshots/` |
| **Run Smoke Test (Play Mode)** | Automated end-to-end test of the game loop and the parkour/Santa mechanics (60 checks); report in `Logs/RudolphSmokeTest.txt` |

### Batch mode (Unity Editor closed)

Replace `"<Unity.exe>"` with your Unity 6000.3.9f1 executable and `"<project>"` with the project folder.

```bat
:: Generate assets and scenes
"<Unity.exe>" -batchmode -nographics -projectPath "<project>" -executeMethod RudolphGame.EditorTools.RudolphGameBuilder.BuildAllBatch -quit -logFile build.log

:: Build the Windows player
"<Unity.exe>" -batchmode -projectPath "<project>" -executeMethod RudolphGame.EditorTools.RudolphGameBuilder.BuildWindowsBatch -quit -logFile winbuild.log

:: Smoke test (no -quit; exit code 0 = pass, 1 = fail, 2 = timeout)
"<Unity.exe>" -batchmode -projectPath "<project>" -executeMethod RudolphGame.EditorTools.RudolphSmokeTest.RunBatch -smokeReport smoke.txt -logFile smoke.log

:: Preview screenshots (needs a GPU, so no -nographics)
"<Unity.exe>" -batchmode -projectPath "<project>" -executeMethod RudolphGame.EditorTools.RudolphCapture.CaptureAllBatch -quit -captureDir Screenshots
```

## Project layout

```
Assets/
  Scripts/       Runtime code (namespace RudolphGame)
    Core/        GameManager, SceneLoader, SettingsManager
    Player/      RudolphController, RudolphVisuals, ThirdPersonCamera, RearViewCamera
    Enemy/       SantaChaser, SantaVisuals, PursuitTrail, ThrownPresent
    Gameplay/    LevelManager, ScoreManager, Checkpoint, Collectible, hazards (falling snow,
                 steam vents, swinging hammers, conveyor belts) and trigger zones
    Audio/       AudioManager, ProceduralAudio (all music and SFX are synthesised in code)
    UI/          UIManager, MainMenuController, SettingsPanel, MenuButtonFx
    Effects/     TwinkleLights, SpinBob, FollowTargetXZ, MenuChaseLoop
  Editor/RudolphBuilder/   Builder, screenshot capture and smoke test
  Scenes/  Prefabs/  Materials/  Models/Generated/  Textures/  Settings/   (generated)
  Documentation/           TDD and player manual
Builds/Windows/            Windows build output
```

## Distributing the build

Zip the contents of `Builds/Windows/`, **leaving out** the folder ending in `_BurstDebugInformation_DoNotShip`.

## Credits and assets

All code, models (built from Unity primitives and generated meshes) and audio (synthesised at runtime, with original melodies) were made for this project. There are no third-party art, music or sound assets and no Asset Store content.

The game uses these Unity Registry packages:

| Package | Version | Used for |
|---|---|---|
| Universal Render Pipeline | 17.3.0 | Rendering, URP Lit materials, post-processing |
| Input System | 1.18.0 | Player controls and menu navigation |
| Unity UI (uGUI) | 2.0.0 | Menus, HUD, settings and results screens |

Other packages from the Unity 3D project template are installed but not used by the game.
