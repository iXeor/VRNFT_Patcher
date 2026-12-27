using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;

namespace VRNFT_Patcher
{
    /// <summary>
    /// Interactive authoring tool for VRNFT_Patcher JSON profiles.
    /// Drag an avatar (scene object or prefab asset), choose its native Body shape per
    /// Face Tracking reference key, set the multiplier range, inspect 42 reference poses live,
    /// then save directly into Assets/39milli/VRNFT_Patcher/Profiles.
    /// </summary>
    public class ProfileGeneratorWindow : EditorWindow
    {
        private const string ProfileDir = "Assets/39milli/VRNFT_Patcher/Profiles";
        private const int PreviewSize = 384;

        private static readonly string[] PoseNames =
        {
            "Neutral", "Smile", "Eye wide", "Eye closed", "Jaw open", "Mouth pucker",
            "Brow inner up", "Mouth frown", "Mouth wide", "Cheek puff", "Tongue out", "Lip funnel",
            "Eye squint", "Eye dilation", "Eye constrict", "Gaze up", "Gaze down", "Gaze left", "Gaze right",
            "Brow outer up", "Brow lowerer", "Brow pinch", "Cheek squint", "Cheek suck", "Nose sneer",
            "Jaw left", "Jaw right", "Jaw forward", "Jaw backward", "Jaw clench", "Mouth closed",
            "Mouth upper up", "Mouth lower down", "Lip suck upper", "Lip suck lower", "Mouth tightener",
            "Mouth press", "Mouth dimple", "Tongue up", "Tongue down", "Tongue left", "Tongue right"
        };

        private static readonly string[] PoseKeys =
        {
            "", "MouthCornerPullRight", "EyeWideRight", "EyeClosedRight+EyeClosedLeft", "JawOpen", "LipPuckerUpperRight",
            "BrowInnerUpRight", "MouthFrownRight", "MouthStretchRight", "CheekPuffRight", "TongueOut", "LipFunnelUpperRight",
            "EyeSquintRight", "EyeDilationRight", "EyeConstrictRight", "EyeLookUpRight", "EyeLookDownRight", "EyeLookOutLeft", "EyeLookOutRight",
            "BrowOuterUpRight", "BrowLowererRight", "BrowPinchRight", "CheekSquintRight", "CheekSuckRight", "NoseSneerRight",
            "JawLeft", "JawRight", "JawForward", "JawBackward", "JawClench", "MouthClosed",
            "MouthUpperUpRight", "MouthLowerDownRight", "LipSuckUpperRight", "LipSuckLowerRight", "MouthTightenerRight",
            "MouthPressRight", "MouthDimpleRight", "TongueUp", "TongueDown", "TongueLeft", "TongueRight"
        };

        private static readonly Dictionary<int, string> GroupAt = new Dictionary<int, string>
        {
            {0, "Eye look"}, {8, "Eyes"}, {18, "Brows"}, {26, "Nose and cheeks"},
            {36, "Jaw and mouth closed"}, {44, "Lips"}, {58, "Upper and lower lip"},
            {62, "Nose sneer"}, {66, "Mouth sides"}, {70, "Smile and frown"},
            {80, "Mouth raisers"}, {86, "Tongue"}, {98, "Throat and neck"}
        };

        [SerializeField] private GameObject avatar;
        [SerializeField] private int pose;

        private string[] keys;
        private string[] shapes;
        private string[] shapeOptions;
        private int[] shapeSelection;
        private float[] scales;
        private float[] previewBaseWeights;
        private int mappedCount;

        private string profileId;
        private string displayName;
        private string matchText;
        private string iconSet;
        private string importedProfileName;
        private int recipeRow = -1;
        private List<RecipeTerm> recipeTerms = new List<RecipeTerm>();
        private class RecipeTerm { public string shape = ""; public float weight = 1f; }
        private TextAsset importAsset;
        private Dictionary<string, string> recipes = new Dictionary<string, string>();
        private Vector2 scroll;
        private string validationMessage;
        private bool previewDirty;
        private int previewRepaintPasses;
        private int directKey = -1;

        private GameObject previewInstance;
        private Scene previewScene;
        private bool previewSceneValid;
        private SkinnedMeshRenderer previewBody;
        private Camera previewCamera;
        private RenderTexture previewTexture;
        private GameObject previewCameraObject;

        private static string L(string zh, string ja, string en) { return VrntfUiLanguage.T(zh, ja, en); }

        [MenuItem("39milli/VRNFT_Patcher/Profile Generator...")]
        public static void Open()
        {
            var window = GetWindow<ProfileGeneratorWindow>();
            window.titleContent = new GUIContent("VRNFT Profile Generator");
            window.minSize = new Vector2(1280, 720);
            window.Show();
        }

        private void OnEnable()
        {
            EnsureKeys();
            if (avatar != null)
            {
                // Restore editor state after a domain reload.
                var saved = avatar;
                avatar = null;
                SetAvatar(saved);
            }
        }

        private void OnDisable()
        {
            DestroyPreview();
        }

