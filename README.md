# City Highway Dodger Game

City Highway Dodger is a 3D, third-person endless driving game developed in Unity with C#. You control a car on a three-lane city highway, avoid incoming traffic, jump over obstacles, and try to survive for as long as possible. The longer you survive, the faster traffic moves and the more challenging the game becomes.

## How to Play

1. The car starts driving automatically when the game begins.
2. Steer left or right to avoid oncoming vehicles. Watch carefully, because some traffic cars can change lanes.
3. Jump when necessary to avoid a collision, then land safely back on the road.
4. Keep driving to increase your score and beat your best score.
5. If you collide with another vehicle, the game ends and displays **WRECKED!** and your final score. Press **R** to start a new run.

### Keyboard Controls

| Key | Action |
| --- | --- |
| A or Left Arrow | Steer left |
| D or Right Arrow | Steer right |
| Space | Jump while on the ground |
| R | Restart after a crash |

Driving speed increases automatically, so there is no accelerator or brake control. The current score increases while you survive; the best score is saved locally and shown on screen.

## Game Features

- Three-lane highway with randomly generated oncoming traffic and lane-changing vehicles.
- Smooth third-person camera following the player car.
- Car jumping, gravity, steering and collision detection.
- Increasing traffic speed and difficulty as the score rises.
- Dynamic city environment with buildings, trees, pedestrians, streetlights and lane markings.
- Night-to-sunrise-to-morning lighting transition.
- Engine/exhaust audio, crash sound effects and headlights.
- Real-time score display, locally saved best score and instant restart after a crash.

## Download and Run the Game

This repository contains the complete **Unity source project**, not a precompiled Windows executable. You can play it directly in the Unity Editor or build a standalone desktop version yourself.

### Requirements

- A computer capable of running Unity and its Universal Render Pipeline (URP).
- [Unity Hub](https://unity.com/download) and **Unity Editor 6000.7.1f1** (the version recorded in the project settings).
- Keyboard for gameplay; an internet connection for the initial package download.
- Windows Build Support if you want to create a Windows standalone executable.

### Option 1: Download as ZIP (Recommended)

1. Go to the [GitHub repository](https://github.com/anikethpawar1/City-Highway-Dodger-game).
2. Select the **main** branch, click the green **Code** button, and choose **Download ZIP**.
3. Extract the ZIP file to a folder on your computer. The extracted project folder should contain Assets, Packages and ProjectSettings.
4. Install Unity Hub and the required Unity Editor version. If it is not shown in Hub, check the [Unity download archive](https://unity.com/releases/editor/archive).
5. Open Unity Hub, select **Projects > Add > Add project from disk** (or the equivalent Open/Add option), and choose the extracted project folder itself.
6. Open the project with Unity 6000.7.1f1. Wait for Unity to import assets, restore packages and compile scripts; the initial import can take several minutes.
7. In Unity's Project window, open **Assets > s1123545_Final.unity**. This is the final driving game scene, not the GetStarted tutorial scene.
8. Click the **Play** button at the top of the Unity Editor, then click inside the Game view to focus input. Start playing using the keyboard controls above.

### Option 2: Clone with Git

If Git is installed, open a terminal and run:

```bash
git clone https://github.com/anikethpawar1/City-Highway-Dodger-game.git
cd City-Highway-Dodger-game
```

Then add that folder in Unity Hub and follow steps 5–8 above.

## Build a Standalone Windows Game

1. Open the final scene: Assets/s1123545_Final.unity.
2. Open **File > Build Profiles** in Unity 6.
3. Select or add a Windows desktop build profile and switch to it if necessary. Install any required Windows build module through Unity Hub.
4. In the profile's Scene List (or global Scene List), add s1123545_Final.unity, enable it, and make it the first scene. Exclude GetStarted_Scene.unity if you want the game to launch directly into Highway Dodger. The original project currently lists the tutorial scene by default.
5. Click **Build** or **Build and Run** and choose a new output folder outside the project source folders.
6. Once the build completes, open the generated .exe file. Keep its accompanying Data folder and other build files beside the executable.

## Project Structure

| Path | Purpose |
| --- | --- |
| [Assets/s1123545_Final.unity](Assets/s1123545_Final.unity) | Main Highway Dodger gameplay scene |
| [Assets/Tutorials/Settings/AutoCubeDodger.cs](Assets/Tutorials/Settings/AutoCubeDodger.cs) | Main gameplay controller: movement, traffic, collisions, score, lighting, audio and restart |
| Assets/ | Scenes, scripts, models, materials, textures and other game assets |
| Packages/ | Unity package dependencies, including the Input System and URP |
| ProjectSettings/ | Unity Editor and project configuration |

## Troubleshooting

- If the wrong scene opens, stop Play mode and open Assets/s1123545_Final.unity manually.
- If the keys do not respond, click the Game view and check that Play mode is active.
- If packages fail to resolve, check your internet connection and confirm the required Unity Editor version is installed.
- Unity recreates generated folders such as Library and Temp automatically; they are intentionally not included in the repository.

---

**Development tools:** Unity 6, C#, Universal Render Pipeline and Unity Input System.
