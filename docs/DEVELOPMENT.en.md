# VRNFT_Patcher Developer Documentation

This document is for maintainers and advanced users. Language versions match the README: [日本語](DEVELOPMENT.md) / [中文](DEVELOPMENT.zh.md) / **English**.

## 1. Repository layout

```text
Editor/NativeFaceTrackingPlugin.cs  Editor UI, interfaces, registry, Profile loader, patch implementation
Editor/TrackingToggleBuilder.cs     shared 4-switch menu/parameter/FX layer builder
Editor/Characters/Nokua/            dedicated Nokua adapter + legacy NokuaNativeFT installer
Editor/Common/Icons/                fallback switch-menu icons
Editor/Characters/<Model>/Icons/     per-character switch-menu icons
Profiles/<Model>.json                model profiles (102 FaceTrackingKey -> Body Blendshape)
Preview.jpg                          README expression preview
tools/build_unitypackage.py          builds .unitypackage without launching Unity
tools/TextureImporter.template.txt   template for generated texture .meta files
docs/                                trilingual developer docs
skills/avatar-adaptation/            avatar-adaptation skill
legacy/NokuaNativeFT/                archived old Nokua-only installer (not in new package)
```

`.github/workflows/release.yml` runs on `v*` tags or a manual version input: it calls `tools/build_unitypackage.py`, creates `VRNFT_Patcher-v<version>.unitypackage` plus `SHA256SUMS.txt`, and publishes a GitHub Release.

## 2. Core types (namespace `VRNFT_Patcher`)

- `IFaceTrackingAdapter`: `Id`, `DisplayName`, `CanPatch(GameObject)`, `Patch(GameObject)`. Implementations with a parameterless constructor are discovered by `TypeCache` and selected by `FaceTrackingAdapters.Resolve` (the window has no manual adapter dropdown).
- `ISceneFaceTrackingAdapter : IFaceTrackingAdapter`: adds `PatchScene(GameObject sceneInstance)` for Hierarchy instances.
- `IFaceTrackingShapeProfile`: `Id`, `CanHandle(prefabName, shapeNames)`, `Choose(faceTrackingKey, shapeNames)`.
- `JsonFileShapeProfile`: data-driven Profile loaded from `Assets/39milli/VRNFT_Patcher/Profiles/*.json`.
- `NameHeuristicProfile`: name-based fallback.
- `GenericFaceTrackingAdapter`: default adapter implementing `IFaceTrackingAdapter` and `ISceneFaceTrackingAdapter`; writes three mapping sets and calls `TrackingToggleBuilder`.
- `TrackingToggleBuilder`: generic FX/menu/parameter toggle builder (4 switches + three split mapping sets). `iconSet` selects `Editor/Characters/<set>/Icons/`, falling back to `Editor/Common/Icons/` when absent. It also calls `EnableGesturePriority`: appends the `VRNFT Face Tracking Priority` layer after original FX layers and before the switch layers. Its neutral clip resets original gesture-driven Blendshape curves to defaults while `VRNFT_FacialExpressionsDisabled` is true; shapes also mapped for Face Tracking are copied to `NativeFT_Tracking_*` names so they are not cancelled. It also conditions the AnyState transitions of Left Hand, Right Hand, FaceFix and Face Emote layers on the same flag and adds a blocked idle state. Optional JSON `recipes` map key expressions such as `"TongueOut": "shapeA*0.6+shapeB*0.4"` to a generated `NativeFT_Composite_<Key>` blend shape (weighted vertex-delta sum, 100% frame); this supports per-model composite shapes without changing source assets.
- `FaceTrackingAdapters.Resolve(GameObject)`: automatically routes a dropped target — dedicated adapters first, generic adapter otherwise. The UI has no Adapter dropdown.
- `VRNFT_PatcherWindow`: EditorWindow with menu `39milli/VRNFT_Patcher/Patch Avatar...`.

### Profile resolution order

1. Code implementations of `IFaceTrackingShapeProfile` (`TypeCache`).
2. `Profiles/*.json`: any `match` substring against the prefab/instance name (case-insensitive).
3. If the name does not match (e.g. a renamed scene avatar), score by Body shape vocabulary: count how many Profile target names occur in `shapeNames`; use the highest score if at least 5 hits.
4. Otherwise fall back to `NameHeuristicProfile`; unmatched keys use the zero-delta `NativeFT_NoOp` shape.

## 3. Patch pipeline