        private void EnsureKeys()
        {
            if (keys != null && keys.Length == 102) return;
            keys = Enum.GetNames(typeof(VRCAvatarDescriptor.FaceTrackingKey))
                .Where(n => n != "Max").ToArray();
            if (keys.Length != 102)
                Debug.LogError("VRNFT Profile Generator: expected 102 FaceTrackingKey names, got " + keys.Length);
            if (shapeSelection == null || shapeSelection.Length != keys.Length)
            {
                shapeSelection = new int[keys.Length];
                scales = new float[keys.Length];
                var heuristic = new NameHeuristicProfile();
                for (int i = 0; i < keys.Length; i++)
                {
                    shapeSelection[i] = 0;
                    scales[i] = TrackingLimits.For((VRCAvatarDescriptor.FaceTrackingKey)i);
                }
            }
            pose = Mathf.Clamp(pose, 0, PoseNames.Length - 1);
        }

        private void SetAvatar(GameObject value)
        {
            if (avatar == value) return;
            avatar = value;
            DestroyPreview();
            shapes = null;
            previewBody = null;
            validationMessage = null;
            if (avatar == null) return;
            EnsureKeys();

            // Use a temporary Preview Scene clone so original avatar assets / scene objects stay untouched.
            BuildPreviewClone();
            if (previewBody == null || shapes == null || shapes.Length == 0)
            {
                validationMessage = L("所选对象没有带 BlendShape 的 SkinnedMeshRenderer。", "選択したオブジェクトに BlendShape を持つ SkinnedMeshRenderer がありません。", "The selected object has no SkinnedMeshRenderer with blend shapes.");
                Return();
                return;
            }

            mappedCount = 0;
            // First try a known saved profile so existing models open with their real mapping.
            JsonFileShapeProfile existing = null;
            foreach (var p in FaceTrackingProfiles.All.OfType<JsonFileShapeProfile>())
            {
                if (p.CanHandle(avatar.name, shapes)) { existing = p; break; }
            }
            var heuristic = new NameHeuristicProfile();
            for (int i = 0; i < keys.Length; i++)
            {
                string chosen = null;
                if (existing != null) { existing.Mappings.TryGetValue(keys[i], out chosen); }
                if (string.IsNullOrEmpty(chosen) || Array.IndexOf(shapes, chosen) < 0)
                    chosen = heuristic.Choose(keys[i], shapes);
                int shapeIndex = string.IsNullOrEmpty(chosen) ? -1 : Array.IndexOf(shapes, chosen);
                shapeSelection[i] = shapeIndex + 1; // option 0 is "未选择"
                if (shapeSelection[i] > 0) mappedCount++;

                float outputScale = TrackingLimits.For((VRCAvatarDescriptor.FaceTrackingKey)i);
                float savedScale;
                if (existing != null && existing.Amplitude.TryGetValue(keys[i], out savedScale)) outputScale = savedScale;
                scales[i] = Mathf.Clamp01(outputScale);
            }

            profileId = existing != null && !string.IsNullOrEmpty(existing.Id) ? existing.Id : SanitizeId(avatar.name);
            displayName = existing != null && !string.IsNullOrEmpty(existing.DisplayName) ? existing.DisplayName : avatar.name;
            matchText = existing != null && existing.Match != null && existing.Match.Length > 0
                ? string.Join(", ", existing.Match) : avatar.name;
            iconSet = existing != null ? existing.IconSet : "";
            recipes = existing != null ? new Dictionary<string, string>(existing.Recipes) : new Dictionary<string, string>();
            recipeRow = -1; recipeTerms.Clear();
            importedProfileName = existing != null ? existing.Id : "";
            directKey = -1;
            previewDirty = true;
            Repaint();
        }

