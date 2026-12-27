# VRNFT_Patcher 开发者文档

本文档面向维护者与高级用户；语言版本与 README 一致：[日本語](DEVELOPMENT.md) / **中文** / [English](DEVELOPMENT.en.md)。

## 1. 仓库结构

```text
Editor/NativeFaceTrackingPlugin.cs   Editor 界面、接口、注册表、Profile 读取、Patch 实现
Editor/TrackingToggleBuilder.cs     通用四开关菜单/参数/FX 图层生成器
Editor/Characters/Nokua/            Nokua 专用 Adapter + 旧 NokuaNativeFT 安装器
Editor/Common/Icons/                备用开关菜单图标
Editor/Characters/<Model>/Icons/     各角色专用开关菜单图标
Profiles/<Model>.json                模型 Profile（102 个 FaceTrackingKey → Body Blendshape）
Preview.jpg                          README 表情预览
tools/build_unitypackage.py         不启动 Unity 生成 .unitypackage
tools/TextureImporter.template.txt  打包时生成贴图 .meta 的模板
docs/                                三语开发文档
skills/avatar-adaptation/            头像适配 Skill
legacy/NokuaNativeFT/                旧 Nokua 专用安装器（仅存档，不进入新包）
```

`.github/workflows/release.yml` 在推送 `v*` 标签或手动输入版本时运行：执行 `tools/build_unitypackage.py`，生成 `VRNFT_Patcher-v<version>.unitypackage` 与 `SHA256SUMS.txt`，然后发布 GitHub Release。

## 2. 核心类型（命名空间 `VRNFT_Patcher`）

- `IFaceTrackingAdapter`：`Id`、`DisplayName`、`CanPatch(GameObject)`、`Patch(GameObject)`。所有带无参构造函数的实现会被 `TypeCache` 自动发现，并由 `FaceTrackingAdapters.Resolve` 自动选择（窗口不再有手动 Adapter 下拉框）。
- `ISceneFaceTrackingAdapter : IFaceTrackingAdapter`：新增 `PatchScene(GameObject sceneInstance)`，支持 Hierarchy 场景实例。
- `IFaceTrackingShapeProfile`：`Id`、`CanHandle(prefabName, shapeNames)`、`Choose(faceTrackingKey, shapeNames)`。
- `JsonFileShapeProfile`：从 `Assets/39milli/VRNFT_Patcher/Profiles/*.json` 加载数据型 Profile。
- `NameHeuristicProfile`：名称启发式兜底。
- `GenericFaceTrackingAdapter`：默认适配器，实现 `IFaceTrackingAdapter` 与 `ISceneFaceTrackingAdapter`；写三个映射集合，并调用 `TrackingToggleBuilder`。
- `TrackingToggleBuilder`：通用 Profile Patch 时生成 4 个开关菜单、参数和 FX 图层。 `iconSet` 选择 `Editor/Characters/<set>/Icons/`，缺失时回退到 `Editor/Common/Icons/`。 它还会调用 `EnableGesturePriority`：在原 FX 图层之后、开关图层之前追加 `VRNFT Face Tracking Priority`。`VRNFT_FacialExpressionsDisabled` 为 true 时，中性动画将原手势驱动的 Blendshape 曲线重置为默认权重；与 Face Tracking 映射冲突的形态会生成 `NativeFT_Tracking_*` 副本，避免被重置抵消。 同时在这些手势表情图层的 AnyState 过渡上加入同一参数的反条件，并加入被禁用的空状态。 可在 JSON 中加入可选 `recipes`，例如 `"TongueOut": "shapeA*0.6+shapeB*0.4"`，Patch 时会生成 `NativeFT_Composite_<Key>` 专用形态（按权重合成顶点位移，100% 帧），无需修改源资产。
- `FaceTrackingAdapters.Resolve(GameObject)`：根据拖入目标自动选择 Adapter；专用 Adapter 优先，通用 Adapter 兜底。窗口不再显示 Adapter 下拉框。
- `VRNFT_PatcherWindow`：EditorWindow，菜单 `39milli/VRNFT_Patcher/Patch Avatar...`。

### Profile 查找顺序

1. `IFaceTrackingShapeProfile` 的代码实现（`TypeCache`）。
2. `Profiles/*.json`：按 `match` 中任一子串匹配 Prefab/实例名（忽略大小写）。
3. 若名称不匹配（例如场景中改名后的头像），按 Body 形状词汇计分：取 Profile 的映射目标在 `shapeNames` 中出现数量最多者，至少 5 个命中才采用。
4. 否则回退到 `NameHeuristicProfile`，未命中键落到零位移 `NativeFT_NoOp`。

