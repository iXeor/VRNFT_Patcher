# VRNFT_Patcher 開発者ドキュメント

対象はメンテナーと上級ユーザーです。言語版は README と同様です：[**日本語**](DEVELOPMENT.md) / [中文](DEVELOPMENT.zh.md) / [English](DEVELOPMENT.en.md)。

## 1. リポジトリ構成

```text
Editor/NativeFaceTrackingPlugin.cs  Editor UI、インターフェース、Registry、Profile 読込、Patch 実装
Editor/TrackingToggleBuilder.cs     共通 4 スイッチのメニュー/パラメータ/FX レイヤービルダー
Editor/Characters/Nokua/            Nokua 専用 Adapter + 旧 NokuaNativeFT インストーラー
Editor/Common/Icons/                予備のスイッチメニュー用アイコン
Editor/Characters/<Model>/Icons/     モデル別スイッチメニュー用アイコン
Profiles/<Model>.json                モデル Profile（102 FaceTrackingKey → Body Blendshape）
Preview.jpg                          README 表情プレビュー
tools/build_unitypackage.py          Unity を起動せず .unitypackage を生成
tools/TextureImporter.template.txt   テクスチャ用 .meta 生成テンプレート
docs/                                三言語の開発者文書
skills/avatar-adaptation/            アバター適応 Skill
legacy/NokuaNativeFT/                旧 Nokua 専用インストーラー（アーカイブ、新パッケージ外）
```

`.github/workflows/release.yml` は `v*` タグまたはバージョン手動入力で実行され、`tools/build_unitypackage.py` で `VRNFT_Patcher-v<version>.unitypackage` と `SHA256SUMS.txt` を生成して GitHub Release に公開します。

## 2. 主要型（名前空間 `VRNFT_Patcher`）

- `IFaceTrackingAdapter`: `Id`、`DisplayName`、`CanPatch(GameObject)`、`Patch(GameObject)`。引数なしコンストラクターを持つ実装は `TypeCache` で自動検出され、`FaceTrackingAdapters.Resolve` が自動選択します（ウィンドウに Adapter 下拉はありません）。
- `ISceneFaceTrackingAdapter : IFaceTrackingAdapter`: Hierarchy のシーンインスタンス用 `PatchScene(GameObject)` を追加。
- `IFaceTrackingShapeProfile`: `Id`、`CanHandle(prefabName, shapeNames)`、`Choose(faceTrackingKey, shapeNames)`。
- `JsonFileShapeProfile`: `Assets/39milli/VRNFT_Patcher/Profiles/*.json` を読むデータ型 Profile。
- `NameHeuristicProfile`: 名前ベースのフォールバック。
- `GenericFaceTrackingAdapter`: 既定のアダプターで、`IFaceTrackingAdapter` と `ISceneFaceTrackingAdapter` を実装。3 つのマッピングセットを書き込み、`TrackingToggleBuilder` を呼び出します。
- `TrackingToggleBuilder`: 4 つのスイッチメニュー・パラメータ・FX レイヤーを生成する共通ビルダー。 `iconSet` は `Editor/Characters/<set>/Icons/` を選び、無い場合は `Editor/Common/Icons/` にフォールバックします。 さらに `EnableGesturePriority` を呼び出し、元 FX レイヤーの後・スイッチレイヤーの前に `VRNFT Face Tracking Priority` を追加します。`VRNFT_FacialExpressionsDisabled` が true の間、ニュートラルクリップが元のジェスチャー駆動 Blendshape カーブを既定値へ戻します。Face Tracking と競合する形態には `NativeFT_Tracking_*` コピーを使用します。 また対象のジェスチャー表情レイヤーの AnyState トランジションに同じパラメーターの反条件を追加し、無効化用の空ステートを設けます。 JSON に任意の `recipes` を追加できます。例：`"TongueOut": "shapeA*0.6+shapeB*0.4"`。Patch 時に `NativeFT_Composite_<Key>` 専用 Blendshape（重み付き頂点差分合成、100% フレーム）を生成します。
- `FaceTrackingAdapters.Resolve(GameObject)`: ドロップされた対象から Adapter を自動選択（専用 Adapter 優先、その他は汎用）。ウィンドウに Adapter 下拉はありません。
- `VRNFT_PatcherWindow`: メニュー `39milli/VRNFT_Patcher/Patch Avatar...` の EditorWindow。

### Profile 選択順序

