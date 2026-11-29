# KARANTINA — Unity horror game

## Builds (headless)
```
~/Unity/Hub/Editor/6000.0.64f1/Editor/Unity -batchmode -nographics \
  -projectPath /workspace/project -executeMethod BuildTools.BuildLinux  # BuildWin / BuildAndroid
```
Outputs: `Build/Linux`, `Build/Windows/KARANTINA.exe`, `Build/Android/KARANTINA.apk` (IL2CPP, arm64-v8a).

## Smoke test (headless)
```
xvfb-run -a -s "-screen 0 1280x720x24" ./KARANTINA.x86_64 -autoplay -shots /tmp/shots \
  -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile /tmp/player.log
```
`-autoplay` + `-shots <dir>` drive `ScreenshotRunner`; it logs `SHOT`/`SHOTSTAT` lines and quits.

## URP gotchas learned here
- `Light.intensity` for point/spot lights is in **candela**; values around 1-10 are nearly black.
  Use ~120-200 for room lamps and ~350-500 for a flashlight.
- A single merged mesh covering the whole level (>100k verts, huge bounds) receives **no**
  additional lights: URP picks per-object light lists. The shell is therefore split into
  4x4-cell chunks (`LevelGenerator.ChunkedMeshes`).
- Semi-transparent additive dust with high alpha fogs the whole screen; keep alpha <= 0.12.
- Keep `_shots` QA cameras at spawn; teleporting into a room centre often faces a wall 1 m away.