## 3. Patch 流程

> **Nokua 专用 Adapter**：`Editor/Characters/Nokua/NokuaAdapter.cs` 实现 `IFaceTrackingAdapter` 与 `ISceneFaceTrackingAdapter`。拖入原始 Nokua Prefab 时自动选择该 Adapter（无需手动切换），调用 `NokuaLegacyInstaller.cs`（旧版 NokuaNativeFT 逻辑）：生成 928-shape 网格、FX/菜单/参数、`Generated/Nokua_FT.prefab` / `Nokua_Petit_FT.prefab`，并更新 `Nokua_normal.unity` / `Nokua_Petit.unity`。它不是通用 JSON Profile；`Profiles/Nokua.json` 仅用于旧版生成的 928-shape `Nokua_FT` 输出，原始 Nokua Prefab 自动走 Nokua 专用 Adapter。

### Project Prefab 资产输入

`GenericFaceTrackingAdapter.Patch(prefab)`：

1. `AssetDatabase.GetAssetPath(prefab)` 取得 `.prefab` 路径。
2. `PrefabUtility.LoadPrefabContents` 载入副本；找包含 `VRCAvatarDescriptor` 的根，取 Blendshape 最多的 `SkinnedMeshRenderer`（通常为 `Body`）。
3. `Object.Instantiate(baseMesh)` 复制网格，添加零位移 `NativeFT_NoOp` 形态；保存为 `Patched/<name>_NativeFT_Mesh.asset`。
4. 写入 Descriptor：
   - `enableFaceTracking = true`
   - `useAllTrackingKeys = true`
   - `enableEyeLook = true`
   - `customEyeLookSettings.eyeGazeMode = FaceTracking`
   - `customEyeLookSettings.eyelidType = FaceTracking`
   - `faceTrackingMeshes = [Body]`
   - `faceTrackingBlendshapesSetList` 写入三个集合（权重 1）：`NativeFT_Eye_R`（右眼键）、`NativeFT_Eye_L`（左眼键）、`NativeFT_Mouth`（其余键）；各集合只填自己的键，所有 multiplier 为 1。
   - 保存前调用 `TrackingToggleBuilder.Install`：把原 FX、Expressions Menu、Expression Parameters 复制到 `Patched/<name>_*.asset`；添加 Bool 参数 `VRNFT_Enable`、`VRNFT_EyeEnable`、`VRNFT_MouthEnable`、`VRNFT_FacialExpressionsDisabled`（默认 true、保存、同步）；生成四项 `Face Tracking` 子菜单（若原根菜单已满 8 项则创建 `Avatar Menus` ↔ `Face Tracking` 包装根）；添加 FX 图层 `VRNFT Eye Tracking Switch`、`VRNFT Mouth Tracking Switch`、`VRNFT Face Tracking Switch`，通过 `VRCAnimatorFaceTrackingBlendshapesSet` 切换映射集合权重。
5. 保存 `Patched/<name>_NativeFT.prefab` 与 `<name>_NativeFT_Report.txt`；原 Prefab 不变。

### Scene 实例输入

`GenericFaceTrackingAdapter.PatchScene(sceneInstance)`：

1. 记录名字、父物体、同级索引、localPosition/localRotation/localScale、activeSelf。
2. `PrefabUtility.SaveAsPrefabAsset(sceneInstance, Patched/<name>_VRNFT_SceneSnapshot.prefab)` 保存当前场景实例（已添加组件、子物体、override 全部进入快照）。
3. 对快照执行 `PatchCore(snapshot, safe)`，生成 `<name>_NativeFT.prefab`。
4. `PrefabUtility.InstantiatePrefab` 创建新实例，恢复父物体/同级/Transform/名字/激活状态。
5. `Undo.DestroyObjectImmediate(sceneInstance)` 移除旧实例，标记场景已修改，选中新实例。
6. 删除临时快照资产；返回 `PatchResult.SceneInstance`。

> 注意：对已加组件/子物体的场景实例，Patch 后的内容会烘焙进新的 `_NativeFT` Prefab。保存场景前可撤销（Undo）。请提醒用户保存场景。

## 4. Profile JSON 规范

