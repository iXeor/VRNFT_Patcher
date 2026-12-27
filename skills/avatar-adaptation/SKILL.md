---
name: avatar-adaptation
description: Add, audit, or refine a VRChat avatar model profile for VRNFT_Patcher. Use when a new avatar must get native Face Tracking, when a Profile has null/low-confidence keys, when validating a 102-key mapping, or when preparing a Model support PR/report. Covers Unity batch inspection, vertex-delta evidence, JSON Profile authoring, validation, patching, and confidence reporting.
---

# Avatar Adaptation — VRNFT_Patcher

Turn source avatar assets into a model Profile that maps all **102** `VRCAvatarDescriptor.FaceTrackingKey` values (integer 0–101) to real Body Mesh blend shapes. This skill is for maintaining the Profile data; it does not replace the human-owned Unity/avatar licenses.

## Non-negotiables

- Work **102 keys**: `VRCAvatarDescriptor.FaceTrackingKey` integer 0–101. `Max` (102) is a sentinel; never include it.
- One mapping target in this version: a single exact, case-sensitive Body Mesh blend-shape name, or `null` only as a deliberate fallback.
- Never invent a shape name. Preserve weird names exactly (including trailing spaces, e.g. `MT_HEAD_MTH_bee `).
- Never mutate original prefabs, meshes, or licenses while analyzing. Work with `PrefabUtility.LoadPrefabContents` and temporary scripts that you delete afterwards.
- Do not claim visual success from name matching alone. Report whether evidence is geometric only or includes in-client visual checks.
- Class/method names must not contain `Dsh` (workspace convention); use `AvatarProfileProbe`, etc. for temporary scripts.

## Inputs to locate

- Profile: `Profiles/<Model>.json` and existing reports (`Model.report.txt`, `Model.refinement.md`, `Model.fill-notes.txt` if present).
- Source prefabs and all variants; verify they share the same Body shape-name list and ordering.
- Unity Editor (e.g. `C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe`), VRChat SDK Avatars **3.10.6+**.
- For batch runs use `Start-Process ... -PassThru` and `WaitForExit()`; PowerShell `&` may return before Unity finishes.

## Workflow

### 1. Inspect without changing assets

Write a temporary Editor script (Editor assembly, e.g. under `Assets/<Model>ProfileProbe/Editor/`) and call it via `-batchmode -projectPath <project> -executeMethod <Class>.Run -quit -logFile <log>`.
Dump:

- `Enum.GetNames(typeof(VRCAvatarDescriptor.FaceTrackingKey))` with integer order;
- all `SkinnedMeshRenderer` names/meshes; for Body: every `blendShapeName` in order, vertex count, frame count;
- descriptor flags/menus/layers and Body variant differences;
- optional: rest positions and `GetBlendShapeFrameVertices` deltas for all shapes.

### 2. Measure geometry before choosing a shape

Compare vertex movement in root/avatar space (millimetres). Confirm:

- side: `.L/.R` or `_L/_R` actually acts on avatar-left/right;
- direction: up/down, inward/outward, forward/back, jaw opening, lip closure;
- co-movement: eye closure vs brow/eyelid; tongue tip vs root; mouth corner vs whole-mouth sliders;
- magnitude: normalize against the target key's expected motion; reject cross-talk (e.g. eye_smile closing the upper lid when you need a squint).

Use ROI masks (upper/lower lip, brow thirds, eyelid band, tongue tip) instead of global mean alone.

### 3. Author or refine the JSON

Schema:

```json
{
  "id": "model_id",
  "displayName": "Model Name",
  "match": ["PrefabNameToken"],
  "mappings": { "EyeClosedRight": "real_shape_name", "EyeClosedLeft": "real_shape_name" }
}
```

- `id`, `displayName`, `match` + `mappings`; keys exactly the 102 canonical names.
- `match` is a case-insensitive prefab/instance-name substring token; when a scene avatar is renamed, the plugin also scores Profiles by shape-vocabulary hits (>= 5).
- `mappings` maps **one shape per key**. Weighted multi-shape combinations use a separate `recipes` map: `"recipes": { "JawOpen": "shapeA*0.6+shapeB*0.4" }`; Patch generates `NativeFT_Composite_<Key>` automatically. The Profile Generator’s Combine button edits these expressions; `amplitude` scales the whole recipe.
- For impossible anatomy (nostrils, true jaw lateral/clench, tongue twist, throat/neck etc.) choose the best harmless real shape, or leave `null` so the zero-delta NoOp is used; mark these keys low-confidence.
- For symmetric keys prefer side-correct shapes; when only bilateral shapes exist, state that in the report.

### 4. Refine low-confidence keys

Rank candidate shapes by region/direction/magnitude using vertex deltas. Replace `null`/loose choices when a better real shape is measured. Record before → after, evidence and rejected candidates. If a key still lacks anatomy, keep the best proxy and add it to the residual list. Typical confidence tiers: strong, approximate, loose, null/low.

### 5. Validate

Create `shape_names.txt` (one exact Body shape per line) and run:

```powershell
python skills/avatar-adaptation/scripts/validate_profile.py --profile Profiles/Model.json --shapes shape_names.txt
```

At minimum: 102 canonical keys present, no extra keys, values are strings or intentionally allowed `null`, and every non-null value exists verbatim on Body (in all variants).

### 6. Patch and verify through Unity

Ensure the Profile is under `Assets/39milli/VRNFT_Patcher/Profiles/<Model>.json` (in the target Unity project) and the Editor plugin is present.
In a temporary Editor script call `new VRNFT_Patcher.GenericFaceTrackingAdapter().Patch(prefabAsset)` for each prefab variant. Require:

```text
direct=102 noop=0 keys=102
```

Then inspect the generated Prefab's serialized Descriptor to confirm 102 names/multipliers and enabled face tracking. Clean up temp scripts, `.meta`, logs and result files afterwards. If a test patch replaced a scene instance, do not save the temp test scene.

### 7. Deliver

Update `Profiles/<Model>.json`, a confidence report (`<Model>.refinement.md` or equivalent) with evidence, residual low-confidence keys, variant coverage and limitations. Mention whether it was only verified in Unity batch/geometry or also in VRChat. Keep original avatar files unchanged.

## Report checklist

- [ ] 102 canonical keys exactly (no `Max`)
- [ ] all non-null targets exist verbatim on Body of every variant
- [ ] side/direction/co-movement tested by vertex deltas
- [ ] residual low-confidence keys listed
- [ ] `direct=102 noop=0 keys=102` after Patch
- [ ] generated outputs & temp files cleaned/not committed
- [ ] original prefabs/meshes unchanged

For architecture and extension APIs see `docs/DEVELOPMENT.en.md` and `Editor/NativeFaceTrackingPlugin.cs`.
