# Nokua Native FT
Native Face Tracking and Eye Tracking for Nokua (regular / petit)

[日本語](README.md) | [中文](README.zh.md) | **English**

![Nokua Native FT — expression preview (42 examples)](Preview.jpg)

---

## Overview

Nokua Native FT provides a native VRChat SDK Face Tracking and Eye Tracking setup for Nokua (regular and petit). The original Nokua prefab, FBX, FX, menus, and parameters are never edited. The installer generates two prefab variants, a shared Body mesh, an FX controller, expression parameters, an English Face Tracking menu, and updated scene references.

- **77 / 102** Unified Expressions face and eye key mappings, **15 / 15** visemes
- **928** Blendshapes (853 original + 75 generated)
- 72 keys use shapes named after their FaceTrackingKey; `JawOpen`, `MouthUpperRight/Left` and `MouthCornerPullRight/Left` use dedicated `NokuaFT_Tracking_*` shapes
- All mapping multipliers are 1; amplitude limits are baked into the shape data

## Requirements and basic operation

### Requirements

- Unity 2022.3 LTS (verified: 2022.3.22f1)
- VRChat SDK – Avatars 3.10.6 or later
- Nokua by rio (regular or petit); the original `Assets/Nokua` assets must already be in the project
- VRChat PC, and a face/eye tracking input supporting Unified Expressions; a microphone is needed for audio LipSync
- Verified in the Unity Editor on Windows and on Quest 3 with Paper_Tracker

### Basic operation

1. Download `NokuaNativeFT-vX.Y.Z.unitypackage` from Releases and import it with `Assets > Import Package > Custom Package...`.
2. Run `Tools > Nokua Native FT > Rebuild and Apply (Petit + Normal)` to generate the assets under `Generated/`, the prefab variants, and the scene references.
3. Open `Assets/Nokua_Petit.unity` (using `Nokua_petit_FT`) or `Assets/Nokua_normal.unity` (using `Nokua_FT`).
4. In VRC Avatar Descriptor, Face Tracking, Eye Look, and Use All Tracking Keys are enabled; LipSync is **Viseme BlendShape Face Tracking**, and Eye Gaze Mode and Eyelid Type are **FaceTracking** (preconfigured).
5. Build & Upload as usual.

`Tools → Nokua Native FT`:

- **Rebuild and Apply (Petit + Normal)** — regenerate all outputs from the original prefab and update the scenes
- **Verify Installed Variants** — validate both installed variants
- **Select Petit Variant** — select `Nokua_Petit_FT` in the Project window

## Face Tracking menu

Menu titles and controls are in English. The root menu's `Particle` item moves to `Cloth → StyleChange`, and the eighth item becomes the `Face Tracking` submenu. All other existing menus keep their original language.

| Item | Parameter | Default | Function |
|---|---|---:|---|
| Face Tracking | `NokuaFT_Enable` | ON | Master face tracking switch |
| Eye Tracking | `NokuaFT_EyeEnable` | ON | Independent eye and blink tracking switch |
| Mouth Tracking | `NokuaFT_MouthEnable` | ON | Independent mouth tracking switch |
| Facial Expression Disabled | `FacialExpressionsDisabled` | ON | Gives face tracking priority over gesture expressions |

All four are Bool parameters, 1 bit, saved and synced.

## Expressions and tracking

