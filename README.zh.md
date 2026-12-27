# VRNFT_Patcher
VRChat 原生 Face Tracking 拖拽式补丁工具

[日本語](README.md) | **中文** | [English](README.en.md)

![VRNFT_Patcher — 每个受支持头像 42 项表情预览](Preview.jpg)

## 概述

VRNFT_Patcher 是一个 Unity Editor 工具，为受支持的 VRChat 头像添加原生 Face Tracking 映射。把 Prefab 资产或 Hierarchy 中的场景实例拖入窗口，点击 **Patch** 即可。Adapter 会按头像自动选择。

- 每个模型 **102 / 102** FaceTrackingKey 均映射到实际 Body Blendshape
- 模型 Profile 以 JSON 管理，可扩展自定义 Adapter
- 输入 Prefab 资产时不修改原文件，只生成 `_NativeFT` 副本
- 输入场景实例时原地替换，并保留此前添加的组件、子物体和 Transform

## 模型支持列表

| 模型 | 目标 Prefab | 数量 | 映射 |
|---|---|---:|---:|
| [Eku](https://booth.pm/ja/items/7328764) | `Eku.prefab`、`Eku_Another.prefab` | 2 | 102 / 102 |
| [Caprilina](https://booth.pm/ja/items/7916420) | `Caprilina.prefab`、`Caprilina_kaihen.prefab`、`Caprilina_Hoshiori_Yukata.prefab` | 3 | 102 / 102 |
| [Aika](https://booth.pm/ja/items/8740160) | `CH_035_aika_pb.prefab`、`CH_035_aika_pb_sewed.prefab` | 2 | 102 / 102 |
| [NanaseNoir Gen3](https://booth.pm/ja/items/5827815) | `ch05_NanaseNoir_gen3_{2p,3p,4p,5p,6p,7p,8p,normal}.prefab` | 8 | 102 / 102 |
| [Yumeka](https://booth.pm/ja/items/8672657) | `Yumeka_v1.0.prefab` | 1 | 102 / 102 |
| [Komane](https://booth.pm/ja/items/8503652) | `Komane.prefab`、`Komane_Sotai.prefab`、`Colors/Komane_2P.prefab`、`Colors/Komane_3P.prefab`、`Colors/Komane_4P.prefab` | 5 | 102 / 102 |
| [Kirisame](https://booth.pm/ja/items/8596249) | `Kirisame.prefab`、`Kirisame_AnotherColor.prefab`、`Kirisame_Body.prefab`、`Kirisame_Body_AnotherColor.prefab` | 4 | 102 / 102 |
| [Peko](https://studioselyn.booth.pm/items/9445433) | `Peko.prefab`、`Peko_Kisekae.prefab` | 2 | 102 / 102 |
| [Sapphy V2](https://booth.pm/ja/items/3939858) | `SapphyParts Variant.prefab`、`SapphySotai Variant.prefab`、`OldPrefab/SapphyParts.prefab`、`OldPrefab/SapphySotai.prefab` | 4 | 102 / 102 |
| [Repi](https://booth.pm/ja/items/9016663) | `Repi__Default.prefab`、`Repi__Default_kisekae.prefab`、`Repi_Another.prefab`、`Repi_Another_kisekae.prefab` | 4 | 102 / 102 |
| [Nokua](https://rio3d.booth.pm/items/9121634)（legacy 专用 Adapter） | `Nokua.prefab`, `Nokua_petit.prefab` | 2 | legacy: 72/102 + 15/15 viseme |

通用 Profile 的 35 个 Prefab 已完成 Patch 与 102 键校验；Nokua 的 2 个 Prefab 完成旧专用流程校验。部分源模型没有独立解剖形态的键使用现有形状做低置信度近似（详见 `Profiles/*.json` 与各模型报告）。

旧 **Nokua Native FT** 的逻辑已作为独立的 **Nokua 专用 Adapter** 集成在 `Editor/Characters/Nokua/`。拖入 Nokua 原始 Prefab 时 Adapter 会自动选择（无需在 UI 中手动切换），沿用原有的 928-shape 生成网格、FX/菜单与两个场景更新流程（不使用通用 Profile）。旧安装器存档在 [legacy/NokuaNativeFT](legacy/NokuaNativeFT/README.md)。

## 运行环境

- Unity 2022.3 LTS（验证版本 2022.3.22f1）
- VRChat SDK – Avatars 3.10.6 或更新版本
- 原版头像资产与模型授权（本仓库不包含模型资产）
- VRChat PC 版
- 验证环境：Windows Editor；Nokua 旧版另在 Quest 3 + Paper_Tracker 验证；新模型完成 Unity batch 与顶点几何验证

## 安装与基本操作

1. 从 Releases 下载 `VRNFT_Patcher-vX.Y.Z.unitypackage`，通过 `Assets > Import Package > Custom Package...` 导入。
2. 打开菜单 `39milli > VRNFT_Patcher > Patch Avatar...`。
3. 将 Project 中的 **Prefab 资产** 或当前场景 **Hierarchy 的头像实例** 拖入 `Avatar (Prefab or Scene Object)`。
4. 点击 **Patch**。Adapter 会根据拖入的头像自动选择（Nokua 使用专用流程，其他模型使用通用 Profile），无需手动选择。
5. 输出保存在 `Assets/39milli/VRNFT_Patcher/Patched/`：`_NativeFT.prefab`、`_NativeFT_Mesh.asset`、`_NativeFT_Report.txt`。

- **Prefab 资产输入**：原 Prefab 不被修改，请使用生成的 `_NativeFT` Prefab。
- **场景实例输入**：先快照当前实例，生成补丁 Prefab，再保持父物体、同级顺序、局部 Transform、激活状态进行原地替换；已添加的组件与子物体均保留。请记得保存场景。

## Profile Generator

菜单 `39milli > VRNFT_Patcher > Profile Generator...` 提供 Profile 制作工具：

- 窗口顶部的语言栏可切换 中文 / 日本語 / English，两个 Editor 窗口共用选择并记住
- 将 Avatar 的 Prefab 资产或 Hierarchy 场景对象拖入窗口
- 对 102 个 Face Tracking 参考键选择 Body Mesh 的原生形态键
- 为每个键设置 0–100% 缩放（写入 `amplitude`，直接受 Patcher 支持）
- 右侧可从 42 个参考动作中切换并实时预览
- 可点击“导入既有 Profile JSON…”或拖入 JSON TextAsset，载入既有 `mappings` / `amplitude` / id / match / recipes；缺失形态会提示修正
- 每行“组合”按钮可编辑多形态组合：每个形态项都有独立的**形态键下拉框与权重数值框**，可添加/删除形态，保存后 Patch 生成 `NativeFT_Composite_<Key>`，预览实时反映组合
- 保存到 `Assets/39milli/VRNFT_Patcher/Profiles/<id>.json`，Patcher 下次打开即可使用
- 预览使用临时 Preview Scene 副本，不会修改原 Avatar

## Face Tracking 菜单

所有通过通用 Profile Patch 的受支持头像都会添加旧 Nokua 同款的 4 项 **Face Tracking** 子菜单：

| 项目 | 参数 | 默认 |
|---|---|---:|
| Face Tracking | `VRNFT_Enable` | ON |
| Eye Tracking | `VRNFT_EyeEnable` | ON |
| Mouth Tracking | `VRNFT_MouthEnable` | ON |
| Facial Expression Disabled | `VRNFT_FacialExpressionsDisabled` | ON |

四项均为 Bool、保存、同步。Eye/Mouth/Master 开关通过生成的 FX 图层切换 `NativeFT_Eye_R` / `NativeFT_Eye_L` / `NativeFT_Mouth` 三个映射集合的权重。原 FX、菜单与参数会先复制再修改。 菜单图标按 Profile 的 `iconSet` 从各模型专用的 `Editor/Characters/<Model>/Icons/` 读取（Caprilina 浴衣等派生沿用本体图标）。
**表情优先级**：生成的 `VRNFT Face Tracking Priority` 图层位于原 FX 手势/表情图层之后、Eye/Mouth 开关图层之前。`VRNFT_FacialExpressionsDisabled` 为 ON（默认）时，该图层播放 Reset 动画，把原手势/表情动画驱动的 Blendshape 曲线恢复为默认权重，从而让原生 Face Tracking 优先于手势表情，并实际禁用手势表情；设为 OFF 时手势表情恢复通行。若某映射形态同时被手势动画使用，会额外生成 `NativeFT_Tracking_*` 副本供 Face Tracking 使用，避免被 Reset 抵消。 同时会在 Left Hand / Right Hand / FaceFix / Face Emote 等手势表情图层的 AnyState 过渡上加入 `VRNFT_FacialExpressionsDisabled == false` 条件，并加入禁用状态；因此 ON 时手势表情状态不会再被触发。

Adapter 会根据拖入的头像自动选择，无需手动切换。拖入原始 Nokua Prefab 时，旧版 Nokua 专用处理会自动生效（无感）。同时仓库也提供 JSON Profile `Profiles/Nokua.json`（对应旧 NokuaNativeFT 生成的 928-shape `Nokua_FT`）。

## 自定义扩展

- [docs/DEVELOPMENT.zh.md](docs/DEVELOPMENT.zh.md) — 开发者文档（中文）
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) / [docs/DEVELOPMENT.en.md](docs/DEVELOPMENT.en.md) — 日本語 / English
- [skills/avatar-adaptation/SKILL.md](skills/avatar-adaptation/SKILL.md) — AI 代理/开发者的头像适配 Skill（English）

主要扩展点：`VRNFT_Patcher.IFaceTrackingAdapter`、`ISceneFaceTrackingAdapter`、`IFaceTrackingShapeProfile`、`Profiles/*.json`。

## 版权与许可

- **代码**：Copyright (c) 2026 39milli (iXeor) — [MIT License](LICENSE)
- **头像模型**：模型、贴图、设计的权利属于各原作者。本插件不包含也不重新分发模型资产，使用时请遵守作者最新条款。
  - [Eku](https://booth.pm/ja/items/7328764) — sep-neko-ya — BOOTH
  - [Caprilina](https://booth.pm/ja/items/7916420) — Midoya — BOOTH
  - [Aika（㤅花）](https://booth.pm/ja/items/8740160) — yoyogi mori — BOOTH
  - [NanaseNoir Gen3（ナナセ・ノワール）](https://booth.pm/ja/items/5827815) — ステラー工房 — BOOTH
  - [Nokua（legacy）](https://rio3d.booth.pm/items/9121634) — **rio** — BOOTH
  - [Yumeka（ゆめか）](https://booth.pm/ja/items/8672657) — **Arka_X** — BOOTH
  - [Komane](https://booth.pm/ja/items/8503652) — **VRC合法チート研究会** — BOOTH
  - [Sapphy V2](https://booth.pm/ja/items/3939858) — **仮想VoidCat** — BOOTH
  - [Repi](https://booth.pm/ja/items/9016663) — **治癒** — BOOTH
  - [Kirisame（キリサメ）](https://booth.pm/ja/items/8596249) — **Xelevia Industry** — BOOTH
  - [Peko](https://studioselyn.booth.pm/items/9445433) — **StudioSelyn** — BOOTH

## 已知限制

- 每个键除单 Blendshape 直接映射外，可在 Profile Generator 中点击“组合”按钮填写 `shapeA*0.6+shapeB*0.4`，定义多形态加权组合或专用形态。Patch 时生成 `NativeFT_Composite_<Key>`，`amplitude` 会缩放整个组合。
- 鼻翼、脸颊抽吸、下颌侧向/前后、舌捻转、咽喉/颈部等无独立源形态的键为低置信度近似。
- 验证基于 Unity batch、Descriptor 的 102 键写入、实际 Blendshape 名称与顶点位移检查；VRChat 客户端全表情视觉验证仍需单独进行。
- Nokua 的舌头跟踪键（TongueOut / Up / Down / Left / Right / Roll）已停用，不驱动任何形态；其原有大幅度吐舌预设效果不自然。
