# Nokua Native FT
Nokua（普通 / Petit）VRChat SDK 原生面部与眼部捕捉

[日本語](README.md) | **中文** | [English](README.en.md)

![Nokua Native FT — 表情预览（42 项）](Preview.jpg)

---

## 概述

Nokua Native FT 为 Nokua（普通体 / Petit）提供 VRChat SDK 原生 Face Tracking 面部与眼部捕捉配置。原版 Nokua 的 Prefab、FBX、FX、菜单和参数资产不会被修改。安装器生成两个 Prefab 变体、共用的 Body Mesh、FX Controller、Expression Parameters、英语 Face Tracking 菜单以及更新后的场景引用。

- **77 / 102** Unified Expressions 面部 / 眼部关键项映射，**15 / 15** viseme
- **928** 个 Blendshape（原版 853 + 生成 75）
- 72 个映射使用与 FaceTrackingKey 同名的形态；`JawOpen`、`MouthUpperRight/Left`、`MouthCornerPullRight/Left` 使用专用的 `NokuaFT_Tracking_*` 形态
- 所有 Mapping Multiplier 均为 1；幅度限制已烘焙进形态数据

## 运行环境与基本操作

### 运行环境

- Unity 2022.3 LTS（验证版本：2022.3.22f1）
- VRChat SDK – Avatars 3.10.6 或更新版本
- Nokua by rio（普通体 / Petit），项目中需存在原版 `Assets/Nokua` 资产
- VRChat PC 版；支持 Unified Expressions 的面部与视线追踪输入；使用语音 LipSync 时需要麦克风
- 已在 Windows 的 Unity Editor 与 Quest 3 + Paper_Tracker 验证

### 基本操作

1. 从 Release 下载 `NokuaNativeFT-vX.Y.Z.unitypackage`，通过 `Assets > Import Package > Custom Package...` 导入。
2. 执行 `Tools > Nokua Native FT > Rebuild and Apply (Petit + Normal)`，生成 `Generated/` 下的资产、Prefab 变体与场景引用。
3. 打开 `Assets/Nokua_Petit.unity`（使用 `Nokua_petit_FT`）或 `Assets/Nokua_normal.unity`（使用 `Nokua_FT`）。
4. 在 VRC Avatar Descriptor 中启用 Face Tracking、Eye Look 和 Use All Tracking Keys；LipSync 设为 **Viseme BlendShape Face Tracking**，Eye Gaze Mode 与 Eyelid Type 设为 **FaceTracking**（已配置好）。
5. 按正常流程 Build & Upload。

`Tools → Nokua Native FT` 菜单：

- **Rebuild and Apply (Petit + Normal)**：从原版 Prefab 重新生成全部产物并更新场景
- **Verify Installed Variants**：验证两个已安装变体
- **Select Petit Variant**：在 Project 窗口选择 `Nokua_Petit_FT`

## Face Tracking 菜单

菜单名称与项目均使用英语。根菜单中的 `Particle` 移入 `Cloth → StyleChange`，第 8 项作为 `Face Tracking` 子菜单。其他原有菜单保持原有语言。

| 项目 | 参数 | 默认 | 功能 |
|---|---|---:|---|
| Face Tracking | `NokuaFT_Enable` | ON | 面捕总开关 |
| Eye Tracking | `NokuaFT_EyeEnable` | ON | 眼球与眨眼追踪的独立开关 |
| Mouth Tracking | `NokuaFT_MouthEnable` | ON | 嘴部追踪的独立开关 |
| Facial Expression Disabled | `FacialExpressionsDisabled` | ON | 让面捕优先于手势表情 |

四项均为 Bool、1 bit、保存并同步。

## 表情与追踪

