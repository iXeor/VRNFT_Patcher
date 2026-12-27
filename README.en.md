# VRNFT_Patcher
Drag-and-drop native Face Tracking patcher for VRChat avatars

[日本語](README.md) | [中文](README.zh.md) | **English**

![VRNFT_Patcher — 42 expression previews for each supported avatar](Preview.jpg)

## Overview

VRNFT_Patcher is a Unity Editor tool that adds VRChat SDK native Face Tracking mappings to supported avatars. Drag a Prefab asset or a Hierarchy scene instance into the window and click **Patch**. The adapter is chosen automatically from the avatar.

- **102 / 102** FaceTrackingKeys mapped to real Body Blendshapes for every supported model
- Per-model JSON Profiles and extensible adapters
- Prefab asset input: the original file is untouched; a `_NativeFT` copy is generated
- Scene instance input: replaced in place, preserving added components, children and transforms

## Supported avatars

| Model | Target prefabs | Count | Mapping |
|---|---|---:|---:|
| [Eku](https://booth.pm/ja/items/7328764) | `Eku.prefab`, `Eku_Another.prefab` | 2 | 102 / 102 |
| [Caprilina](https://booth.pm/ja/items/7916420) | `Caprilina.prefab`, `Caprilina_kaihen.prefab`, `Caprilina_Hoshiori_Yukata.prefab` | 3 | 102 / 102 |
| [Aika](https://booth.pm/ja/items/8740160) | `CH_035_aika_pb.prefab`, `CH_035_aika_pb_sewed.prefab` | 2 | 102 / 102 |
| [NanaseNoir Gen3](https://booth.pm/ja/items/5827815) | `ch05_NanaseNoir_gen3_{2p,3p,4p,5p,6p,7p,8p,normal}.prefab` | 8 | 102 / 102 |
| [Yumeka](https://booth.pm/ja/items/8672657) | `Yumeka_v1.0.prefab` | 1 | 102 / 102 |
| [Komane](https://booth.pm/ja/items/8503652) | `Komane.prefab`, `Komane_Sotai.prefab`, `Colors/Komane_2P.prefab`, `Colors/Komane_3P.prefab`, `Colors/Komane_4P.prefab` | 5 | 102 / 102 |
| [Kirisame](https://booth.pm/ja/items/8596249) | `Kirisame.prefab`, `Kirisame_AnotherColor.prefab`, `Kirisame_Body.prefab`, `Kirisame_Body_AnotherColor.prefab` | 4 | 102 / 102 |
| [Peko](https://studioselyn.booth.pm/items/9445433) | `Peko.prefab`, `Peko_Kisekae.prefab` | 2 | 102 / 102 |
| [Sapphy V2](https://booth.pm/ja/items/3939858) | `SapphyParts Variant.prefab`, `SapphySotai Variant.prefab`, `OldPrefab/SapphyParts.prefab`, `OldPrefab/SapphySotai.prefab` | 4 | 102 / 102 |
| [Repi](https://booth.pm/ja/items/9016663) | `Repi__Default.prefab`, `Repi__Default_kisekae.prefab`, `Repi_Another.prefab`, `Repi_Another_kisekae.prefab` | 4 | 102 / 102 |
| [Nokua](https://rio3d.booth.pm/items/9121634) (legacy dedicated adapter) | `Nokua.prefab`, `Nokua_petit.prefab` | 2 | legacy: 72/102 + 15/15 visemes |

The 35 generic-Profile prefabs were patched and verified for 102 keys; the 2 Nokua prefabs were verified through the old dedicated flow. Some keys have no dedicated anatomical shape on the source mesh; those are low-confidence approximations using existing shapes (see the model reports).

The legacy NokuaNativeFT flow is integrated as a **dedicated Nokua adapter** under `Editor/Characters/Nokua/`. Dropping original Nokua prefabs auto-selects the dedicated adapter (no manual adapter switch) and runs the original 928-shape generated mesh, FX/menu and two-scene update pipeline instead of a generic Profile. The archive remains at [legacy/NokuaNativeFT](legacy/NokuaNativeFT/README.en.md).

## Requirements

- Unity 2022.3 LTS (verified: 2022.3.22f1)
- VRChat SDK – Avatars 3.10.6 or later
- Original avatar assets and their licenses (not included in this repository)
- VRChat PC
- Verified on Windows Editor; the legacy Nokua build was also verified on Quest 3 + Paper_Tracker. New models have Unity batch and vertex-geometry verification.

## Install and basic operation

1. Download `VRNFT_Patcher-vX.Y.Z.unitypackage` from Releases and import it via `Assets > Import Package > Custom Package...`.
2. Open `39milli > VRNFT_Patcher > Patch Avatar...`.
3. Drag a **Prefab asset** from the Project window or an **avatar instance from the Hierarchy** into `Avatar (Prefab or Scene Object)`.
4. Click **Patch**. The adapter is selected automatically from the dropped avatar (Nokua uses its dedicated flow; the others use generic Profiles).
5. Output goes to `Assets/39milli/VRNFT_Patcher/Patched/`: `_NativeFT.prefab`, `_NativeFT_Mesh.asset`, `_NativeFT_Report.txt`.

- **Prefab asset input**: the original prefab is not modified; use the generated `_NativeFT` prefab.
- **Scene instance input**: a snapshot is taken, a patched prefab is created, then the original scene instance is replaced in place preserving parent, sibling order, local transform, active state, components and children. Remember to save the scene.

## Profile Generator

Open `39milli > VRNFT_Patcher > Profile Generator...` to author JSON Profiles:

- The language bar at the top switches between 中文 / 日本語 / English; both Editor windows share and remember the choice
- Drag an Avatar prefab asset or a Hierarchy scene object into the window
- Choose the native Body Mesh blend shape for each of the 102 Face Tracking reference keys
- Set the 0–100% scale per key (stored in `amplitude`, directly supported by the Patcher)
- Switch between 42 reference expressions on the right for live preview
- Click “导入既有 Profile JSON…” or drop a JSON TextAsset to load an existing profile’s `mappings` / `amplitude` / id / match / recipes; missing shapes are flagged for correction
- Each row’s Combine button edits a multi-shape recipe with independent shape popups and weight fields per term, add/remove controls; saving makes Patch generate `NativeFT_Composite_<Key>`, reflected live in preview
- Saving writes `Assets/39milli/VRNFT_Patcher/Profiles/<id>.json`, which the Patcher picks up directly
- The preview uses a temporary Preview Scene clone and never modifies the original avatar

## Face Tracking menu

Every avatar patched through a generic Profile now receives the same four **Face Tracking** submenu controls as the old Nokua build:

| Item | Parameter | Default |
|---|---|---:|
| Face Tracking | `VRNFT_Enable` | ON |
| Eye Tracking | `VRNFT_EyeEnable` | ON |
| Mouth Tracking | `VRNFT_MouthEnable` | ON |
| Facial Expression Disabled | `VRNFT_FacialExpressionsDisabled` | ON |

All four are Bool parameters that are saved and synced. The Eye/Mouth/Master switches drive generated FX layers that gate the weights of the `NativeFT_Eye_R`, `NativeFT_Eye_L`, and `NativeFT_Mouth` mapping sets. The original FX controller, menu and parameters are copied before modification. Menu icons are loaded from each model's dedicated `Editor/Characters/<Model>/Icons/` directory according to the Profile `iconSet` (variants such as Caprilina Hoshiori Yukata reuse the base model's icons).
**Expression priority**: the generated `VRNFT Face Tracking Priority` layer is placed after the original FX gesture/expression layers and before the Eye/Mouth switch layers. While `VRNFT_FacialExpressionsDisabled` is ON (the default), its Reset animation returns the gesture/expression-driven Blendshape curves to their default weights, so native Face Tracking wins over gesture expressions and those gesture expressions are actually disabled. When OFF, gesture expressions pass through again. Any mapped shape also animated by gesture clips is copied to a `NativeFT_Tracking_*` shape for Face Tracking so the reset cannot cancel it. The AnyState transitions of gesture-expression layers such as Left Hand, Right Hand, FaceFix and Face Emote are also conditioned on `VRNFT_FacialExpressionsDisabled == false` with a blocked state added, so those gesture states cannot fire while it is ON.

The adapter is selected automatically from the dropped avatar. Dragging an original Nokua prefab silently uses the dedicated Nokua processing — no manual adapter switch is required. A JSON Profile is also included as `Profiles/Nokua.json` for the legacy 928-shape `Nokua_FT` output.

## Extending

- [docs/DEVELOPMENT.en.md](docs/DEVELOPMENT.en.md) — developer documentation (English)
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) / [docs/DEVELOPMENT.zh.md](docs/DEVELOPMENT.zh.md) — 日本語 / 中文
- [skills/avatar-adaptation/SKILL.md](skills/avatar-adaptation/SKILL.md) — avatar adaptation procedure for AI agents and developers (English)

Main extension points: `VRNFT_Patcher.IFaceTrackingAdapter`, `ISceneFaceTrackingAdapter`, `IFaceTrackingShapeProfile`, and `Profiles/*.json`.

## Credits and license

- **Code**: Copyright (c) 2026 39milli (iXeor) — [MIT License](LICENSE)
- **Avatar models**: models, textures, designs and images belong to their respective authors. This plugin does not include or redistribute model assets; follow each author's latest terms.
  - [Eku](https://booth.pm/ja/items/7328764) — sep-neko-ya — BOOTH
  - [Caprilina](https://booth.pm/ja/items/7916420) — Midoya — BOOTH
  - [Aika（㤅花）](https://booth.pm/ja/items/8740160) — yoyogi mori — BOOTH
  - [NanaseNoir Gen3（ナナセ・ノワール）](https://booth.pm/ja/items/5827815) — ステラー工房 — BOOTH
  - [Nokua (legacy)](https://rio3d.booth.pm/items/9121634) — **rio** — BOOTH
  - [Yumeka（ゆめか）](https://booth.pm/ja/items/8672657) — **Arka_X** — BOOTH
  - [Komane](https://booth.pm/ja/items/8503652) — **VRC合法チート研究会** — BOOTH
  - [Sapphy V2](https://booth.pm/ja/items/3939858) — **仮想VoidCat** — BOOTH
  - [Repi](https://booth.pm/ja/items/9016663) — **治癒** — BOOTH
  - [Kirisame（キリサメ）](https://booth.pm/ja/items/8596249) — **Xelevia Industry** — BOOTH
  - [Peko](https://studioselyn.booth.pm/items/9445433) — **StudioSelyn** — BOOTH

## Known limitations

- In addition to a direct single-Blendshape mapping, each key can use the Profile Generator’s Combine button with an expression such as `shapeA*0.6+shapeB*0.4` to define a weighted multi-shape or generated custom shape. Patch creates `NativeFT_Composite_<Key>`; `amplitude` scales the whole combination.
- Keys without dedicated source shapes (nostrils, cheek suck, lateral/forward-back jaw, tongue twist, throat/neck, etc.) are low-confidence approximations.
- Verification covers Unity batch, writing 102 Descriptor keys, actual Blendshape names and vertex-delta checks. Visual validation of every expression in the VRChat client is still required.
- Nokua tongue tracking keys (TongueOut / Up / Down / Left / Right / Roll) are intentionally unmapped and drive no shapes; the original full tongue-out presets looked unnatural.