- **MouthCornerPullRight/Left**: uses the mouth of Nokua's `smile.anim` (`mouth_open_tooth_5` + `mouth_up`), split between the two sides; both sides together reproduce the original smile animation values.
- **CheekSquintRight/Left**: also blends `eye_close_smile_1` and `face_eye_/_\` for original-style smiling eyes.
- **MouthUpperUpRight/Left**: raises the upper lip only, with no extra tooth shapes.
- **MouthLowerDownRight/Left**: disabled to prevent the whole mouth from moving downward.
- **JawBackward**: inverse `face_jaw_front` motion. **MouthLowerRight/Left** use `mouth_right` / `mouth_left`; **MouthDimpleRight/Left** use side-masked `mouth_edge_up` + `mouth_wide`.
- **EyeWide**: `eye_surprised_R/L` 100% plus `eye_small` 60% (side-masked to right/left eye). The eyes open wide while the pupil and iris shrink to about 60% of the regular wide-eye reference.
- **EyeLook**: up/down 42%, inward/outward 50%. Eye Gaze Mode is FaceTracking; gaze is shape-driven and the eye bones do not rotate.
- **Tongue (TongueOut / Up / Down / Left / Right / Roll)**: uses complete `tongue_pero_*` poses at 100%; no detached tongue fragments are left on the face.

Unmapped keys: `NasalDilation/Constrict`, `JawClench`, `JawMandibleRaise`, `MouthClosed`, `MouthLowerDownRight/Left`, `LipSuckCorner`, `MouthUpperDeepen`, `MouthCornerSlant`, `TongueBendDown/CurlUp/Squish/Flat/Twist`, `SoftPalateClose`, `ThroatSwallow`, `NeckFlex`.

## Priority and switches

The tail of the FX controller contains:

```text
18 NokuaFT Face Tracking Priority
19 NokuaFT Eye Tracking Switch
20 NokuaFT Mouth Tracking Switch
21 NokuaFT Face Tracking Switch
```

- While `FacialExpressionsDisabled` is ON, the Priority layer plays a reset animation covering 621 facial curves and writes Eye_R / Eye_L / Mouth set weights to 1. Gesture facial states in Left Hand / Right Hand / FaceFix Control are blocked by AnyState conditions.
- When OFF, the original `FaceFix Control > Right Hand > Left Hand` gesture-expression priority returns.
- Every switch's ON state writes its Set weights to 1 again, so toggling OFF and back ON restores face tracking immediately without reopening the Expressions menu.
- Eye Tracking OFF zeroes Eye_R / Eye_L; Mouth Tracking OFF zeroes Mouth; Face Tracking OFF zeroes all three sets. `NokuFT_Viseme` is not changed by these menu switches.

## MMD environment

When VRChat's built-in parameters are `InStation = true` and `Seated = false`, face, eye, and mouth tracking are automatically turned off. The Priority layer enters `MMD InStation Pass` and applies neither a reset animation nor set weights. After leaving the station or sitting normally (`Seated = true`), the ON, OFF, or original gesture state is restored from the current menu settings.

## Files

| Content | Path |
|---|---|
| Petit / regular variants | Generated by `Rebuild and Apply` as `Assets/NokuaNativeFT/Nokua_Petit_FT.prefab` and `Nokua_FT.prefab` (not included in the package) |
| Assets generated at install time | `Rebuild and Apply` creates the Body mesh, FX controller, expression parameters, menus, reset animation, and verification report under `Generated/` |
| Menu icons (shipped) | [Icons](Icons) |
| Installer source | [Editor/NokuaNativeTrackingInstaller.cs](Editor/NokuaNativeTrackingInstaller.cs) |
| Expression preview | [Preview.jpg](Preview.jpg) |

## Character credit and usage license

- **Nokua (regular / petit)** — created by **rio** — BOOTH: <https://rio3d.booth.pm/items/9121634>
- **Nokua Native FT code** is licensed under the MIT License (see `LICENSE` in the repository); the character rights are separate.
- The Nokua model, textures, character design, and images belong to their creator, rio. This project is an independent tracking setup utility and grants no license to use or redistribute the character.
- Using, modifying, redistributing, commercially using, or reusing images of the avatar must follow the creator's latest terms published on BOOTH and with the product. Preview images in this README were rendered for this project and remain subject to the creator's terms.
- Nokua itself is not included with this tool; obtain it through the official distribution.

## Compatibility and notes

- Original Nokua assets are not edited. To revert, place the original prefab in the scene again.
- External Unified Expressions input can use the descriptor's 77-key mapping directly. External tools that only auto-detect canonically named shapes may not find the five `NokuaFT_Tracking_*` shapes.
- Gaze is shape-driven; the eye bones do not rotate. `NokuFT_Viseme` is the audio LipSync set.
- Verified with Unity 2022.3.22f1 / VRChat SDK Avatars 3.10.6 and on Quest 3 with Paper_Tracker.

---

[日本語](README.md) | [中文](README.zh.md) | English
