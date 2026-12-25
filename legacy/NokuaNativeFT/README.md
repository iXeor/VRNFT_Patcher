# Nokua Native FT
Nokua（通常 / Petit）向け VRChat SDK ネイティブ顔・視線追跡

**日本語** | [中文](README.zh.md) | [English](README.en.md)

![Nokua Native FT — 表情プレビュー（42 項目）](Preview.jpg)

---

## 概要

Nokua Native FT は、Nokua（通常 / Petit）に VRChat SDK ネイティブの Face Tracking・Eye Tracking を設定するためのアセットです。元の Nokua の Prefab、FBX、FX、メニュー、パラメータは変更しません。インストーラーは、2 つの Prefab Variant、共有 Body Mesh、FX Controller、Expression Parameters、英語の Face Tracking メニュー、更新済みシーン参照を生成します。

- **77 / 102** Unified Expressions 顔・目キーマッピング、**15 / 15** viseme
- **928** Blendshape（元の 853 + 生成 75）
- 72 キーは FaceTrackingKey と同名のシェイプ。`JawOpen`、`MouthUpperRight/Left`、`MouthCornerPullRight/Left` は専用の `NokuaFT_Tracking_*` シェイプを使用します
- Mapping Multiplier はすべて 1。振幅上限はシェイプデータに焼き込み済み

## 動作環境と基本操作

### 動作環境

- Unity 2022.3 LTS（検証環境: 2022.3.22f1）
- VRChat SDK – Avatars 3.10.6 以降
- Nokua by rio（通常 / Petit）。元の `Assets/Nokua` アセットがプロジェクトに存在すること
- VRChat PC 版、Unified Expressions 対応の顔・視線トラッキング入力。音声 LipSync を使う場合はマイク入力
- Windows 上の Unity Editor および Quest 3 + Paper_Tracker で検証済み

### 基本操作

1. Release から `NokuaNativeFT-vX.Y.Z.unitypackage` をダウンロードし、`Assets > Import Package > Custom Package...` でインポートします。
2. `Tools > Nokua Native FT > Rebuild and Apply (Petit + Normal)` を実行し、`Generated/` のアセットと Prefab 変体、シーン参照を生成します。
3. `Assets/Nokua_Petit.unity`（`Nokua_petit_FT`）または `Assets/Nokua_normal.unity`（`Nokua_FT`）を開きます。
4. VRC Avatar Descriptor で Face Tracking・Eye Look・Use All Tracking Keys を有効にし、LipSync を **Viseme BlendShape Face Tracking**、Eye Gaze Mode と Eyelid Type を **FaceTracking** にします（生成済みです）。
5. 通常どおり Build & Upload します。

`Tools → Nokua Native FT` から以下を実行できます。

- **Rebuild and Apply (Petit + Normal)** — 元の Prefab から全生成物を作り直し、シーンを更新
- **Verify Installed Variants** — インストール済みの 2 変体を検証
- **Select Petit Variant** — Project で `Nokua_Petit_FT` を選択

## Face Tracking メニュー

メニュー名と項目は英語です。ルートメニューの `Particle` は `Cloth → StyleChange` に移し、8 番目の項目を `Face Tracking` サブメニューにしています。その他の既存メニューは元の言語のままです。

| 項目 | パラメータ | 既定 | 内容 |
|---|---|---:|---|
| Face Tracking | `NokuaFT_Enable` | ON | 顔追跡のマスタースイッチ |
| Eye Tracking | `NokuaFT_EyeEnable` | ON | 眼球・まばたき追跡の個別スイッチ |
| Mouth Tracking | `NokuaFT_MouthEnable` | ON | 口元追跡の個別スイッチ |
| Facial Expression Disabled | `FacialExpressionsDisabled` | ON | ジェスチャー表情より顔追跡を優先 |

4 つとも Bool・1 bit・保存・同期です。

## 表情と追跡