1. `IFaceTrackingShapeProfile` のコード実装（`TypeCache`）。
2. `Profiles/*.json` の `match` 文字列と Prefab/インスタンス名を大文字小文字を無視して部分一致。
3. 名前が一致しない場合（シーン上で改名されたアバター等）は Body 形状の語彙で採点し、Profile のマップ先が `shapeNames` に含まれる個数が最大で 5 以上なら採用。
4. それ以外は `NameHeuristicProfile`、未一致キーはゼロ変位の `NativeFT_NoOp`。

## 3. Patch 処理

> **Nokua 専用 Adapter**: `Editor/Characters/Nokua/NokuaAdapter.cs` が `IFaceTrackingAdapter` と `ISceneFaceTrackingAdapter` を実装します。Nokua の元 Prefab をドラッグすると自動選択され（手動切替不要）、`NokuaLegacyInstaller.cs`（旧 NokuaNativeFT の処理）を呼びます：928-shape 生成メッシュ、FX/メニュー/パラメータ、`Generated/Nokua_FT.prefab` / `Nokua_Petit_FT.prefab` を生成し、`Nokua_normal.unity` / `Nokua_Petit.unity` を更新します。通常の JSON Profile ではありません。`Profiles/Nokua.json` は旧生成 928-shape `Nokua_FT` 用の 102 キー Profile です。

### Project の Prefab 素材

`GenericFaceTrackingAdapter.Patch(prefab)`:

1. `AssetDatabase.GetAssetPath(prefab)` で `.prefab` パスを取得。
2. `PrefabUtility.LoadPrefabContents` で読み込み、`VRCAvatarDescriptor` と最も多くの Blendshape を持つ `SkinnedMeshRenderer`（通常 `Body`）を取得。
3. Mesh を複製し、ゼロ変位の `NativeFT_NoOp` を追加して `Patched/<name>_NativeFT_Mesh.asset` として保存。
4. Descriptor に設定：`enableFaceTracking`、`useAllTrackingKeys`、`enableEyeLook`、`eyeGazeMode=FaceTracking`、`eyelidType=FaceTracking`、`faceTrackingMeshes=[Body]`。`faceTrackingBlendshapesSetList` は 3 セット（重み 1）を書き込みます：`NativeFT_Eye_R`（右目キー）、`NativeFT_Eye_L`（左目キー）、`NativeFT_Mouth`（その他）。各セットに該当キーだけを入れ、multiplier は全て 1。
   - 保存前に `TrackingToggleBuilder.Install` を呼び出し、FX・Expressions Menu・Expression Parameters を `Patched/<name>_*.asset` にコピー。Bool パラメータ `VRNFT_Enable` / `VRNFT_EyeEnable` / `VRNFT_MouthEnable` / `VRNFT_FacialExpressionsDisabled`（既定 true・保存・同期）を追加し、4 項目の `Face Tracking` サブメニューを生成（元ルートが 8 項目満杯なら `Avatar Menus` + `Face Tracking` の wrapper ルートを作成）。`VRCAnimatorFaceTrackingBlendshapesSet` でセット重みを切り替える FX レイヤー `VRNFT Eye Tracking Switch` / `VRNFT Mouth Tracking Switch` / `VRNFT Face Tracking Switch` を追加します。
5. `Patched/<name>_NativeFT.prefab` と `<name>_NativeFT_Report.txt` を保存。元 Prefab は変更しません。

### シーンインスタンス

`GenericFaceTrackingAdapter.PatchScene(sceneInstance)`:

1. 名前、親、兄弟順、localPosition/localRotation/localScale、activeSelf を記録。
2. `PrefabUtility.SaveAsPrefabAsset` で現在のインスタンスを `Patched/<name>_VRNFT_SceneSnapshot.prefab` にスナップショット（追加コンポーネント・子オブジェクト・override を含む）。
3. `PatchCore(snapshot, safe)` で `<name>_NativeFT.prefab` を生成。
4. 新 Prefab を `InstantiatePrefab` し、親・兄弟順・Transform・名前・有効状態を復元。
5. 旧インスタンスを `Undo.DestroyObjectImmediate` で削除し、シーンを dirty にして新インスタンスを選択。
6. 一時スナップショットを削除し、`PatchResult.SceneInstance` を返します。

> シーンインスタンスに追加したコンポーネント/子オブジェクトは新しい `_NativeFT` Prefab にベイクされます。シーン保存前に Undo 可能。シーン保存を忘れないよう案内してください。