        /// <summary>Import any existing VRNFT JSON Profile into the editor for the current avatar.</summary>
        private void ImportProfileFile(string path)
        {
            try
            {
                var imported = JsonFileShapeProfile.Load(path);
                if (imported.Mappings == null || imported.Mappings.Count == 0)
                {
                    validationMessage = L("导入失败：该 JSON 不包含 mappings。", "インポート失敗：この JSON に mappings がありません。", "Import failed: this JSON contains no mappings.");
                    return;
                }
                profileId = string.IsNullOrEmpty(imported.Id) ? SanitizeId(Path.GetFileNameWithoutExtension(path)) : imported.Id;
                displayName = string.IsNullOrEmpty(imported.DisplayName) ? profileId : imported.DisplayName;
                matchText = imported.Match != null && imported.Match.Length > 0 ? string.Join(", ", imported.Match) : avatar.name;
                iconSet = imported.IconSet ?? "";
                recipes = new Dictionary<string, string>(imported.Recipes ?? new Dictionary<string, string>());
                recipeRow = -1; recipeTerms.Clear();
                importedProfileName = Path.GetFileName(path);

                int missing = 0;
                for (int i = 0; i < keys.Length; i++)
                {
                    string target;
                    if (imported.Mappings.TryGetValue(keys[i], out target) && !string.IsNullOrEmpty(target))
                    {
                        int idx = Array.IndexOf(shapes, target);
                        shapeSelection[i] = idx >= 0 ? idx + 1 : 0;
                        if (idx < 0 && !(recipes.ContainsKey(keys[i]) && ValidateRecipe(recipes[keys[i]]) == null)) missing++;
                    }
                    else shapeSelection[i] = 0;

                    float value;
                    scales[i] = imported.Amplitude.TryGetValue(keys[i], out value)
                        ? Mathf.Clamp01(value)
                        : TrackingLimits.For((VRCAvatarDescriptor.FaceTrackingKey)i);
                }
                NodeCount();
                directKey = -1;
                previewDirty = true;
                previewRepaintPasses = 0;
                validationMessage = missing > 0
                    ? string.Format(L("已导入 {0}，但有 {1} 个映射形态不在当前 Body，对应行已设为未选择，请手动修正。", "{0} をインポートしましたが、{1} 個のマップ先シェイプが現在の Body にありません。該当行は未選択にしました。修正してください。", "Imported {0}, but {1} mapped shapes are missing on this Body. Those rows were cleared; please fix them."), importedProfileName, missing)
                    : string.Format(L("已导入 {0}（{1} / {2} 映射）。", "{0} をインポートしました（{1} / {2} マップ）。", "Imported {0} ({1} / {2} mapped)."), importedProfileName, mappedCount, keys.Length);
                Repaint();
                EditorApplication.QueuePlayerLoopUpdate();
                EditorApplication.delayCall += Repaint;
            }
            catch (Exception ex)
            {
                validationMessage = L("导入 JSON 失败：", "JSON のインポートに失敗しました: ", "JSON import failed: ") + ex.Message;
            }
        }

        private void Return() { }

        private static string SanitizeId(string value)
        {
            var sb = new StringBuilder();
            foreach (char c in (value ?? "profile").ToLowerInvariant())
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.Length == 0 ? "profile" : sb.ToString();
        }

        private void CreatePreviewInstance()
        {
            // A PreviewScene does not invalidate SkinnedMeshRenderer skinning when only
            // SetBlendShapeWeight is called. Re-instantiating the temporary clone guarantees
            // the camera really renders the new pose; the original avatar is never touched.
            if (previewInstance != null) DestroyImmediate(previewInstance);
            previewInstance = Instantiate(avatar);
            // Keep the clone as a hidden, non-saved object in the current scene. Unity's
            // dedicated PreviewScene does not refresh SkinnedMeshRenderer skinning between renders,
            // so use a normal scene + a dedicated culling layer instead.
            foreach (var tr in previewInstance.GetComponentsInChildren<Transform>(true)) { tr.gameObject.hideFlags = HideFlags.HideAndDontSave; tr.gameObject.layer = 31; }
            foreach (var animator in previewInstance.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var audioSource in previewInstance.GetComponentsInChildren<AudioSource>(true)) audioSource.enabled = false;

            previewBody = previewInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(s => s.sharedMesh != null)
                .OrderByDescending(s => s.sharedMesh.blendShapeCount).FirstOrDefault();
            if (previewBody == null) return;
            previewBaseWeights = new float[previewBody.sharedMesh.blendShapeCount];
            for (int i = 0; i < previewBaseWeights.Length; i++) previewBaseWeights[i] = previewBody.GetBlendShapeWeight(i);
        }

        private void BuildPreviewClone()
        {
            previewSceneValid = true;
            CreatePreviewInstance();
            if (previewBody == null) return;
            shapes = new string[previewBody.sharedMesh.blendShapeCount];
            for (int i = 0; i < shapes.Length; i++) shapes[i] = previewBody.sharedMesh.GetBlendShapeName(i);
            shapeOptions = new[] { "<" + L("未选择", "未選択", "Not selected") + ">" }.Concat(shapes).ToArray();

            // Small dedicated preview scene lighting, matching the shipped Preview.jpg rendering.
            previewCameraObject = new GameObject("VRNFT Profile Preview Camera");
            previewCameraObject.hideFlags = HideFlags.HideAndDontSave;
            previewCameraObject.layer = 31;
            previewCamera = previewCameraObject.AddComponent<Camera>();
            previewCamera.cullingMask = 1 << 31;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(.086f, .09f, .102f, 1f);
            previewCamera.fieldOfView = 26f;
            previewCamera.nearClipPlane = .01f;
            previewCamera.farClipPlane = 20f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = true;
            previewTexture = new RenderTexture(PreviewSize, PreviewSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            previewTexture.antiAliasing = 4;
            previewCamera.targetTexture = previewTexture;

            var lightNames = new[] { "Key", "Fill", "Rim", "Bounce" };
            var intensities = new[] { 1.15f, .55f, .35f, .25f };
            var colors = new[] { new Color(1f, .96f, .9f), new Color(.8f, .9f, 1f), Color.white, new Color(1f, .9f, .82f) };
            var rotations = new[] { new Vector3(18, 160, 0), new Vector3(8, 210, 0), new Vector3(12, 10, 0), new Vector3(-12, 180, 0) };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("VRNFT Preview " + lightNames[i]);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.layer = 31;
                go.transform.SetParent(previewCameraObject.transform, false);
                var light = go.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = colors[i];
                light.intensity = intensities[i];
                light.shadows = LightShadows.None;
                go.transform.rotation = Quaternion.Euler(rotations[i]);
            }
        }