```json
{
  "id": "eku",
  "displayName": "Eku",
  "match": ["Eku", "Eku_Another"],
  "mappings": {
    "EyeClosedRight": "eye_wink_1_R",
    "EyeClosedLeft": "eye_wink_1_L"
  }
}
```

- `mappings` 的键为 `VRCAvatarDescriptor.FaceTrackingKey` 枚举名（整数值 0–101），必须恰好 102 个；`Max`（102）是哨兵，不包含。
- `mappings` 的值是 **一个** Body Mesh 上实际存在的 Blendshape 名（区分大小写、逐字符相同），或 `null`（由启发式/NoOp 兜底）。
- 多形态加权组合使用 `"recipes": { "JawOpen": "mouth_a_big_1*0.6+mouth_a_1*0.4" }`。Patch 时生成专用 `NativeFT_Composite_<Key>` 形态，`amplitude` 会缩放整个组合。
- Profile Generator 每行的“组合”按钮可编辑／添加／删除形态项；每个形态项都有独立的形态键下拉框与权重数值框，并实时显示在预览中。

## Profile Generator

菜单 `39milli > VRNFT_Patcher > Profile Generator...` 可打开配置工具：拖入 Avatar（Prefab 或场景对象）后，为 102 个 Face Tracking 键选择 Body 原生形态键，并在 0–100% 范围调整 `amplitude`。右侧 42 个参考动作可实时预览。

每行的“组合”按钮可编辑 `shapeA*0.6+shapeB*0.4` 的多形态加权组合（`recipes`）。保存时会校验形态名和权重，Patch 时生成专用 `NativeFT_Composite_<Key>` 形态。Profile 保存到 `Assets/39milli/VRNFT_Patcher/Profiles/<id>.json`，Patcher 可直接读取。还支持导入既有 JSON（文件选择或 TextAsset 拖拽）以及中文／日本語／English 界面切换。

## 5. 新增/细化头像适配

1. 确认目标项目使用 VRChat SDK – Avatars 3.10.6+，目标 Prefab 的 `VRCAvatarDescriptor` 存在。
2. 枚举 102 个规范键（`Enum.GetValues(typeof(VRCAvatarDescriptor.FaceTrackingKey))`，排除 `Max`）。
3. 读取目标 Body Mesh 的完整 Blendshape 名列表；检查目标 Prefab 的所有变体是否共享同一名称表。
4. 通过 Unity batch 读取每个形状的相对顶点位移（根空间，mm）来确认方向/侧别/是否联动眼睑或嘴唇。
5. 逐键选源形态：单目标、必须存在、避免把闭眼当眨眼等错误语义。
6. 写入 `Profiles/<Model>.json`；用 `skills/avatar-adaptation/SKILL.md` 的流程或自写脚本验证 102 键/形态存在后重新 Patch。
7. 对近似键在报告里标记置信度，并复查 `multi-shape` 组合是否必要。

## 6. 当前支持与验证

| 模型 | Prefab 数 | 映射 | 残余低置信度（refinement 报告） |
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

验证方式：Unity 2022.3.22f1 batch 编译、Patch，检查每个输出 Descriptor 的 102 个名称条目均非空且对应真实 Body Blendshape，`direct=102 noop=0`。原始资料与几何测量报告在维护者工作区的 `E:\VRChat
rnft_profiles\`。

## 7. 构建与发布

```powershell
python tools/build_unitypackage.py --output dist/VRNFT_Patcher-v1.0.0.unitypackage
```

- 脚本只用 Python 标准库，不需要 Unity/License。
- 仓库根目录内容映射为包内 `Assets/39milli/VRNFT_Patcher/`；`.meta` 由脚本按路径生成，仓库不跟踪 `.meta`。
- `legacy/`、`skills/`、`docs/`、`.github/`、`tools/` 不进入包；`LICENSE`/`VERSION` 作为 `LICENSE.md`/`VERSION.txt` 加入包。
- 推送标签如 `v1.0.0` 会自动发布同名 Release 与 `.unitypackage` / `SHA256SUMS.txt`。

## 8. 已知限制

- 每个键除单 Blendshape 外，支持 `recipes` 形式的多形态加权组合和专用生成形态；没有独立解剖形态的键仍为近似。
- 没有独立源解剖形态的键只能近似（鼻翼、脸颊吸附、下颌侧向/前后、舌扭转、咽喉/颈等）。
- 尚未在 VRChat 客户端对所有模型做逐表情视觉验收；请结合几何与实机结果判断。