> **Nokua dedicated adapter**: `Editor/Characters/Nokua/NokuaAdapter.cs` implements `IFaceTrackingAdapter` and `ISceneFaceTrackingAdapter`. Dropping an original Nokua prefab automatically resolves to this adapter (no manual adapter selection) and calls `NokuaLegacyInstaller.cs` (the old NokuaNativeFT logic): 928-shape generated mesh, FX/menu/parameters, `Generated/Nokua_FT.prefab` and `Nokua_Petit_FT.prefab`, and updates `Nokua_normal.unity` / `Nokua_Petit.unity`. It is not a generic JSON Profile. `Profiles/Nokua.json` is a 102-key JSON Profile for the legacy 928-shape generated `Nokua_FT` output only.

### Project Prefab asset input

`GenericFaceTrackingAdapter.Patch(prefab)`:

1. Reads `.prefab` path from `AssetDatabase.GetAssetPath(prefab)`.
2. Loads prefab contents via `PrefabUtility.LoadPrefabContents`; locates the `VRCAvatarDescriptor` and the `SkinnedMeshRenderer` with the most blendshapes (usually `Body`).
3. Instantiates the base Mesh, appends a zero-delta `NativeFT_NoOp`, and saves `Patched/<name>_NativeFT_Mesh.asset`.
4. Writes the Descriptor:
   - `enableFaceTracking = true`
   - `useAllTrackingKeys = true`
   - `enableEyeLook = true`
   - `customEyeLookSettings.eyeGazeMode = FaceTracking`
   - `customEyeLookSettings.eyelidType = FaceTracking`
   - `faceTrackingMeshes = [Body]`
   - `faceTrackingBlendshapesSetList` has three sets with weight 1: `NativeFT_Eye_R` (right-eye keys), `NativeFT_Eye_L` (left-eye keys), `NativeFT_Mouth` (remaining keys); each contains only its own keys and all multipliers are 1.
   - `TrackingToggleBuilder.Install` (called before saving) copies the FX controller, Expressions Menu and Expression Parameters into `Patched/<name>_*.asset`; adds Bool parameters `VRNFT_Enable`, `VRNFT_EyeEnable`, `VRNFT_MouthEnable`, `VRNFT_FacialExpressionsDisabled` (default true, saved/synced); adds the four-toggle `Face Tracking` submenu (wrapper `Avatar Menus` root if the original root has 8 controls); and adds FX layers `VRNFT Eye Tracking Switch`, `VRNFT Mouth Tracking Switch`, `VRNFT Face Tracking Switch` that set mapping-set weights through `VRCAnimatorFaceTrackingBlendshapesSet`.
   - JSON Profile `Profiles/Nokua.json` is kept for legacy generated `Nokua_FT` prefabs; original Nokua prefabs go through the dedicated adapter above.
5. Saves `Patched/<name>_NativeFT.prefab` and `<name>_NativeFT_Report.txt`; the source prefab is untouched.

### Scene instance input

`GenericFaceTrackingAdapter.PatchScene(sceneInstance)`:

1. Records name, parent, sibling index, localPosition/localRotation/localScale, activeSelf.
2. `PrefabUtility.SaveAsPrefabAsset(sceneInstance, Patched/<name>_VRNFT_SceneSnapshot.prefab)` snapshots the current instance, including added components, children and overrides.
3. Runs `PatchCore(snapshot, safe)` to produce `<name>_NativeFT.prefab`.
4. Instantiates the new prefab with `PrefabUtility.InstantiatePrefab` and restores parent/sibling/transform/name/active state.
5. `Undo.DestroyObjectImmediate(sceneInstance)` removes the old instance, marks the scene dirty and selects the new instance.
6. Deletes the temporary snapshot and returns `PatchResult.SceneInstance`.

> Note: components/children added to a scene instance are baked into the new `_NativeFT` Prefab. Undo is available before saving the scene; remind users to save the scene.

## 4. Profile JSON contract

```json
{
  "id": "eku",
  "displayName": "Eku",
  "match": ["Eku", "Eku_Another"],
  "mappings": { "EyeClosedRight": "eye_wink_1_R", "EyeClosedLeft": "eye_wink_1_L" }
}
```

- Mapping keys are enum names of `VRCAvatarDescriptor.FaceTrackingKey` (integer values 0-101). There must be exactly 102; `Max` (102) is a sentinel and is excluded.
- Each `mappings` value is **one** exact, case-sensitive Blendshape name present on the Body Mesh, or `null` (heuristic/NoOp fallback).
- Weighted multi-shape combinations use `"recipes": { "JawOpen": "mouth_a_big_1*0.6+mouth_a_1*0.4" }`. The Patch generates a dedicated `NativeFT_Composite_<Key>` shape; `amplitude` scales the entire combination.
- In the Profile Generator, the Combine button opens each term as an independent shape popup plus weight field; terms can be added or removed and the live preview updates immediately.