        private void DestroyPreview()
        {
            if (previewTexture != null)
            {
                if (previewCamera != null) previewCamera.targetTexture = null;
                DestroyImmediate(previewTexture); previewTexture = null;
            }
            if (previewInstance != null) DestroyImmediate(previewInstance);
            if (previewCameraObject != null) DestroyImmediate(previewCameraObject);
            previewSceneValid = false;
            previewInstance = null; previewCamera = null; previewCameraObject = null; previewBody = null;
        }

        private void MarkDirty()
        {
            previewDirty = true;
            previewRepaintPasses = 0;
            Repaint();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private void ApplyPreviewKey(string keyName)
        {
            int keyIndex = Array.IndexOf(keys, keyName);
            if (keyIndex < 0) return;
            string expression;
            if (recipes != null && recipes.TryGetValue(keys[keyIndex], out expression) && ValidateRecipe(expression) == null)
            {
                foreach (var raw in expression.Split('+'))
                {
                    string term = raw.Trim(); if (term.Length == 0) continue;
                    string[] parts = term.Split('*'); string shapeName = parts[0].Trim();
                    float weight = 1f; if (parts.Length > 1) float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out weight);
                    int shapeIndex = previewBody.sharedMesh.GetBlendShapeIndex(shapeName);
                    if (shapeIndex < 0) continue;
                    float w = previewBody.GetBlendShapeWeight(shapeIndex) + weight * scales[keyIndex] * 100f;
                    previewBody.SetBlendShapeWeight(shapeIndex, Mathf.Min(100f, w));
                }
                return;
            }
            int selection = shapeSelection[keyIndex];
            if (selection <= 0 || selection > shapes.Length) return;
            string directShape = shapes[selection - 1];
            int directIndex = previewBody.sharedMesh.GetBlendShapeIndex(directShape);
            if (directIndex < 0) return;
            float value = previewBody.GetBlendShapeWeight(directIndex) + scales[keyIndex] * 100f;
            previewBody.SetBlendShapeWeight(directIndex, Mathf.Min(100f, value));
        }

        private void RenderPreview()
        {
            if (previewCamera == null || previewTexture == null || previewSceneValid == false) return;
            CreatePreviewInstance();
            if (previewBody == null) return;
            for (int i = 0; i < previewBaseWeights.Length; i++) previewBody.SetBlendShapeWeight(i, previewBaseWeights[i]);
            if (directKey >= 0 && directKey < keys.Length)
            {
                ApplyPreviewKey(keys[directKey]);
            }
            else if (pose > 0 && pose < PoseKeys.Length)
            {
                foreach (var keyName in PoseKeys[pose].Split('+')) ApplyPreviewKey(keyName);
            }

            // Frame the avatar the same way as the generated Preview.jpg.
            Vector3 target;
            var descriptor = previewInstance.GetComponentInChildren<VRCAvatarDescriptor>(true);
            Transform leftEye = null, rightEye = null;
            if (descriptor != null)
            {
                var so = new SerializedObject(descriptor);
                leftEye = so.FindProperty("customEyeLookSettings.leftEye").objectReferenceValue as Transform;
                rightEye = so.FindProperty("customEyeLookSettings.rightEye").objectReferenceValue as Transform;
            }
            if (leftEye != null && rightEye != null) target = (leftEye.position + rightEye.position) * 0.5f + new Vector3(0, .03f, .03f);
            else target = previewBody.bounds.center + Vector3.up * (previewBody.bounds.extents.y * .55f);
            previewCameraObject.transform.position = target + Vector3.forward * .54f;
            previewCameraObject.transform.LookAt(target, Vector3.up);
            previewCamera.Render();
        }

