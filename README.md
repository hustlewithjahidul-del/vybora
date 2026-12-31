# VYBORA

> **Your Face. Your World. Your Journey.**

VYBORA is an offline-first, single-player, third-person **Unity 6 (URP)** open-world driving simulator for Android featuring a personal AI 3D avatar workflow (via **Neural4D OpenAPI v1** proxied through a secure backend), realistic `WheelCollider` vehicle physics, genuine fuel consumption and petrol station refueling, dynamic URP lighting (Morning / Afternoon / Golden Hour / Night), traffic, synthesized sound, and persistent local saves.

---

## Project Architecture

```text
VYBORA/
├── Assets/
│   ├── Scenes/                  # Generated in Unity via VYBORA -> Generate All Scenes
│   │   ├── Boot.unity
│   │   ├── MainMenu.unity
│   │   ├── CharacterCreator.unity
│   │   ├── GameWorld.unity
│   │   └── TestEnvironment.unity
│   ├── Scripts/
│   │   ├── Core/                # GameManager, SceneLoader, SaveManager, AudioManager
│   │   ├── Player/              # PlayerController, PlayerAnimation, PlayerInteraction
│   │   ├── Vehicle/             # VehicleController, VehicleInput, VehicleCamera, VehicleEntryExit, VehicleAudio
│   │   ├── Fuel/                # FuelSystem, FuelWarning, RefuelingManager
│   │   ├── Character/           # CharacterGenerator, CharacterLoader, ModelValidator
│   │   ├── Environment/         # EnvironmentManager, TrafficManager, InteractionManager
│   │   └── UI/                  # MainMenuUI, DrivingHUD, MobileControls, RefuelUI, SettingsUI, CharacterCreatorUI, SafeAreaFitter
│   ├── Editor/
│   │   ├── VyboraSceneBuilder.cs  # Generates all 5 scenes, city, petrol station, vehicle, player, and mobile UI
│   │   └── VyboraBuildScript.cs   # Configures Android PlayerSettings and builds OUTPUT/VYBORA.apk
│   ├── Art/
│   │   ├── Characters/vybora_fallback_avatar.glb
│   │   ├── Vehicles/vybora_sedan.glb
│   │   └── Textures/              # 7 PBR albedo maps + vybora_icon_512.png launcher icon
│   ├── Audio/                     # 16 synthesized WAV audio clips (also mirrored in Resources/Audio/)
│   ├── Resources/
│   │   ├── Audio/                 # Runtime-loaded SFX, engine, horn, ambience, music, fuel cues
│   │   └── Textures/              # Runtime-loaded city/road/building/grass/sidewalk textures
│   └── Plugins/Android/           # AndroidManifest.xml + gradleTemplate.properties
├── Backend/                       # Secure FastAPI proxy for Neural4D OpenAPI v1
│   ├── main.py
│   ├── requirements.txt
│   ├── .env.example
│   ├── Dockerfile
│   └── tests/test_backend.py
├── Tools/
│   └── generate_assets.py         # Reproducible procedural texture, icon, WAV, and GLB generator
├── Packages/manifest.json         # Unity 6 LTS + URP 17 + glTFast 6.9
├── ProjectSettings/
└── .github/workflows/build-android.yml
```

---

## Unity Setup & Building `VYBORA.apk`

1. **Install Unity 6 LTS (`6000.0.32f1`)** via Unity Hub with modules:
   - **Android Build Support**
   - **OpenJDK**
   - **Android SDK & NDK Tools**
2. **Open the `VYBORA/` folder** in Unity Hub. Unity resolves `Packages/manifest.json` (URP, uGUI, glTFast, Input System, Android JNI).
3. In the Unity menu bar, click:
   - **`VYBORA → Generate All Scenes`** (builds all 5 scenes under `Assets/Scenes/` and registers them in Build Settings)
   - **`VYBORA → Configure Android Project`** (sets package `com.vybora.drivinggame`, IL2CPP, ARM64 + ARMv7, API 26–35, landscape orientation, custom launcher icon)
   - **`VYBORA → Build Android APK`** (exports `OUTPUT/VYBORA.apk`)
4. Or build headlessly via CLI:
   ```bash
   unity-editor -quit -batchmode -nographics -projectPath ./VYBORA \
     -executeMethod Vybora.Editor.VyboraBuildScript.BuildAndroidFromCI \
     -logFile build.log
   ```
5. Or push to GitHub with `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` secrets configured to run `.github/workflows/build-android.yml`.

---

## Secure Neural4D OpenAPI v1 Backend Setup

> **Security:** Never embed your Neural4D API key in the Unity/Android app. Run `Backend/` on a secure HTTPS server and set `NEURAL4D_API_KEY` as an environment variable.

```bash
cd Backend
cp .env.example .env
# Edit .env and set NEURAL4D_API_KEY=<your_real_key>
python3 -m pip install -r requirements.txt
uvicorn main:app --host 0.0.0.0 --port 8000
```

In the game's **Settings** menu, enter your backend's public HTTPS URL (e.g., `https://api.yourdomain.com`). The Android app then uploads portraits to:
- `POST /api/v1/avatar/generate` → proxies `POST https://api.neural4d.com/openapi/v1/files` (201) + `POST /openapi/v1/3dmodels/generations` (202)
- `GET  /api/v1/avatar/status/{task_id}` → proxies `GET https://api.neural4d.com/openapi/v1/tasks/task-info?id=...` (200)
- `GET  /api/v1/avatar/download/{task_id}` → validates HTTPS origin & GLB v2 binary header before streaming to Android

If offline or if the backend URL is not set, players can tap **Use Default Avatar** and play the full driving world offline.

---

## Controls

### On Foot (Android Touch / Editor Keyboard)
- **Virtual Joystick** / `WASD`: Walk relative to camera
- **RUN** / `Left Shift`: Sprint
- **Touch Drag** / Right-mouse drag: Orbit camera
- **ENTER** / `E`: Enter nearby vehicle

### Driving (Android Touch / Editor Keyboard)
- **`<` / `>`** / `A` & `D`: Steer
- **GAS** / `W`: Accelerate
- **BRAKE** / `S`: Brake (auto-reverses from standstill)
- **REV** / `R`: Reverse gear
- **P** / `Space`: Handbrake
- **HORN** / `H`: Dual-tone horn
- **CAM**: Cycle Chase / Close Chase / Hood camera
- **LIGHTS**: Toggle headlights
- **TIME**: Cycle Morning / Afternoon / Golden Hour / Night
- **REFUEL AT PUMP**: Appears when parked near the petrol station fuel pumps
- **EXIT**: Safely exit vehicle onto obstacle-checked side ground

---

## Running Backend Tests

```bash
python3 -m unittest discover -s Backend/tests -v
```
