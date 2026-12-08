# Quality Optimizer — NARAKA: BLADEPOINT

Desktop application written in **C# / .NET 11 (WinForms)**. It detects the layout of your NARAKA: BLADEPOINT installation, lets you lower graphical, audio and engine (`boot.config`) quality settings, writes **only** the file that corresponds to each selected setting, and creates a restorable backup before every apply.

**Respected restriction:** the optimizer does not look for or create competitive advantages. It never touches character physics, upscalers / frame generation, Reflex, Anti-Lag, VSync, the FPS limit, render scale, or any network parameter.

---

## Table of contents

1. [What the program does / does not do](#what-the-program-does--does-not-do)
2. [Build and run](#build-and-run)
3. [Usage (step by step)](#usage-step-by-step)
4. [Automatic detection (how the scan works)](#automatic-detection-how-the-scan-works)
5. [Files the scan can find](#files-the-scan-can-find)
6. [Changes the program can make](#changes-the-program-can-make)
7. [What is never modified](#what-is-never-modified)
8. [What the scan did NOT find (and cannot change)](#what-the-scan-did-not-find-and-cannot-change)
9. [How files are edited (text level)](#how-files-are-edited-text-level)
10. [Audio note](#audio-note)
11. [Backups and restore](#backups-and-restore)
12. [Verification](#verification)
13. [Troubleshooting](#troubleshooting)
14. [Key terms](#key-terms)

---

## What the program does / does not do

### Does

- Detects which installation layout you have (Xbox / Microsoft Store, Steam, Epic, or a custom folder).
- Searches, in a **bounded** way, for the game's configuration files.
- Shows you exactly which files were found, their size and last modification date.
- Lets you pick quality reductions from a fixed catalog (10 options).
- Previews every change (`old value → new value`) before writing anything.
- Writes **only** the specific key/value that corresponds to the option you chose.
- Keeps the rest of each file byte-for-byte identical (key order, formatting, numbers, comments, CRLF).
- Validates JSON before and after editing.
- Creates a timestamped, restorable backup before every apply.
- Lets you restore any previous backup with one click.
- Refuses to write protected or disallowed keys.

### Does NOT do

- Does **not** touch character physics (`characterAdditionalPhysics1`).
- Does **not** touch upscalers or frame generation.
- Does **not** touch NVIDIA Reflex (`reflexMode`).
- Does **not** touch AMD Anti-Lag (`antiLag2Enabled`).
- Does **not** touch VSync (`vSyncCount`).
- Does **not** touch the FPS limit (`frameRateLimit`).
- Does **not** touch render scale (`renderScale`).
- Does **not** touch any network parameter (`serverId`, `login_md5`).
- Does **not** lower the resolution below what the game accepts (custom resolutions were removed because the game resets them).
- Does **not** patch binaries, bundles, or any file outside the catalog.
- Does **not** invent new keys in `boot.config` (only four existing keys are allowed).
- Does **not** modify `setting.json` (launcher settings are read-only / informational).
- Does **not** change the game's sample rate (audio is scaled via RTPC volume curves instead).

---

## Build and run (in case that you download the whole repository)

```powershell
cd <root>\NarakaOptimizer 
dotnet build
dotnet run
```

Open `NarakaOptimizer.sln` in Visual Studio 2022 or newer, or use the `dotnet` CLI as above. Requires the **.NET 11 SDK** and **Windows** (WinForms).

> Tip: close the optimizer window before rebuilding. While the `.exe` is running, MSBuild cannot replace it (the `MSB3026` warnings are harmless; the DLL still updates).

---

## Usage (step by step)

1. Type or browse to the game's **root** installation folder. When available, the program suggests common Xbox, Steam and Epic locations automatically.
2. Click **Scan**. The program shows the detected layout and the files it found.
3. Check the optimizations you want and pick values where a drop-down is offered.
4. Click **Preview changes** to see `old → new`, or **Apply optimizations**.
5. If something breaks: click **Restore backup…** and pick the timestamp.
6. **Restart the game** after applying or restoring.

---

## Automatic detection (how the scan works)

The scanner is **bounded** so it cannot hang on huge installs and does not enter log/cache folders.

### Hard limits

| Limit | Value |
|---|---|
| Maximum folder depth | 4 levels below the root you typed |
| Maximum directories visited | 4,000 |
| Ignored folder names (case-insensitive) | `logs`, `log`, `downloadcache`, `prepatch`, `ccrecord`, `streamingassets` |
| Reparse points (symlinks / junctions) | Skipped, to avoid loops |
| Permission / IO errors | Caught and skipped silently |

### What it searches for

The scanner looks for these names (files or folders) during the bounded walk:

`NarakaBladepoint.exe`, `NarakaBladepoint_Data`, `QualitySettingsData.txt`, `QualitySettingsData.json`, `AudioPreference.json`, `setting.json`, `MicrosoftGame.Config`, `boot.config`.

### Layout detection

The layout is decided **first**, from the root path you typed:

| Layout | Signal | Typical graphics path |
|---|---|---|
| Xbox / Microsoft Store (MSIX) | Path contains `XboxGames`, **or** `MicrosoftGame.Config` exists in the root or in `Content\` | `<root>\Content\NarakaBladepoint_Data\QualitySettingsData.txt` |
| Steam | Path contains `steamapps` | `<root>\NarakaBladepoint_Data\QualitySettingsData.txt` |
| Epic | Path contains `Epic Games` | `<root>\NarakaBladepoint_Data\QualitySettingsData.txt` |
| Custom | Presence of `NarakaBladepoint.exe` or `NarakaBladepoint_Data` | Bounded search |

### Recognition rule

The path is considered a NARAKA install **only if** the scan finds `NarakaBladepoint.exe` (or `StartGame.exe`) **or** a `NarakaBladepoint_Data` folder. If neither is found, the scan stops with a warning and no file is touched.

### Audio location (important)

The game's audio does **not** live in the install folder. The scanner looks for `AudioPreference.json`:

1. Anywhere inside the bounded scan.
2. If not found there, it falls back to `%USERPROFILE%\AppData\LocalLow\24Entertainment\Naraka\AudioPreference.json`.

If it still cannot find it, the program warns you: the game usually creates it only after you start a match.

### boot.config

`boot.config` is detected **inside** `NarakaBladepoint_Data` and is edited as plain `key=value` text (it is **not** JSON). On Xbox / MSIX installs it is a hardlink of the package file, so the edit really applies.

### Launcher settings (informational only)

`setting.json` is detected if present but is **not** modified. It shows up in the file grid as "Launcher (read-only)".

### Warnings you may see (shown in the program's log, currently in Spanish)

- `La ruta no existe o está vacía.` → "The path does not exist or is empty."
- `No se encontró NarakaBladepoint.exe ni la carpeta NarakaBladepoint_Data.` → "NarakaBladepoint.exe and the NarakaBladepoint_Data folder were not found." (not recognized as a game install)
- `No se encontró QualitySettingsData.txt dentro de NarakaBladepoint_Data.` → "QualitySettingsData.txt was not found inside NarakaBladepoint_Data." (graphics file missing)
- `No se encontró AudioPreference.json (audio). Inicia el juego una vez para que lo genere.` → "AudioPreference.json was not found (audio). Start the game once so it generates it." (audio file missing)
- `No se encontró boot.config dentro de NarakaBladepoint_Data.` → "boot.config was not found inside NarakaBladepoint_Data." (engine file missing)

---

## Files the scan can find

| Role (shown in UI) | File | Where it lives | Modified by optimizer? |
|---|---|---|---|
| Graphics | `QualitySettingsData.txt` (or `.json` in some versions) | Inside `NarakaBladepoint_Data` | Yes |
| Audio | `AudioPreference.json` | `%USERPROFILE%\AppData\LocalLow\24Entertainment\Naraka\` | Yes |
| Engine (`boot.config`) | `boot.config` | Inside `NarakaBladepoint_Data` | Yes (4 keys only) |
| Launcher (read-only) | `setting.json` | Anywhere in the bounded scan | No |

For every found file the UI shows its **role**, **full path**, **size in KB** and **last modification date**.

---

## Changes the program can make

| Option (UI title) | File | Key(s) | Value |
|---|---|---|---|
| Eliminar sombras | `QualitySettingsData.txt` | `l22GraphicQualityLevel.m_shadowQualityLevel` | `0` |
| Eliminar sombras | `QualitySettingsData.txt` | `l22SystemQualitySetting.raytracingShadow` | `false` |
| Reducir calidad de mallas | `QualitySettingsData.txt` | `m_modelQualityLevel`, `m_tessellationQualityLevel` | `0` |
| Reducir AO, nubes y reflexiones | `QualitySettingsData.txt` | `m_aoLevel`, `m_cloudQualityLevel`, `m_SSRLevel` | `0` |
| Reducir efectos, luz y postproceso | `QualitySettingsData.txt` | `m_visualEffectsQualityLevel`, `m_volumetricLightLevel`, `m_PostProcessingLevel`, `m_LightingQualityLevel` | `0` |
| Resolución de personajes y skins | `QualitySettingsData.txt` | `m_textureQualityLevel` | `0`–`3` (selectable) |
| Hilos del motor (boot.config) | `boot.config` | `customized-thread-max` | 2 / 4 / 6 / 8 (original) |
| Recolección de basura (boot.config) | `boot.config` | `gc-max-time-slice` | 1 / 2 / 3 (original) / 5 ms |
| Trabajos gráficos multi-hilo (boot.config) | `boot.config` | `gfx-enable-gfx-jobs`, `gfx-enable-native-gfx-jobs` | original / standard only / disabled |
| Bajar calidad del sonido | `AudioPreference.json` | every `rtpcValue` | scaled to 75 / 50 / 25 % |
| Desactivar sonido espacial integrado | `AudioPreference.json` | `panningRule` | `0` (stereo, no binaural) |

Two discarded options (`m_shadowQualityLevel = -1` and custom resolution) were removed from the catalog: the game does not respect them and resets their base values.

**Post-update note (Dec 2026):** the game now exposes cloud and environment quality in the menu, but after updates it may force `m_modelQualityLevel` and `m_tessellationQualityLevel` back to `1`. The "Reducir calidad de mallas" option exists specifically to force them back to `0`. A new "Reducir efectos, luz y postproceso" option also covers `m_visualEffectsQualityLevel`, `m_volumetricLightLevel`, `m_PostProcessingLevel` and `m_LightingQualityLevel`.

---

## What is never modified

### Protected keys (the editor throws if anyone tries to write them)

`characterAdditionalPhysics1`, `frameRateLimit`, `reflexMode`, `antiLag2Enabled`, `vSyncCount`, `renderScale`, `serverId`, `login_md5`.

### boot.config restriction

`boot.config` is undocumented by Unity. For safety the editor **only allows four keys that already exist in the file**:

`customized-thread-max`, `gc-max-time-slice`, `gfx-enable-gfx-jobs`, `gfx-enable-native-gfx-jobs`.

It rejects new keys and refuses to edit any key that appears more than once. Every other flag in the game (`enableconcurrentio`, `FileCacherPrefetch`, DLSS/XeSS, etc.) is left untouched.

### Other untouched items

- Physics of characters.
- Upscalers and frame generation.
- Reflex / Anti-Lag.
- VSync.
- FPS limit.
- Render scale.
- Network parameters.
- `setting.json` (launcher).
- All binaries and asset bundles.

---

## What the scan did NOT find (and cannot change)

These are the findings of a full scan of the installation (20,885 files, ~103 GB). They explain **why** certain options are not offered.

- **Shadows:** `m_shadowQualityLevel` is a 5-level enum (0–4) and is already at `0`. `-1` was tested and the game does not disable shadows, so that option was removed. Environment shadows are generated by `*_shadowonly` meshes, dedicated URP passes (`LX22MainLightShadowCasterPass`, `LX22AdditionalLightsShadowCasterPass`, `ScreenSpaceShadowResolvePass`) and packed PVS data (`*_spvd.bytes`). There is no configuration switch; patching binaries or bundles is out of scope (anti-cheat, ban risk, competitive advantage).
- **Texture streaming:** no memory budget, mip bias or `streamingMipmaps` key exists in `QualitySettingsData.txt`, `boot.config`, the registry, `UnityPlayer.dll`, `GameAssembly.dll` or the IL2CPP metadata. The only real levers are `m_textureQualityLevel` (already `0`) and lowering render resolution. `boot.config` already has `enableconcurrentio=1` and `FileCacherPrefetch=1` enabled.
- **Render distance:** there is no independent key. The one that governs grass, debris and terrain spawning / culling is `m_modelQualityLevel` (`Modelling Accuracy`). The optimizer sets it to `0` (minimum). Recent game updates can reset it to `1`, so applying the "Reducir calidad de mallas" option after an update is useful.
- **Resolution:** `resolutionWidth` and `resolutionHeight` exist in the file, but the game ignores custom values below 1280×720 and resets its own. The option was removed from the optimizer.
- **boot.config duplicates:** the file ships several game experiments, including duplicated keys at the end (`enableSubProgramCodeOpt=0` then `=1`, `enableAsyncSDFFont=1` then `=0`). The optimizer does **not** interpret or "fix" those duplications; it only touches the four allowed keys, each of which appears once.

---

## How files are edited (text level)

- Edits are made **at text level** with regular expressions over the exact value, so the rest of the file (key order, format, numbers, comments, CRLF) stays intact.
- JSON files are validated as valid JSON **before and after** editing.
- For JSON keys (`SetInteger`, `SetBoolean`) the key must appear **exactly once**; otherwise the write is refused.
- For `ScaleNumbers` (audio RTPC curves) the key may appear many times and every occurrence is scaled.
- Writes are done **atomically**: content is written to a temporary file (`*.narakaopt.tmp`), copied over the original, then the temp file is deleted.
- `boot.config` is edited line by line as `key=value` text, not as JSON.

---

## Audio note

This version of the game uses **Wwise** and does **not** expose an editable sample rate in any file. Because of that, "lower sound quality" scales the **RTPC volume curves** instead of the sample rate. Be aware this also reduces directional cues (you may hear fewer positional hints).

Spatial audio is disabled by changing the Wwise/Unity panning rule from binaural to stereo (`panningRule = 0`); the game is not muted.

---

## Backups and restore

- Backups are stored in `%APPDATA%\NarakaOptimizer\Backups\<timestamp>\`.
- Each backup folder contains the copied files (named `01_…`, `02_…`, …) and a `backup.json` recording the original path of every file and the previous values.
- The index lives in `%APPDATA%\NarakaOptimizer\backups.json`.
- **Restore backup…** lists all backups (newest first) and restores the selected one; the game must be restarted afterwards.
- **Open backups** opens the backup folder in Explorer.

---

## Verification

Tests were run on **copies** of the real files of this installation (the real game files were not modified during testing). Covered:

- Xbox / MSIX detection.
- Location of graphics, audio and `boot.config`.
- Every catalog modification, including the `1 → 0` step of `m_aoLevel`, `m_cloudQualityLevel` and `m_SSRLevel`, and all four `boot.config` keys.
- JSON validity.
- Immutability of competitive keys and of the rest of `boot.config`.
- CRLF preservation.
- Blocking of protected-key writes and of disallowed keys.
- Form creation (10 options).
- Full backup → restore cycle.

All passed.

---

## Troubleshooting

| Symptom | What to do |
|---|---|
| "No se reconoce esta ruta…" / not recognized | Make sure you selected the game's **root** folder (the one containing `NarakaBladepoint.exe` or `NarakaBladepoint_Data`), not a sub-folder. |
| Audio file not found | Start the game and play one match so it generates `AudioPreference.json`, then scan again. |
| `boot.config` not found | Check that `NarakaBladepoint_Data` is present and readable. |
| Changes do not take effect | Restart the game. Some settings are read at startup. |
| Want to undo | Use **Restore backup…** and pick the timestamp created just before applying. |
| Build fails with `MSB3026` | Close the optimizer window first; the warning is harmless and the DLL still updates. |

---

## Key terms (for non-experts)

- **Root / install folder:** the top folder of the game installation.
- **Layout:** which store/platform the game came from (Steam, Epic, Xbox/MSIX, or custom).
- **Scan:** the bounded search the program does to find config files.
- **QualitySettingsData.txt:** the game's main graphics-quality config file (key = value pairs).
- **boot.config:** Unity engine config file (plain `key=value`, not JSON).
- **AudioPreference.json:** the game's audio config (Wwise), stored in your Windows user profile, not in the install folder.
- **RTPC:** Wwise "Real-Time Parameter Control" curves used here as volume curves.
- **Protected key:** a setting the optimizer is hard-coded never to write.
- **Backup:** a timestamped copy of the original files, used to restore.