        private void OnGUI()
        {
            EnsureKeys();
            VrntfUiLanguage.DrawToolbar();
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("VRNFT Profile Generator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(L("拖入 Avatar（Hierarchy 场景对象或 Prefab 资产）。这里修改的是临时预览副本，不会改动原 Avatar。生成后直接写入 Patcher 的 Profiles 目录。", "Avatar（Hierarchy のシーンオブジェクトまたは Prefab アセット）をドラッグしてください。ここでの変更は一時プレビュー用コピーにのみ適用され、元の Avatar は変更されません。生成した Profile は Patcher の Profiles フォルダへ直接保存されます。", "Drag in an Avatar (Hierarchy scene object or Prefab asset). Changes here apply only to the temporary preview clone and never modify the original avatar. Generated profiles are written directly to the Patcher Profiles folder."), MessageType.Info);
            EditorGUI.BeginChangeCheck();
            var newAvatar = (GameObject)EditorGUILayout.ObjectField(L("Avatar（拖拽对象或 Prefab）", "Avatar（ドラッグ対象 / Prefab）", "Avatar (drag object or Prefab)"), avatar, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck()) SetAvatar(newAvatar);
            if (avatar == null) { EditorGUILayout.Space(12); EditorGUILayout.LabelField(L("等待拖入 Avatar...", "Avatar のドラッグを待っています...", "Waiting for an avatar...")); return; }
            if (previewBody == null || shapes == null)
            {
                EditorGUILayout.HelpBox(validationMessage ?? L("未找到带 BlendShape 的 Body SkinnedMeshRenderer。", "BlendShape を持つ Body SkinnedMeshRenderer が見つかりません。", "No Body SkinnedMeshRenderer with blend shapes was found."), MessageType.Error);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(L("档案 ID", "プロフィール ID", "Profile ID"), GUILayout.Width(80));
            profileId = EditorGUILayout.TextField(profileId, GUILayout.Width(150));
            EditorGUILayout.LabelField(L("显示名称", "表示名", "Display Name"), GUILayout.Width(90));
            displayName = EditorGUILayout.TextField(displayName, GUILayout.Width(150));
            EditorGUILayout.LabelField(L("匹配关键词", "マッチトークン", "Match tokens"), GUILayout.Width(85));
            matchText = EditorGUILayout.TextField(matchText, GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField(L("图标集", "アイコンセット", "Icon set"), GUILayout.Width(58));
            iconSet = EditorGUILayout.TextField(iconSet, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(string.Format(L("Body: {0}    形态数: {1}    已映射: {2} / {3}", "Body: {0}    シェイプ数: {1}    マップ済み: {2} / {3}", "Body: {0}    Shapes: {1}    Mapped: {2} / {3}"), previewBody.name, shapes.Length, mappedCount, keys.Length), EditorStyles.miniLabel);
            NodeCount();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(L("导入既有 Profile JSON…", "既存 Profile JSON をインポート…", "Import existing Profile JSON..."), GUILayout.Width(210)))
            {
                string startDir = Path.GetFullPath(ProfileDir);
                string file = EditorUtility.OpenFilePanel(L("导入 VRNFT Profile JSON", "VRNFT Profile JSON をインポート", "Import VRNFT Profile JSON"), startDir, "json");
                if (!string.IsNullOrEmpty(file)) { ImportProfileFile(file); GUIUtility.ExitGUI(); }
            }
            EditorGUI.BeginChangeCheck();
            importAsset = (TextAsset)EditorGUILayout.ObjectField(importAsset, typeof(TextAsset), false, GUILayout.Width(230));
            if (EditorGUI.EndChangeCheck() && importAsset != null) { ImportProfileFile(AssetDatabase.GetAssetPath(importAsset)); importAsset = null; GUIUtility.ExitGUI(); }
            if (!string.IsNullOrEmpty(importedProfileName)) EditorGUILayout.LabelField(L("当前来源: ", "読み込み元: ", "Imported from: ") + importedProfileName, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
            if (recipes != null && recipes.Count > 0)
                EditorGUILayout.HelpBox(string.Format(L("当前有 {0} 个多形态组合（recipes）。点击对应行的“组合”按钮可编辑，Patch 时会生成专用 NativeFT_Composite_<Key> 形态。", "現在 {0} 個の複数シェイプ合成（recipes）があります。該当行の「合成」ボタンで編集でき、Patch 時に専用の NativeFT_Composite_<Key> シェイプを生成します。", "There are {0} multi-shape combinations (recipes). Use the Combine button on a row to edit it; the Patch generates dedicated NativeFT_Composite_<Key> shapes."), recipes.Count), MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(position.width - 430));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(L("自动补全缺失键（名称匹配）", "不足キーを自動補完（名前一致）", "Auto-fill missing keys (name match)"), GUILayout.Width(220)))
            {
                var heuristic = new NameHeuristicProfile();
                for (int i = 0; i < keys.Length; i++)
                {
                    if (shapeSelection[i] > 0) continue;
                    string chosen = heuristic.Choose(keys[i], shapes);
                    if (!string.IsNullOrEmpty(chosen)) shapeSelection[i] = Array.IndexOf(shapes, chosen) + 1;
                }
                MarkDirty();
            }
            if (GUILayout.Button(L("重置缩放为全局上限", "スケールを全体上限にリセット", "Reset scales to global limits"), GUILayout.Width(200)))
            {
                for (int i = 0; i < keys.Length; i++) scales[i] = TrackingLimits.For((VRCAvatarDescriptor.FaceTrackingKey)i);
                MarkDirty();
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(L("保存 Profile", "Profile を保存", "Save Profile"), GUILayout.Width(130))) SaveProfile();
            EditorGUILayout.EndHorizontal();

            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(540));
            for (int i = 0; i < keys.Length; i++)
            {
                string label;
                if (GroupAt.TryGetValue(i, out label))
                    EditorGUILayout.LabelField(GroupLabel(label), EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(VrntfKeyLabels.Label(keys[i]), GUILayout.Width(310));
                bool hasRecipe = recipes != null && recipes.ContainsKey(keys[i]);
                if (GUILayout.Button(hasRecipe ? "★" : L("组合", "合成", "Combine"), GUILayout.Width(58)))
                {
                    recipeRow = i;
                    recipeTerms = hasRecipe ? ParseRecipe(recipes[keys[i]]) : new List<RecipeTerm>();
                    if (recipeTerms.Count == 0 && shapeSelection[i] > 0)
                        recipeTerms.Add(new RecipeTerm { shape = shapes[shapeSelection[i] - 1], weight = 1f });
                }
                int newSel = EditorGUILayout.Popup(shapeSelection[i], shapeOptions, GUILayout.Width(205));
                if (newSel != shapeSelection[i])
                {
                    if ((shapeSelection[i] > 0) != (newSel > 0)) mappedCount += newSel > 0 ? 1 : -1;
                    shapeSelection[i] = newSel;
                    directKey = i;
                    MarkDirty();
                }
                float newScale = EditorGUILayout.Slider(scales[i], 0f, 1f, GUILayout.Width(160));
                if (Mathf.Abs(newScale - scales[i]) > 0.00001f) { scales[i] = newScale; directKey = i; MarkDirty(); }
                EditorGUILayout.LabelField(Mathf.RoundToInt(scales[i] * 100f) + "%", GUILayout.Width(45));
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.Width(390));
            EditorGUILayout.LabelField(L("预览（42 个参考动作）", "プレビュー（42 参照動作）", "Preview (42 reference poses)"), EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            pose = EditorGUILayout.Popup(L("参考动作", "参照動作", "Reference pose"), pose, PoseNames);
            if (EditorGUI.EndChangeCheck()) { directKey = -1; MarkDirty(); }
            if (directKey >= 0) EditorGUILayout.LabelField(L("当前直接预览键: ", "直接プレビュー中のキー: ", "Direct preview key: ") + keys[directKey], EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(L("← 上一个", "← 前へ", "← Previous"))) { directKey = -1; pose = (pose + PoseNames.Length - 1) % PoseNames.Length; MarkDirty(); }
            if (GUILayout.Button(L("下一个 →", "次へ →", "Next →"))) { directKey = -1; pose = (pose + 1) % PoseNames.Length; MarkDirty(); }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(4);
            if (previewDirty && Event.current.type == EventType.Repaint)
            {
                RenderPreview();
                previewDirty = false;
            }
            GUILayout.Box(previewTexture != null ? (Texture)previewTexture : Texture2D.blackTexture,
                GUILayout.Width(PreviewSize), GUILayout.Height(PreviewSize));
            EditorGUILayout.HelpBox(L("修改形态键或缩放滑条后，预览会实时更新。预览按当前映射和当前缩放显示选中的参考动作。", "シェイプやスケールを変更するとプレビューがリアルタイムで更新されます。現在の mapping とスケールで選択中の参照動作を表示します。", "Changing a shape or scale slider updates the preview live using the current mapping and scales."), MessageType.None);
            if (recipeRow >= 0 && recipeRow < keys.Length)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField(L("多形态组合 / 专用形态", "複数シェイプ合成 / 専用シェイプ", "Multi-shape combination / generated shape"), EditorStyles.boldLabel);
                EditorGUILayout.LabelField(VrntfKeyLabels.Label(keys[recipeRow]), EditorStyles.miniLabel);
                for (int ti = 0; ti < recipeTerms.Count; ti++)
                {
                    var term = recipeTerms[ti];
                    EditorGUILayout.BeginHorizontal();
                    int current = Array.IndexOf(shapes, term.shape) + 1;
                    int newShape = EditorGUILayout.Popup(current, shapeOptions, GUILayout.Width(205));
                    bool changed = false;
                    if (newShape != current) { term.shape = newShape > 0 ? shapes[newShape - 1] : ""; changed = true; }
                    EditorGUILayout.LabelField(L("权重", "重み", "Weight"), GUILayout.Width(42));
                    float newWeight = EditorGUILayout.FloatField(term.weight, GUILayout.Width(70));
                    if (Mathf.Abs(newWeight - term.weight) > 0.00001f) { term.weight = Mathf.Max(0f, newWeight); changed = true; }
                    if (GUILayout.Button("×", GUILayout.Width(28))) { recipeTerms.RemoveAt(ti); ti--; changed = true; }
                    EditorGUILayout.EndHorizontal();
                    if (changed) ApplyRecipeTerms();
                }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(L("添加形态", "シェイプを追加", "Add shape"), GUILayout.Width(110)))
                {
                    string initial = shapeSelection[recipeRow] > 0 ? shapes[shapeSelection[recipeRow] - 1] : (shapes.Length > 0 ? shapes[0] : "");
                    recipeTerms.Add(new RecipeTerm { shape = initial, weight = 0.2f });
                    ApplyRecipeTerms();
                }
                if (GUILayout.Button(L("追加当前形态", "選択シェイプを追加", "Append selected shape"), GUILayout.Width(150)))
                {
                    if (shapeSelection[recipeRow] > 0)
                    {
                        recipeTerms.Add(new RecipeTerm { shape = shapes[shapeSelection[recipeRow] - 1], weight = 0.2f });
                        ApplyRecipeTerms();
                    }
                }
                if (GUILayout.Button(L("清除组合", "合成を削除", "Clear combination"), GUILayout.Width(100)))
                {
                    if (recipes != null) recipes.Remove(keys[recipeRow]);
                    recipeTerms.Clear(); validationMessage = null; NodeCount(); MarkDirty();
                }
                EditorGUILayout.EndHorizontal();
                if (recipeTerms.Count > 0) EditorGUILayout.LabelField(BuildRecipeExpression(), EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.HelpBox(L("每个形态项可单独修改形态键与权重；权重会直接写入 recipes 表达式。保存后 Patch 生成专用 NativeFT_Composite_<Key> 形态，并立即更新预览。", "各シェイプのシェイプキーと重みを個別に編集できます。重みは recipes 式へ直接書き込まれ、保存後の Patch で専用 NativeFT_Composite_<Key> シェイプが生成され、プレビューも即時更新されます。", "Edit each shape key and its weight independently. Weights are written directly into the recipes expression; Patch generates NativeFT_Composite_<Key> and the preview updates immediately."), MessageType.None);
                string draftError = recipeTerms.Count > 0 ? ValidateRecipe(BuildRecipeExpression()) : null;
                if (draftError != null) EditorGUILayout.HelpBox(draftError, MessageType.Warning);
            }
            string path = Path.Combine(ProfileDir, SanitizeId(profileId) + ".json").Replace('\\', '/');
            EditorGUILayout.LabelField(L("输出: ", "出力: ", "Output: ") + path, EditorStyles.wordWrappedMiniLabel);
            if (!string.IsNullOrEmpty(validationMessage)) EditorGUILayout.HelpBox(validationMessage, MessageType.Warning);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        private bool IsKeyMapped(int i)
        {
            if (shapeSelection[i] > 0) return true;
            string expression;
            return recipes != null && recipes.TryGetValue(keys[i], out expression) && ValidateRecipe(expression) == null;
        }

        private void NodeCount()
        {
            int n = 0; for (int i = 0; i < shapeSelection.Length; i++) if (IsKeyMapped(i)) n++;
            mappedCount = n;
        }

        private List<RecipeTerm> ParseRecipe(string expression)
        {
            var list = new List<RecipeTerm>();
            if (string.IsNullOrWhiteSpace(expression)) return list;
            foreach (var raw in expression.Split('+'))
            {
                string term = raw.Trim(); if (term.Length == 0) continue;
                string[] parts = term.Split('*'); string shape = parts[0].Trim();
                float weight = 1f; if (parts.Length > 1) float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out weight);
                list.Add(new RecipeTerm { shape = shape, weight = weight });
            }
            return list;
        }

        private string BuildRecipeExpression()
        {
            var terms = new List<string>();
            foreach (var term in recipeTerms)
            {
                if (string.IsNullOrWhiteSpace(term.shape)) continue;
                terms.Add(term.shape.Trim() + "*" + term.weight.ToString("0.####", CultureInfo.InvariantCulture));
            }
            return string.Join("+", terms);
        }

        private void ApplyRecipeTerms()
        {
            string expression = BuildRecipeExpression();
            string error = ValidateRecipe(expression);
            if (error != null) { validationMessage = error; return; }
            recipes[keys[recipeRow]] = expression;
            validationMessage = null;
            directKey = recipeRow;
            NodeCount();
            MarkDirty();
        }

        private string ValidateRecipe(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression)) return L("组合表达式为空。", "合成式が空です。", "The combination expression is empty.");
            var terms = expression.Split('+');
            bool any = false;
            foreach (var raw in terms)
            {
                string term = raw.Trim();
                if (term.Length == 0) return L("组合表达式中有空项（多余的 +）。", "合成式に空の項があります（+ が余分です）。", "The combination expression has an empty term (extra +).");
                var parts = term.Split('*');
                if (parts.Length > 2) return L("组合表达式格式错误：每个形态只能写一次 * 权重。", "合成式の形式が不正です：各シェイプにつき * 重みは 1 回だけ記述してください。", "Invalid combination syntax: use one *weight per shape.");
                string shape = parts[0].Trim();
                if (Array.IndexOf(shapes, shape) < 0) return string.Format(L("组合表达式中的形态不存在：{0}", "合成式のシェイプが存在しません: {0}", "Shape in combination not found: {0}"), shape);
                if (parts.Length == 2)
                {
                    float weight;
                    if (!float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out weight) || weight <= 0f)
                        return L("组合权重必须是大于 0 的数字。", "合成の重みは 0 より大きい数値にしてください。", "Combination weights must be numbers greater than zero.");
                }
                any = true;
            }
            return any ? null : L("组合表达式没有有效形态。", "有効なシェイプがありません。", "The combination has no valid shape.");
        }

