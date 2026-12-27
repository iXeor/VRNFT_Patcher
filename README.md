# VRNFT_Patcher
VRChat ネイティブ Face Tracking をドラッグ＆ドロップで適用するパッチャー

**日本語** | [中文](README.zh.md) | [English](README.en.md)

![VRNFT_Patcher — 各対応アバター42表情のプレビュー](Preview.jpg)

## 概要

VRNFT_Patcher は、対応アバターに VRChat SDK ネイティブの Face Tracking マッピングを追加する Unity Editor ツールです。Prefab 資産または Hierarchy 上のシーンインスタンスをドラッグして **Patch** を押すだけです。Adapter はアバターから自動選択されます。

- 各モデル **102 / 102** FaceTrackingKey を実際の Body Blendshape へマッピング
- モデルごとの Profile を JSON で管理
- Prefab 資産は元のファイルを変更せず `_NativeFT` コピーを生成
- シーンインスタンスは、追加済みコンポーネント・子オブジェクト・Transform を保持してその場で置換

## 対応モデル

| モデル | 対象 Prefab | 数 | マッピング |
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
| [Nokua](https://rio3d.booth.pm/items/9121634)（legacy 専用 Adapter） | `Nokua.prefab`, `Nokua_petit.prefab` | 2 | legacy: 72/102 + 15/15 viseme |

汎用 Profile の 35 Prefab で Patch と 102 キー検証を、Nokua の 2 Prefab で旧専用フローの検証を完了しています。ソーシャル/解剖学的に独立した形状が無いキーもあり、その場合は既存形状による低信頼度の近似マッピングになります（詳細は `Profiles/*.json` と各モデルの報告書を参照）。

旧 **Nokua Native FT** の処理は `Editor/Characters/Nokua/` に分離した **Nokua 専用 Adapter** に組み込みました。Nokua の元 Prefab をドラッグすると Adapter は自動選択され（UI で手動選択する必要はありません）、928-shape 生成メッシュ・FX/メニュー・2 シーン更新を従来どおり実行します。汎用 Profile は使いません。参照用アーカイブは [legacy/NokuaNativeFT](legacy/NokuaNativeFT/README.md) にあります。

## 動作環境

- Unity 2022.3 LTS（検証: 2022.3.22f1）
- VRChat SDK – Avatars 3.10.6 以降
- 元のアバター資産とモデルライセンス（本リポジトリには同梱していません）
- VRChat PC 版
- 動作確認: Windows Editor と Quest 3 + Paper_Tracker（Nokua 旧版）、新規モデルは Unity batch / 幾何検証

## インストールと基本操作

1. Releases から `VRNFT_Patcher-vX.Y.Z.unitypackage` をダウンロードし、`Assets > Import Package > Custom Package...` でインポートします。
2. メニュー `39milli > VRNFT_Patcher > Patch Avatar...` を開きます。
3. Project の **Prefab 資産**、または現在のシーンの **Hierarchy 上のアバター** を `Avatar (Prefab or Scene Object)` にドラッグします。
4. **Patch** をクリックします。Adapter はドラッグしたアバターから自動選択されます（Nokua は専用フロー、その他は汎用 Profile）。
5. 出力は `Assets/39milli/VRNFT_Patcher/Patched/` に `_NativeFT.prefab`、`_NativeFT_Mesh.asset`、`_NativeFT_Report.txt` として生成されます。

- **Prefab 資産入力**：元 Prefab は変更されません。生成された `_NativeFT` Prefab を使用してください。
- **シーンインスタンス入力**：現在のインスタンスをスナップショットして補間 Prefab を作成し、同じ親・兄弟順・ローカル Transform・有効状態で置換します。追加済みコンポーネントと子オブジェクトも保持されます。シーンを保存してください。

## Profile Generator

メニュー `39milli > VRNFT_Patcher > Profile Generator...` で Profile 作成ツールを開けます：

- ウィンドウ上部の言語バーで 中文 / 日本語 / English を切り替え可能。2 つの Editor ウィンドウで共通・保存されます
- Avatar の Prefab アセットまたは Hierarchy のシーンオブジェクトをドラッグ
- 102 個の Face Tracking 参照キーごとに Body Mesh のネイティブシェイプを選択
- キーごとに 0–100% のスケールを設定（`amplitude` に保存され Patcher が直接サポート）
- 右側で 42 個の参照エクスプレッションを切り替えてリアルタイム確認
- 「既存 Profile JSON をインポート…」ボタンまたは JSON TextAsset のドロップで既存の `mappings` / `amplitude` / id / match / recipes を読み込み可能（欠けたシェイプは要修正として表示）
- 各行の「合成」ボタンから複数シェイプ合成を編集可能。各シェイプ項ごとに独立したシェイプ選択と重み数値欄があり、追加・削除も可能。Patch で `NativeFT_Composite_<Key>` を生成し、プレビューにも反映
- `Assets/39milli/VRNFT_Patcher/Profiles/<id>.json` に保存すると Patcher が次回から直接利用可能
- プレビューは一時 Preview Scene のコピーを使い、元 Avatar を変更しません

## Face Tracking メニュー

汎用 Profile で Patch した全対応アバターには、旧 Nokua と同じ 4 項目の **Face Tracking** サブメニューが追加されます。

| 項目 | パラメータ | 既定 |
|---|---|---:|
| Face Tracking | `VRNFT_Enable` | ON |
| Eye Tracking | `VRNFT_EyeEnable` | ON |
| Mouth Tracking | `VRNFT_MouthEnable` | ON |
| Facial Expression Disabled | `VRNFT_FacialExpressionsDisabled` | ON |

4 項目とも Bool・保存・同期です。Eye/Mouth/Master は `NativeFT_Eye_R` / `NativeFT_Eye_L` / `NativeFT_Mouth` セットの重みを切り替える FX レイヤーを生成します。元の FX とメニュー/パラメータはコピーして使います。 プロフィールの `iconSet` に応じて、メニューアイコンは各モデル専用の `Editor/Characters/<Model>/Icons/` から読み込まれます（Caprilina の浴衣を含む派生は本体のアイコンを共有）。
**表情プライオリティ**：生成される `VRNFT Face Tracking Priority` レイヤーは元 FX のジェスチャー/表情レイヤーの後、Eye/Mouth スイッチレイヤーの前に配置されます。`VRNFT_FacialExpressionsDisabled` が ON（既定）の間、Reset アニメーションが元のジェスチャー/表情 Blendshape カーブを既定の重みへ戻すため、ネイティブ Face Tracking がジェスチャー表情より優先され、ジェスチャー表情も実際に無効になります。OFF にするとジェスチャー表情が再び有効になります。手ジェスチャーとマッピングが競合する場合は `NativeFT_Tracking_*` コピーを別途生成し、Reset の影響を受けないようにします。 さらに Left Hand / Right Hand / FaceFix / Face Emote などのジェスチャー表情レイヤーの AnyState トランジションに `VRNFT_FacialExpressionsDisabled == false` 条件を追加し、無効化ステートを設けます。ON の間はジェスチャー表情ステート自体が発動しません。

Adapter はドロップしたアバターから自動選択されます。Nokua の元 Prefab をドロップした場合は Nokua 専用処理が無感で選ばれ、手動で Adapter を切り替える必要はありません。`Profiles/Nokua.json` も JSON Profile として同梱しています（旧 NokuaNativeFT が生成した 928-shape `Nokua_FT` 用）。

## カスタム拡張

- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) — 開発者向けアーキテクチャ・Profile JSON・拡張手順（日本語）
- [docs/DEVELOPMENT.zh.md](docs/DEVELOPMENT.zh.md) / [docs/DEVELOPMENT.en.md](docs/DEVELOPMENT.en.md) — 中文 / English
- [skills/avatar-adaptation/SKILL.md](skills/avatar-adaptation/SKILL.md) — AI エージェント/開発者向けのアバター適用手順（英語）