## 4. Profile JSON 仕様

```json
{
  "id": "eku",
  "displayName": "Eku",
  "match": ["Eku", "Eku_Another"],
  "mappings": { "EyeClosedRight": "eye_wink_1_R", "EyeClosedLeft": "eye_wink_1_L" }
}
```

- `mappings` のキーは `VRCAvatarDescriptor.FaceTrackingKey` の列挙名（整数 0–101）、必ず 102 個。`Max`（102）は哨兵のため除外。
- `mappings` の値は Body Mesh 上に実在する **1 つ** の厳密な Blendshape 名（大文字小文字区別）または `null`（ヒューリスティック/NoOp）。
- 複数シェイプの重み付き合成は `"recipes": { "JawOpen": "mouth_a_big_1*0.6+mouth_a_1*0.4" }` で指定。Patch が `NativeFT_Composite_<Key>` を生成し、`amplitude` は合成全体に適用されます。
- Profile Generator では各行の「合成」ボタンから、シェイプ項ごとのシェイプ選択・重み数値欄で合成を編集でき、項の追加・削除も可能です。プレビューにも即時反映されます。

## Profile Generator

`39milli > VRNFT_Patcher > Profile Generator...` を開き、Avatar（Prefab または Scene オブジェクト）をドラッグします。102 キーそれぞれに Body のネイティブシェイプと 0–100% の `amplitude` を設定し、42 個の参照動作でリアルタイムプレビューできます。

各行の「合成」ボタンから `shapeA*0.6+shapeB*0.4` を入力すると、重み付き多シェイプ（専用生成形状）の `recipes` を編集できます。式の検証は保存時にも行われ、不正なシェイプ名や重みは保存できません。Profile は `Assets/39milli/VRNFT_Patcher/Profiles/<id>.json` に保存され、Patcher が次回から直接読み込みます。既存 JSON のインポート（ファイル選択または TextAsset ドラッグ）、多言語 UI（中文 / 日本語 / English）にも対応します。

## 5. アバター追加・細分化手順

1. VRChat SDK – Avatars 3.10.6 以上、`VRCAvatarDescriptor` ありを確認。
2. `FaceTrackingKey` の 102 規範キーを列挙（`Max` を除外）。
3. Body Mesh の Blendshape 名一覧を取得し、全 Prefab 変体で同一名か確認。
4. Unity batch で各形状の頂点変位（ルート空間 mm）を測り、方向・左右・眼瞼/口の連動を確認。
5. 1 キー 1 実在 Shape で意味的に正しいものを選択。
6. `Profiles/<Model>.json` に書き、102 キーと Shape 実在を検証してから Patch。
7. 低信頼度の近似を記録し、必要なら重み付き合成を検討。

## 6. 現在の対応と検証

| モデル | Prefab 数 | マップ | 残余低信頼度（refinement 報告） |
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

Unity 2022.3.22f1 の batch コンパイル・Patch を実施。全出力 Descriptor に 102 個の非空エントリがあり、実在 Body Blendshape を指し、`direct=102 noop=0` を確認しました。元の幾何データと報告はメンテナー環境の `E:\VRChat\vrnft_profiles\` にあります。

## 7. ビルドと公開

```powershell
python tools/build_unitypackage.py --output dist/VRNFT_Patcher-v1.0.0.unitypackage
```

- Python 標準ライブラリのみ。Unity/License 不要。
- リポジトリルートをパッケージ内 `Assets/39milli/VRNFT_Patcher/` にマップ。`.meta` はパスから決定論的に生成し、Git では追跡しない。
- `legacy/`、`skills/`、`docs/`、`.github/`、`tools/` は除外。`LICENSE`/`VERSION` は `LICENSE.md`/`VERSION.txt` として同梱。
- `v1.0.0` のようなタグを push すると同名 Release に `.unitypackage` と `SHA256SUMS.txt` が公開されます。

## 8. 既知の制限

- 各キーは単一 Blendshape のほか、`recipes` による重み付き複数形状／生成形状に対応。独立した解剖形状がないキーは引き続き近似です。
- 独立した解剖形状がないキーは近似（鼻翼、頬吸引、顎の側方/前後、舌捻転、咽喉/頸部など）。
- 全モデル全表情の VRChat クライアント上での視覚検証は未完了。幾何データと実機確認を併用してください。