## Profile Generator

Open `39milli > VRNFT_Patcher > Profile Generator...` and drag in an Avatar (Prefab asset or scene object). For each of the 102 Face Tracking keys, choose a native Body blend shape and set its 0–100% `amplitude`; the right panel previews 42 reference expressions live.

The Combine button on each row edits a weighted `shapeA*0.6+shapeB*0.4` expression in `recipes`. Expressions are validated before saving; the Patch then generates a dedicated `NativeFT_Composite_<Key>` shape. Profiles save to `Assets/39milli/VRNFT_Patcher/Profiles/<id>.json` and are loaded directly by the Patcher. Existing JSON import (file picker or TextAsset drag) and Chinese / Japanese / English UI are also supported.

## 5. Adding or refining avatar profiles

1. Ensure the target project uses VRChat SDK – Avatars 3.10.6+ and the prefab has a `VRCAvatarDescriptor`.
2. Enumerate all 102 canonical keys (`Enum.GetValues(typeof(VRCAvatarDescriptor.FaceTrackingKey))`, excluding `Max`).
3. Dump the complete Body blendshape name list; verify all prefab variants share the same name table.
4. Measure per-shape vertex deltas in Unity batch (root-space millimetres) to confirm direction, side, and whether eyelids/mouth move together.
5. Choose source shapes key by key: one real target, correct semantics; avoid e.g. closing eyes for a blink.
6. Write `Profiles/<Model>.json`; validate 102 keys and shape existence (skill workflow or your own script), then re-patch.
7. Record confidence and residual approximations; consider weighted combinations when needed.

## 6. Current support and verification

| Model | Prefabs | Mapping | Residual low-confidence (refinement report) |
|---|---:|---:|---:|
| [Eku](https://booth.pm/ja/items/7328764) | 2 | 102 / 102 | 49 |
| [Caprilina](https://booth.pm/ja/items/7916420) (incl. Hoshiori Yukata DLC) | 3 | 102 / 102 | 55 |
| [Aika](https://booth.pm/ja/items/8740160) | 2 | 102 / 102 | 36 |
| [NanaseNoir Gen3](https://booth.pm/ja/items/5827815) | 8 | 102 / 102 | 25 |
| [Yumeka](https://booth.pm/ja/items/8672657) | 1 | 102 / 102 | — |
| [Komane](https://booth.pm/ja/items/8503652) | 5 | 102 / 102 | — |
| Kirisame | 4 | 102 / 102 | — |
| Peko | 2 | 102 / 102 | — |
| [Sapphy V2](https://booth.pm/ja/items/3939858) | 4 | 102 / 102 | — |
| [Repi](https://booth.pm/ja/items/9016663) | 4 | 102 / 102 | — |
| [Nokua](https://rio3d.booth.pm/items/9121634) (legacy dedicated adapter) | 2 | legacy 72/102 + 15/15 visemes | — |

Verified with Unity 2022.3.22f1 batch compilation and patch runs: each output Descriptor has 102 non-empty name entries pointing to real Body Blendshapes, `direct=102 noop=0`. Geometry evidence and raw reports are in the maintainer workspace under `E:\VRChat\vrnft_profiles\`.

## 7. Build and release

```powershell
python tools/build_unitypackage.py --output dist/VRNFT_Patcher-v1.0.0.unitypackage
```

- Standard library only; no Unity/License required.
- Repository root maps to `Assets/39milli/VRNFT_Patcher/` in the package; `.meta` files are generated deterministically and not tracked.
- `legacy/`, `skills/`, `docs/`, `.github/`, `tools/` are excluded; `LICENSE`/`VERSION` are included as `LICENSE.md`/`VERSION.txt`.
- Pushing a tag such as `v1.0.0` publishes a Release with `.unitypackage` and `SHA256SUMS.txt`.

## 8. Known limitations

- Each key supports a single Blendshape or weighted multi-shape / generated shapes via `recipes`; keys without dedicated anatomy are still approximations.
- Keys with no corresponding anatomy on the model are approximations (nostrils, cheek suck, lateral/forward-back jaw, tongue twist, throat/neck, etc.).
- Visual acceptance of every expression inside the VRChat client has not been done for every model; combine geometry and in-client checks.
