# Coin Quest

**A 2D pixel-art platformer built with Unity Tilemaps.** Run, jump, collect coins, avoid hazards, outmaneuver two kinds of enemies, and reach the finish flag. Coin Quest was made for the Week 3 game-development mini project and includes keyboard and touch controls, a title screen, pause/resume flow, music, sound effects, and particle feedback.

> **Project status:** The Unity Editor gameplay and menus have been checked in Play Mode. An Android test APK was also built, but it is a 32-bit ARMv7 test build. Device touch behavior, store-ready ARM64/IL2CPP settings, and performance profiling still need to be checked on target hardware.

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Open the project](#open-the-project)
- [Play](#play)
- [Level design](#level-design)
- [Project structure](#project-structure)
- [How the game is built](#how-the-game-is-built)
- [Android build](#android-build)
- [Testing checklist](#testing-checklist)
- [Known limits](#known-limits)
- [Assets and licensing](#assets-and-licensing)

## Features

- A complete side-scrolling level made from Unity 2D Tilemaps: solid terrain, one-way platforms, gaps, spikes, and a raised finish area.
- A controllable player with idle, run, and jump animation frames, coyote time, and jump buffering.
- Two enemy behaviors: patrol enemies walk back and forth inside a lane; a chase enemy detects the player nearby, follows while grounded, and returns when the player gets away.
- Fifteen coins, a live coin/lives HUD, three lives, respawn, game-over and level-complete panels.
- A finish flag that awards a small trophy to the runner.
- A main menu and pause menu with Play, Resume, Restart Level, and Main Menu actions.
- Looping background music and five sound effects: jump, coin, stomp, death, and win. A mute option is available.
- Particle bursts for coin pickup, enemy stomp, player death, and level completion.
- Keyboard controls for the Editor and an on-screen joystick and jump button for phones. The touch controls are positioned inside the screen corners and scaled down to leave more room for play.
- A safe-area-aware HUD and a small frame and memory overlay for device checks.

## Requirements

- **Unity Editor:** Unity 2022.3 LTS. This project was last opened with **2022.3.62f3**.
- **Packages:** Unity 2D Sprite, 2D Tilemap, and UI packages are listed in `Packages/manifest.json` and resolve through Unity Package Manager.
- **Android:** Android Build Support, Android SDK & NDK Tools, and OpenJDK for Android builds.
- **Optional art generation:** Python 3 with Pillow and NumPy to regenerate the project's procedural sprites and sound files.

## Open the project

1. Download or clone this repository.
2. In Unity Hub, choose **Add** (or **Add project from disk**) and select the repository folder—the folder containing `Assets`, `Packages`, and `ProjectSettings`.
3. Open with Unity **2022.3 LTS**. If Hub offers a different installed 2022.3 patch, it can usually upgrade/reimport the project; keep a copy before intentionally upgrading Unity versions.
4. Wait for Unity to import the assets and finish compiling scripts. The saved game scene is `Assets/Scenes/Level.unity`.
5. If the scene needs to be regenerated, open it or run **Tools → Week 3 → Rebuild Level Scene** from the Unity menu.
6. Press **Play**. The Coin Quest title screen appears; select **Play** to enter the level.

Unity creates the `Library` folder locally during import. It is intentionally not stored in Git and can take a few minutes to regenerate on first open.

## Play

| Action | Keyboard / Editor | Phone |
| --- | --- | --- |
| Move | **A / D** or **← / →** | On-screen joystick, bottom left |
| Jump | **Space**, **W**, or **↑** | Jump button, bottom right |
| Pause / resume | **P** or **Esc**, then choose Resume | Pause and Resume buttons |
| Restart | **R** or Restart Level in pause menu | Restart Level in pause menu |
| Return to title | Main Menu in pause menu | Main Menu in pause menu |
| Mute / unmute | **M** or the sound button | Sound button |
| Toggle performance overlay | **F1** or tap the FPS line | Tap the FPS line |

Collect coins and move right through the level. Avoid spikes and enemy sides; jumping onto an enemy stomps it. Reach the flag at the far end to complete the run. The player has three lives.

## Level design

The level is generated from the text map `Assets/Tools~/level_layout.txt`. It is 100 cells wide and 16 cells tall; each character represents one cell in the grid.

| Symbol | Meaning |
| --- | --- |
| `#` | Ground (grass top and dirt below) |
| `B` | Stone block |
| `=` | One-way wooden platform |
| `^` | Spikes |
| `o` | Coin |
| `S` | Patrol enemy |
| `b` | Chase enemy |
| `P` | Player start |
| `F` | Finish flag |

Edit the map and run **Tools → Week 3 → Rebuild Level Scene** to regenerate the scene and associated tile/prefab assets. Unity saves the result at `Assets/Scenes/Level.unity`.

## Project structure

```text
Assets/
├── Art/                 Pixel-art sprites and touch-control UI
├── Audio/               Background music and sound effects
├── Editor/              LevelBuilder and the rebuild menu command
├── Prefabs/             Coin, enemy, and finish-flag prefabs
├── Scenes/              Saved Level scene
├── Scripts/
│   ├── Audio/            Music, sound effects, mute
│   ├── Core/             Game state, camera, geometry, frame stats
│   ├── Enemies/          Patrol, chase, and shared enemy behavior
│   ├── Fx/                Particle bursts
│   ├── Input/             Keyboard and virtual touch controls
│   ├── Player/            Player movement and animation
│   ├── UI/                HUD and screen safe-area layout
│   └── World/             Coins, hazards, and finish flag
├── Tiles/                Tile assets referenced by the scene
└── Tools~/               Level map and optional procedural art generator
Packages/                 Unity package manifest and lock file
ProjectSettings/          Unity project, build, and input settings
```

### Main scripts

| Script | Responsibility |
| --- | --- |
| `Assets/Editor/LevelBuilder.cs` | Reads the map, creates tilemap content and game objects, and saves the level scene. |
| `Assets/Scripts/Player/PlayerController.cs` | Player movement, jumping, ground detection, and damage response. |
| `Assets/Scripts/Enemies/PatrolEnemy.cs` | Patrols within a fixed lane and turns at its endpoints. |
| `Assets/Scripts/Enemies/ChaseEnemy.cs` | Detects and follows the player within its chase radius, then returns to its lane. |
| `Assets/Scripts/Enemies/EnemyBase.cs` | Shared enemy movement, collision, and stomp behavior. |
| `Assets/Scripts/Core/GameManager.cs` | Coins, lives, respawn, pause, restart, win/lose states, and frame-rate setup. |
| `Assets/Scripts/Audio/AudioManager.cs` | Music, sound effects, and saved mute preference. |
| `Assets/Scripts/Fx/ParticleBurst.cs` | Short-lived collection, stomp, death, and finish effects. |
| `Assets/Scripts/Input/VirtualJoystick.cs` and `JumpButton.cs` | Touch input for movement and jumping. |
| `Assets/Scripts/UI/SafeArea.cs` and `HudUI.cs` | HUD layout, menus, and screen safe-area handling. |

## How the game is built

`LevelBuilder` is an Editor script. Use **Tools → Week 3 → Rebuild Level Scene** after changing the map. Unity serializes the generated scene and assets into the repository; the project does not require running the generator on every launch. Keep the `.meta` files with their assets because they preserve Unity's asset identifiers and scene references.

### Optional procedural art regeneration

The folder `Assets/Tools~` is hidden from Unity's normal asset import because its name ends with `~`. It contains `generate_assets.py` and the level text map. To regenerate the pixel-art and audio assets:

1. Install Python 3, Pillow, and NumPy.
2. Open a terminal in `Assets/Tools~`.
3. Run `python generate_assets.py`.
4. Return to Unity and allow the changed assets to reimport.

Regenerating art changes files under `Assets/Art` and `Assets/Audio`; commit those changes if they should be part of the project history.

## Android build

The project includes an Android test build configuration. A test APK was built previously, but the APK itself is not committed in this source repository. Follow these steps to create your own build:

1. In Unity Hub, install **Android Build Support**, including **Android SDK & NDK Tools** and **OpenJDK**, for the Unity 2022.3 Editor.
2. In Unity, open **File → Build Settings**, select **Android**, and choose **Switch Platform** if needed. Confirm `Assets/Scenes/Level.unity` is enabled in the scene list.
3. In **Edit → Project Settings → Player → Android**, review the product name and package identifier. The current identifier is `com.coinquest.platformer`; change it to a unique identifier if you publish your own app.
4. For a store release, choose ARM64 and IL2CPP, set the version and target API required by the store, and configure your own signing keystore under **Publishing Settings**. Never commit signing keys or passwords.
5. Build an **APK** for direct device testing. Choose **Build App Bundle (AAB)** for a Google Play upload.
6. Install and test on a real device: touch controls, safe areas, music/SFX, pause/resume, orientation, and frame rate.

An earlier test APK used ARMv7 and Unity debug signing. It is useful only as a test artifact; it is not a Play Store release build. iOS builds require macOS and Xcode.

## Testing checklist

Use this checklist when testing a new Unity version or device build:

- [ ] Project opens with Unity 2022.3 LTS and scripts compile without errors.
- [ ] Title menu starts the level; pause, resume, restart, and Main Menu work.
- [ ] Player moves and jumps from both keyboard and touch input.
- [ ] Patrol enemies turn at their lane endpoints; the chase enemy follows and returns correctly.
- [ ] Coins update the counter and play their sound and particle effect.
- [ ] Spikes and enemy collisions reduce lives, trigger death feedback, and respawn.
- [ ] Stomping an enemy works; the finish flag opens the completion state and shows the trophy.
- [ ] Music loops and all five sound effects play; mute works across a session restart.
- [ ] Touch controls and HUD remain visible and usable in landscape safe areas.
- [ ] Test different aspect ratios and a real phone; record frame time before claiming performance improvements.
- [ ] Release build uses ARM64, suitable signing, a unique package ID, and the required store settings.

## Known limits

- The game currently has one authored level.
- The Android APK checked during development was a debug-signed, 32-bit ARMv7 test build, not a release package.
- Touch controls, safe-area behavior, aspect ratios, and performance have not been verified across a physical-device matrix.
- The performance overlay is provided for testing; no measured device benchmark is included.
- iOS export has not been built or tested and requires macOS with Xcode.

## Assets and licensing

The sprites, music, and sound effects in this project were generated for Coin Quest, and no Asset Store content is intentionally included. This repository does not currently include a separate open-source license. Public availability on GitHub does not by itself grant permission to redistribute or reuse the project; contact the repository owner for permission.
