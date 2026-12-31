# VYBORA — QA & Android Device Test Checklist

## Automated Verification Completed in Build Environment
- [x] Unity 6 package manifest JSON syntax (`Packages/manifest.json`)
- [x] Android manifest XML syntax & minimal permissions (`Assets/Plugins/Android/AndroidManifest.xml`)
- [x] Custom 512×512 launcher icon & 7 city/road/building PBR textures generated & verified
- [x] 16 synthesized WAV audio clips generated & verified (22050 Hz PCM mono)
- [x] Fallback binary glTF 2.0 (`.glb`) models generated & verified (`vybora_fallback_avatar.glb`, `vybora_sedan.glb`)
- [x] Backend unit tests (`Backend/tests/test_backend.py`: 8/8 passing)
- [x] Secret scan: zero embedded JWT / API keys anywhere in `VYBORA/`
- [ ] Roslyn C# compile check (see `OUTPUT/BUILD_REPORT.md` for live result)

## Pending On-Device / Unity Editor Verification (Requires Unity 6 + Android Device/Emulator)
- [ ] Generate all 5 scenes via `VYBORA -> Generate All Scenes` with zero Console errors
- [ ] Verify APK builds cleanly via `VYBORA -> Build Android APK` -> `OUTPUT/VYBORA.apk`
- [ ] Install APK on Android 8.0+ (API 26+) device/emulator and verify launch & custom icon
- [ ] Main Menu -> Character Creator -> Photo upload (JPG/PNG) -> Neural4D backend generation -> GLB load
- [ ] Offline fallback avatar selection & movement
- [ ] Ground collision (no falling through roads/sidewalks) & building collision (no clipping)
- [ ] Camera obstacle avoidance (SphereCast prevents clipping through walls)
- [ ] Vehicle entry/exit (safe exit position check when parked near a wall)
- [ ] Vehicle steering, acceleration, braking, reverse, handbrake, headlights, brake lights, horn
- [ ] Fuel consumption decreases only while engine is running
- [ ] Low-fuel warning triggers at 15% without spamming
- [ ] Empty fuel stops powered acceleration while preserving steering, braking, and coasting
- [ ] Petrol station parking zone -> `REFUEL` button -> 25%/50%/Full/+5L/-5L -> stationary check -> balance deducted -> fuel saved
- [ ] Save/load persistence across Android pause, resume, and force-close
- [ ] Frame rate check: 30 FPS low-end / 60 FPS capable Android devices