主な拡張ポイントは `VRNFT_Patcher.IFaceTrackingAdapter`、`ISceneFaceTrackingAdapter`、`IFaceTrackingShapeProfile` と `Profiles/*.json` です。

## クレジットとライセンス

- **コード**: Copyright (c) 2026 39milli (iXeor) — [MIT License](LICENSE)
- **アバター**: 各モデル・テクスチャ・デザインの権利は原作者に帰属します。本プラグインはモデル資産を同梱・再配布しません。利用時は各作者の最新規約に従ってください。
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

## 制限

- 各キーは単一 Blendshape の直接マッピングに加え、Profile Generator の「合成」ボタンから `shapeA*0.6+shapeB*0.4` の重み付き複数シェイプ／専用形状を定義できます。Patch 時に `NativeFT_Composite_<Key>` が生成され、`amplitude` は合成全体に掛かります。
- 鼻翼・頬吸引・顎の側方/前後・舌の捻転・咽喉/頸部など、モデルに独立形状がないキーは低信頼度の近似です。
- 検証は Unity batch、Descriptor の 102 キー書き込み、実 Blendshape 名/頂点変位の確認に基づきます。VRChat 実機での全表情の見た目検証は別途必要です。
- Nokua の舌トラッキング（TongueOut / Up / Down / Left / Right / Roll）は無効化し、どのシェイプも駆動しません。元の大きな舌出しプリセットが不自然だったためです。