        private void SaveProfile()
        {
            NodeCount();
            if (recipes != null) foreach (var kv in recipes)
            {
                if (Array.IndexOf(keys, kv.Key) < 0) { validationMessage = "Unknown recipe key: " + kv.Key; return; }
                string err = ValidateRecipe(kv.Value);
                if (err != null) { validationMessage = kv.Key + ": " + err; return; }
            }
            if (mappedCount != keys.Length)
            {
                validationMessage = L("仍有 ", "未選択のキーが ", "There are still ") + (keys.Length - mappedCount) + L(" 个键未选择原生形态键；请补全后再保存。", " 個あります。すべてのキーにネイティブシェイプを選択してから保存してください。", " keys without a native shape. Select every key before saving.");
                return;
            }
            if (string.IsNullOrEmpty(profileId)) profileId = SanitizeId(avatar.name);
            var matches = matchText.Split(new[] { ',', '，', ';', '；' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            if (matches.Length == 0) matches = new[] { avatar.name };
            string path = Path.Combine(ProfileDir, SanitizeId(profileId) + ".json").Replace('\\', '/');
            if (File.Exists(path) && !EditorUtility.DisplayDialog(L("覆盖 Profile？", "Profile を上書きしますか？", "Overwrite Profile?"), path + L(" 已存在，是否覆盖？", " は既に存在します。上書きしますか？", " already exists. Overwrite?"), L("覆盖", "上書き", "Overwrite"), L("取消", "キャンセル", "Cancel"))) return;

            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"id\": \"" + Escape(SanitizeId(profileId)) + "\",");
            sb.AppendLine("  \"displayName\": \"" + Escape(string.IsNullOrEmpty(displayName) ? avatar.name : displayName) + "\",");
            sb.AppendLine("  \"match\": [" + string.Join(", ", matches.Select(m => "\"" + Escape(m) + "\"")) + "],");
            if (!string.IsNullOrEmpty(iconSet)) sb.AppendLine("  \"iconSet\": \"" + Escape(iconSet) + "\",");
            sb.AppendLine("  \"mappings\": {");
            for (int i = 0; i < keys.Length; i++)
            {
                string shapeJson = shapeSelection[i] > 0 ? "\"" + Escape(shapes[shapeSelection[i] - 1]) + "\"" : "null";
                sb.Append("    \"" + Escape(keys[i]) + "\": " + shapeJson);
                sb.AppendLine(i == keys.Length - 1 ? "" : ",");
            }
            sb.AppendLine("  },");
            sb.AppendLine("  \"amplitude\": {");
            for (int i = 0; i < keys.Length; i++)
            {
                sb.Append("    \"" + Escape(keys[i]) + "\": " + scales[i].ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine(i == keys.Length - 1 ? "" : ",");
            }
            sb.AppendLine("  }");
            if (recipes != null && recipes.Count > 0)
            {
                sb.AppendLine("  ,\"recipes\": {");
                int ri = 0;
                foreach (var kv in recipes)
                {
                    sb.Append("    \"" + Escape(kv.Key) + "\": \"" + Escape(kv.Value) + "\"");
                    sb.AppendLine(++ri == recipes.Count ? "" : ",");
                }
                sb.AppendLine("  }");
            }
            sb.AppendLine("}");
            Directory.CreateDirectory(ProfileDir);
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            validationMessage = "已保存: " + path + L("。Patcher 下次打开即可直接匹配。", "。次回 Patcher を開くと自動で使用できます。", ". The Patcher will pick it up next time it is opened.");
            EditorUtility.DisplayDialog(L("Profile 已保存", "Profile を保存しました", "Profile saved"), path + "\n\n共 " + keys.Length + " 个键；Patcher 可直接使用。", L("好", "OK", "OK"));
        }

        private static string GroupLabel(string en)
        {
            switch (en)
            {
                case "Eye look": return L("眼部转动", "視線", "Eye look");
                case "Eyes": return L("眼睛", "目", "Eyes");
                case "Brows": return L("眉毛", "眉", "Brows");
                case "Nose and cheeks": return L("鼻子与脸颊", "鼻と頬", "Nose and cheeks");
                case "Jaw and mouth closed": return L("下颌与闭嘴", "顎・口閉じ", "Jaw and mouth closed");
                case "Lips": return L("嘴唇", "唇", "Lips");
                case "Upper and lower lip": return L("上唇与下唇", "上唇・下唇", "Upper and lower lip");
                case "Nose sneer": return L("鼻子皱起", "鼻のしかめ", "Nose sneer");
                case "Mouth sides": return L("嘴角两侧", "口角", "Mouth sides");
                case "Smile and frown": return L("微笑与皱眉", "微笑み・しかめ", "Smile and frown");
                case "Mouth raisers": return L("提唇", "口角上げ", "Mouth raisers");
                case "Tongue": return L("舌头", "舌", "Tongue");
                case "Throat and neck": return L("喉咙与颈部", "喉・首", "Throat and neck");
                default: return en;
            }
        }

        private static string Escape(string value)
        {
            if (value == null) return "";
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }
    }
}