- **口角（MouthCornerPullRight/Left）**: Nokua の `smile.anim` と同じ口元（`mouth_open_tooth_5` + `mouth_up`）を左右に割り当てます。左右が揃うと元の笑顔アニメーションと同じ値になります。
- **頬（CheekSquintRight/Left）**: `eye_close_smile_1` と `face_eye_/_\` を追加し、元のアニメーションのような笑眼を作ります。
- **上唇（MouthUpperUpRight/Left）**: 上唇を上げる形のみ。余分な歯のシェイプは入りません。
- **MouthLowerDownRight/Left**: 無効。口全体が下がる動きを防ぎます。
- **JawBackward**: `face_jaw_front` の逆方向で後ろへの動きを表現します。**MouthLowerRight/Left** は `mouth_right` / `mouth_left`、**MouthDimpleRight/Left** は `mouth_edge_up` + `mouth_wide` を左右に分けて使用します。
- **EyeWide**: `eye_surprised_R/L` 100% と `eye_small` 60%（Side.Right / Side.Left で各目に分離）を合成します。目を見開きながら、瞳孔・虹彩は通常の見開き基準の約 60% に縮小します。
- **EyeLook**: 上・下 42%、内・外 50%。Eye Gaze Mode は FaceTracking で、目ボーンを回転せずシェイプで視線を動かします。
- **舌（TongueOut / Up / Down / Left / Right / Roll）**: 完全な `tongue_pero_*` ポーズを 100% で使います。舌の破片が顔に残ることはありません。

未マッピングのキー: `NasalDilation/Constrict`、`JawClench`、`JawMandibleRaise`、`MouthClosed`、`MouthLowerDownRight/Left`、`LipSuckCorner`、`MouthUpperDeepen`、`MouthCornerSlant`、`TongueBendDown/CurlUp/Squish/Flat/Twist`、`SoftPalateClose`、`ThroatSwallow`、`NeckFlex`。

## プライオリティとスイッチ

FX の後段に次のレイヤーがあります。

```text
18 NokuaFT Face Tracking Priority
19 NokuaFT Eye Tracking Switch
20 NokuaFT Mouth Tracking Switch
21 NokuaFT Face Tracking Switch
```

- `FacialExpressionsDisabled` が ON のとき、Priority レイヤーは 621 本の表情シェイプをリセットするアニメーションを再生し、Eye_R / Eye_L / Mouth のセットウェイトを 1 にします。Left Hand / Right Hand / FaceFix Control のジェスチャー表情は AnyState 条件でブロックされます。
- OFF のときは元の `FaceFix Control > Right Hand > Left Hand` のジェスチャー表情プライオリティに戻ります。
- 各スイッチの ON 状態はセットウェイトを 1 に書き戻します。OFF にした後で再び ON にしても、表情メニューを開き直さずに即時復帰します。
- Eye Tracking OFF は Eye_R / Eye_L、Mouth Tracking OFF は Mouth、Face Tracking OFF は 3 セットすべてを 0 にします。`NokuFT_Viseme` はメニューからは変更しません。

## MMD ステーション

VRChat の `InStation = true` かつ `Seated = false` の環境では、顔・目・口のトラッキングを自動で OFF にします。Priority レイヤーは `MMD InStation Pass` となり、リセットアニメーションやセットウェイトを適用しません。ステーションを出るか通常の着席状態（`Seated = true`）になると、現在のメニュー設定に従って ON / OFF / 元のジェスチャー状態へ自動復帰します。

## ファイル構成

| 内容 | パス |
|---|---|
| Petit / 通常変体 | インストール時に `Rebuild and Apply` が `Assets/NokuaNativeFT/Nokua_Petit_FT.prefab` と `Nokua_FT.prefab` を生成（パッケージには含まれません） |
| インストール時に生成されるアセット | `Rebuild and Apply` が `Generated/` 以下に Body Mesh、FX Controller、Expression Parameters、メニュー、リセットアニメーション、検証レポートを生成 |
| メニューアイコン（静的同梱） | [Icons](Icons) |
| インストーラーソース | [Editor/NokuaNativeTrackingInstaller.cs](Editor/NokuaNativeTrackingInstaller.cs) |
| 表情プレビュー | [Preview.jpg](Preview.jpg) |

## キャラクター引用と利用条件

- **Nokua（通常 / Petit）** — 作者: **rio** — BOOTH: <https://rio3d.booth.pm/items/9121634>
- **Nokua Native FT のコード** は MIT License（リポジトリの `LICENSE` を参照）。キャラクターの権利はこれとは別です。
- Nokua のモデル、テクスチャ、キャラクターデザイン、および画像に関する権利は作者 rio に帰属します。本プロジェクトは独立した追跡設定ツールであり、キャラクターの利用許諾や再配布許諾を与えるものではありません。
- アバターの利用・改変・再配布・商用利用・画像の再利用は、作者が BOOTH 等で定める最新の利用条件に従ってください。本 README のプレビュー画像は本プロジェクトの検証時に撮影したもので、作者の条件に従います。
- Nokua 本体は本ツールに含まれていません。公式の配布方法で別途入手してください。

## 互換性と注意

- 元の Nokua アセットは変更していません。元に戻す場合は元の Prefab を再配置してください。
- 外部の Unified Expressions 入力は、Descriptor の 77 キーマッピングをそのまま利用できます。正規名だけを自動検出する外部ツールでは、`NokuaFT_Tracking_*` の 5 キーが自動検出されない場合があります。
- 目はシェイプで動かし、Eye ボーンは回転しません。`NokuFT_Viseme` は音声 LipSync 用です。
- 本セットアップは Unity 2022.3.22f1 / VRChat SDK Avatars 3.10.6 で検証し、Quest 3 + Paper_Tracker でも動作を確認しています。

---

日本語 | [中文](README.zh.md) | [English](README.en.md)