- **嘴角（MouthCornerPullRight/Left）**：使用 Nokua 原版 `smile.anim` 的嘴部形态（`mouth_open_tooth_5` + `mouth_up`），按左右分配；两侧同时触发时与原始笑容动画一致。
- **脸颊（CheekSquintRight/Left）**：额外混合 `eye_close_smile_1` 与 `face_eye_/_\`，形成原版动画风格的笑眼。
- **上唇（MouthUpperUpRight/Left）**：仅抬起上唇，不叠加额外牙齿形态。
- **MouthLowerDownRight/Left**：停用，避免整个嘴部向下位移。
- **JawBackward**：使用反向的 `face_jaw_front` 位移；**MouthLowerRight/Left** 使用 `mouth_right` / `mouth_left`；**MouthDimpleRight/Left** 使用按左右分侧的 `mouth_edge_up` + `mouth_wide`。
- **EyeWide**：`eye_surprised_R/L` 100% 与 `eye_small` 60%（按 Side.Right / Side.Left 分到左右眼）组合。睁大眼睛时，瞳孔和虹膜缩至常规瞪眼基准的约 60%。
- **EyeLook**：上下 42%，内外 50%。Eye Gaze Mode 为 FaceTracking，眼球骨骼不旋转，视线由形态驱动。
- **舌头（TongueOut / Up / Down / Left / Right / Roll）**：以 100% 使用完整的 `tongue_pero_*` 形态，不会在脸上留下脱离的舌头碎片。

未映射的关键项：`NasalDilation/Constrict`、`JawClench`、`JawMandibleRaise`、`MouthClosed`、`MouthLowerDownRight/Left`、`LipSuckCorner`、`MouthUpperDeepen`、`MouthCornerSlant`、`TongueBendDown/CurlUp/Squish/Flat/Twist`、`SoftPalateClose`、`ThroatSwallow`、`NeckFlex`。

## 优先级与开关

FX 后段包含以下自定义层：

```text
18 NokuaFT Face Tracking Priority
19 NokuaFT Eye Tracking Switch
20 NokuaFT Mouth Tracking Switch
21 NokuaFT Face Tracking Switch
```

- 当 `FacialExpressionsDisabled` 为 ON 时，Priority 层播放包含 621 条面部曲线的复位动画，并将 Eye_R / Eye_L / Mouth 三个 Set 权重写为 1；Left Hand / Right Hand / FaceFix Control 的手势表情状态由 AnyState 条件阻断。
- 为 OFF 时，恢复原版 `FaceFix Control > Right Hand > Left Hand` 手势表情优先级。
- 每个开关的 ON 状态都会重新写入 Set 权重 1；关闭后再次打开无需重新打开表情菜单即可立即恢复。
- Eye Tracking OFF 清零 Eye_R / Eye_L；Mouth Tracking OFF 清零 Mouth；Face Tracking OFF 清零以上三个 Set。`NokuFT_Viseme` 不受这些菜单开关影响。

## MMD 环境

当 VRChat 内置参数为 `InStation = true` 且 `Seated = false` 时，自动关闭面部、眼部和嘴部追踪。Priority 层进入 `MMD InStation Pass`，不播放复位动画，也不写入 Set 权重。离开站点或正常坐下（`Seated = true`）后，会根据当前菜单设置自动恢复 ON / OFF / 原手势状态。

## 文件结构

| 内容 | 路径 |
|---|---|
| Petit / 普通变体 | 安装时由 `Rebuild and Apply` 生成 `Assets/NokuaNativeFT/Nokua_Petit_FT.prefab` 与 `Nokua_FT.prefab`（不随包分发） |
| 安装时生成的资产 | `Rebuild and Apply` 在 `Generated/` 下生成 Body Mesh、FX Controller、Expression Parameters、菜单、复位动画与验证报告 |
| 菜单图标（随插件提供） | [Icons](Icons) |
| 安装器源码 | [Editor/NokuaNativeTrackingInstaller.cs](Editor/NokuaNativeTrackingInstaller.cs) |
| 表情预览图 | [Preview.jpg](Preview.jpg) |

## 角色引用与使用许可

- **Nokua（普通 / Petit）** — 作者 **rio** — BOOTH：<https://rio3d.booth.pm/items/9121634>
- **Nokua Native FT 代码**采用 MIT License（见仓库的 `LICENSE`）；角色本身的权利与此独立。
- Nokua 的模型、贴图、角色设计与图片的权利归作者 rio 所有。本项目是独立的追踪配置工具，不会授予角色本身的使用许可或再分发许可。
- 使用、修改、再分发、商业使用或转载图片，请遵循作者在 BOOTH 等处发布的最新使用条件。README 中的预览图为本项目验证时渲染的 Nokua 形象，其使用仍受作者条款约束。
- 本工具不包含 Nokua 本体，请通过正式渠道获取。

## 兼容性与注意

- 原版 Nokua 资产未被修改。若要回到原版，重新放置原始 Prefab 即可。
- 外部 Unified Expressions 输入可以直接使用 Descriptor 的 77 项映射。若外部工具只按规范同名形态自动检测，可能识别不到 5 个 `NokuaFT_Tracking_*` 形态。
- 视线由形态驱动，Eye 骨骼不旋转。`NokuFT_Viseme` 用于语音 LipSync。
- 已在 Unity 2022.3.22f1 / VRChat SDK Avatars 3.10.6 中验证，并在 Quest 3 + Paper_Tracker 上验证。

---

[日本語](README.md) | 中文 | [English](README.en.md)
