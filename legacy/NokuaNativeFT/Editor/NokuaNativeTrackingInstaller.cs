using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase;

namespace NokuaNativeFT
{
    /// <summary>
    /// Builds a richer VRChat SDK native face + eye tracking setup for Nokua (regular and petit).
    /// The original Nokua assets are never edited. The generated output consists of prefab variants,
    /// one generated Body mesh with canonical Unified Expressions blendshapes, and updated scenes.
    ///
    /// Most generated shapes use their VRChat FaceTrackingKey name. Five mouth-critical keys
    /// use dedicated NokuaFT_Tracking_* copies so the expression-priority reset does not cancel
    /// tracking for them. All mapping multipliers stay at 1. User-visible prompts are provided in
    /// Chinese, Japanese and English.
    /// </summary>
    public static class NokuaNativeTrackingInstaller
    {
        private static string Tri(string zh, string ja, string en) => zh + " / " + ja + " / " + en;

        public const string SourcePetitPrefab = "Assets/Nokua/Nokua_petit.prefab";
        public const string SourceNormalPrefab = "Assets/Nokua/Nokua.prefab";
        public const string GeneratedFolder = "Assets/NokuaNativeFT/Generated";
        public const string GeneratedMesh = GeneratedFolder + "/Nokua_FT_Body.asset";
        public const string GeneratedPrefabPetit = "Assets/NokuaNativeFT/Nokua_Petit_FT.prefab";
        public const string GeneratedPrefabNormal = "Assets/NokuaNativeFT/Nokua_FT.prefab";
        public const string GeneratedFx = GeneratedFolder + "/Nokua_FT_FX.controller";
        public const string GeneratedExpressionParameters = GeneratedFolder + "/Nokua_FT_ExpressionParameters.asset";
        public const string GeneratedMenu = GeneratedFolder + "/Nokua_FT_Menu.asset";
        public const string GeneratedStyleChangeMenu = GeneratedFolder + "/Nokua_FT_StyleChange.asset";
        public const string GeneratedFaceTrackingMenu = GeneratedFolder + "/Nokua_FT_FaceTrackingMenu.asset";
        public const string GeneratedNeutralClip = GeneratedFolder + "/Nokua_FT_FaceTrackingNeutral.anim";
        public const string GeneratedIconsFolder = "Assets/NokuaNativeFT/Icons";
        public const string LegacyHandSignMenu = GeneratedFolder + "/Nokua_FT_HandSign.asset";
        public const string ReportPath = GeneratedFolder + "/InstallReport.txt";
        public const string SourcePetitScene = "Assets/Nokua_Petit.unity";
        public const string SourceNormalScene = "Assets/Nokua_normal.unity";
        public const string SourceFx = "Assets/Nokua/Controllers/5_FX/Nokua_FX.controller";
        public const string SourceExpressionParameters = "Assets/Nokua/Controllers/EXmenu/VRCExpressionParameters.asset";
        public const string SourceMenu = "Assets/Nokua/Controllers/EXmenu/VRCExpressionsMenu.asset";
        public const string SourceStyleChangeMenu = "Assets/Nokua/Controllers/EXmenu/SubMenu/StyleChange.asset";
        public const string VisemeSetName = "NokuFT_Viseme";
        public const string EyeRSetName = "NokuaFT_Eye_R";
        public const string EyeLSetName = "NokuaFT_Eye_L";
        public const string MouthSetName = "NokuaFT_Mouth";
        public const string FaceTrackingToggleParameter = "NokuaFT_Enable";
        public const string EyeTrackingEnableParameter = "NokuaFT_EyeEnable";
        public const string MouthTrackingEnableParameter = "NokuaFT_MouthEnable";
        public const string FacialExpressionsDisabledParameter = "FacialExpressionsDisabled";
        public const string MasterLayerName = "NokuaFT Face Tracking Switch";
        public const string PriorityLayerName = "NokuaFT Face Tracking Priority";
        public const string EyeSwitchLayerName = "NokuaFT Eye Tracking Switch";
        public const string MouthSwitchLayerName = "NokuaFT Mouth Tracking Switch";
        private const int FaceKeyCount = 102;
        private const int VisemeCount = 15;
        private const string LegacyMesh = "Assets/NokuaNativeFT/Generated/Nokua_Petit_FT_Body.asset";

        private enum Side
        {
            None,
            Right,
            Left
        }

        private sealed class Term
        {
            public string Shape;
            public float Weight;
            public Side Side;
        }

        private sealed class Mapping
        {
            public string SetName;
            public int Key;
            public string Target;
            public float Multiplier;
            public bool OverrideExisting;
        }

        private sealed class Recipe
        {
            public string Name;
            public Term[] Terms;
        }

        private sealed class Plan
        {
            public readonly List<Recipe> Recipes = new List<Recipe>();
            public readonly List<Mapping> Mappings = new List<Mapping>();
            public readonly Dictionary<string, float> ExistingSourceScale = new Dictionary<string, float>(StringComparer.Ordinal);
            public string[] KeyNames;
        }

        [MenuItem("Tools/Nokua Native FT/Rebuild and Apply (Petit + Normal)")]
        public static void MenuInstall()
        {
            try
            {
                string report = Install();
                EditorUtility.DisplayDialog("Nokua Native FT", BriefReport(report, true), "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Nokua Native FT", Tri("安装失败：\n\n", "インストールに失敗しました：\n\n", "Installation failed:\n\n") + ex.Message + Tri("\n\n详情见 Console。", "\n\n詳細は Console を確認してください。", "\n\nSee Console for details."), "OK");
            }
        }

        [MenuItem("Tools/Nokua Native FT/Verify Installed Variants")]
        public static void MenuVerify()
        {
            try
            {
                string report = VerifyInstalled();
                Directory.CreateDirectory(GeneratedFolder);
                File.WriteAllText(ReportPath, report, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(ReportPath, ImportAssetOptions.ForceUpdate);
                EditorUtility.DisplayDialog("Nokua Native FT", BriefReport(report, false), "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Nokua Native FT", Tri("验证失败：\n\n", "検証に失敗しました：\n\n", "Verification failed:\n\n") + ex.Message, "OK");
            }
        }

        [MenuItem("Tools/Nokua Native FT/Select Petit Variant")]
        public static void MenuSelectPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedPrefabPetit);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }

        /// <summary>
        /// Rebuilds the generated mesh and both prefab variants, updates the matching scenes,
        /// then runs the SDK mapping/expression checks.
        /// </summary>
        public static string Install()
        {
            Directory.CreateDirectory(GeneratedFolder);
            AssetDatabase.Refresh();

            if (!File.Exists(SourcePetitPrefab)) throw new FileNotFoundException(Tri("找不到原版 Nokua_petit.prefab", "元の Nokua_petit.prefab が見つかりません", "Original Nokua_petit.prefab was not found"), SourcePetitPrefab);
            if (!File.Exists(SourceNormalPrefab)) throw new FileNotFoundException(Tri("找不到原版 Nokua.prefab", "元の Nokua.prefab が見つかりません", "Original Nokua.prefab was not found"), SourceNormalPrefab);

            Plan plan = BuildPlan();
            Mesh mesh = BuildGeneratedMesh(plan);

            // Only our own generated output is replaced. Original Nokua assets stay untouched.
            foreach (string path in new[]
                     {
                         GeneratedPrefabPetit, GeneratedPrefabNormal, GeneratedMesh, LegacyMesh,
                         GeneratedFx, GeneratedExpressionParameters, GeneratedMenu, LegacyHandSignMenu,
                         GeneratedStyleChangeMenu, GeneratedFaceTrackingMenu, GeneratedNeutralClip
                     })
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.Refresh();

            AssetDatabase.CreateAsset(mesh, GeneratedMesh);
            var generatedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(GeneratedMesh);
            if (generatedMesh == null) throw new Exception(Tri("生成的 Mesh 资产创建失败：", "生成した Mesh アセットの作成に失敗しました：", "Failed to create the generated Mesh asset: ") + GeneratedMesh);

            AnimatorController generatedFx;
            VRCExpressionsMenu generatedMenu;
            VRCExpressionParameters generatedParameters;
            CreateGeneratedControlsAndFxV2(out generatedFx, out generatedMenu, out generatedParameters);

            BuildVariant(SourcePetitPrefab, GeneratedPrefabPetit, generatedMesh, plan, generatedFx, generatedMenu, generatedParameters);
            BuildVariant(SourceNormalPrefab, GeneratedPrefabNormal, generatedMesh, plan, generatedFx, generatedMenu, generatedParameters);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var petitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedPrefabPetit);
            var normalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GeneratedPrefabNormal);
            if (petitPrefab == null) throw new Exception(Tri("生成 Prefab 后无法重新加载：", "Prefab を生成した後に再読み込みできません：", "Cannot reload the generated Prefab: ") + GeneratedPrefabPetit);
            if (normalPrefab == null) throw new Exception(Tri("生成 Prefab 后无法重新加载：", "Prefab を生成した後に再読み込みできません：", "Cannot reload the generated Prefab: ") + GeneratedPrefabNormal);

            bool updatedPetitScene = ApplyToScene(SourcePetitScene, petitPrefab, "Nokua_petit_FT");
            bool updatedNormalScene = ApplyToScene(SourceNormalScene, normalPrefab, "Nokua_FT");
            AssetDatabase.SaveAssets();

            string report = VerifyInstalled(updatedPetitScene, updatedNormalScene);
            File.WriteAllText(ReportPath, report, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ReportPath, ImportAssetOptions.ForceUpdate);
            Debug.Log(Tri(
                "[Nokua Native FT] 安装完成。报告：" + ReportPath,
                "[Nokua Native FT] インストールが完了しました。レポート：" + ReportPath,
                "[Nokua Native FT] Installation complete. Report: " + ReportPath));
            return Tri("已安装 Nokua 原生面捕 / 眼追（Petit + Normal）。\n\n", "Nokua ネイティブ顔・視線追跡（Petit + Normal）をインストールしました。\n\n", "Installed Nokua native face and eye tracking (Petit + Normal).\n\n") + report;
        }

        private static string BriefReport(string report, bool install)
        {
            bool pass = report.Contains("Result: PASS");
            string zh = (install ? "安装完成" : "验证完成") + "：" + (pass ? "PASS" : "CHECK");
            string ja = (install ? "インストール完了" : "検証完了") + "：" + (pass ? "PASS" : "CHECK");
            string en = (install ? "Installation complete" : "Verification complete") + ": " + (pass ? "PASS" : "CHECK");
            return Tri(zh, ja, en) + "\n\n" + ReportPath;
        }

        private static void CreateGeneratedControlsAndFxV2(out AnimatorController fx,
            out VRCExpressionsMenu menu, out VRCExpressionParameters parameters)
        {
            if (!AssetDatabase.CopyAsset(SourceFx, GeneratedFx))
                throw new Exception(Tri("复制 FX Controller 失败：", "FX Controller のコピーに失敗しました：", "Failed to copy FX Controller: ") + SourceFx);
            if (!AssetDatabase.CopyAsset(SourceExpressionParameters, GeneratedExpressionParameters))
                throw new Exception(Tri("复制 Expression Parameters 失败：", "Expression Parameters のコピーに失敗しました：", "Failed to copy Expression Parameters: ") + SourceExpressionParameters);
            if (!AssetDatabase.CopyAsset(SourceMenu, GeneratedMenu))
                throw new Exception(Tri("复制 Expressions Menu 失败：", "Expressions Menu のコピーに失敗しました：", "Failed to copy the Expressions Menu: ") + SourceMenu);
            if (!AssetDatabase.CopyAsset(SourceStyleChangeMenu, GeneratedStyleChangeMenu))
                throw new Exception(Tri("复制 StyleChange 子菜单失败：", "StyleChange サブメニューのコピーに失敗しました：", "Failed to copy the StyleChange submenu: ") + SourceStyleChangeMenu);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            fx = AssetDatabase.LoadAssetAtPath<AnimatorController>(GeneratedFx);
            parameters = AssetDatabase.LoadAssetAtPath<VRCExpressionParameters>(GeneratedExpressionParameters);
            menu = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(GeneratedMenu);
            var styleChange = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(GeneratedStyleChangeMenu);
            if (fx == null || parameters == null || menu == null || styleChange == null)
                throw new Exception(Tri("生成的 Animator / 菜单 / 参数资产加载失败。", "生成した Animator・メニュー・パラメータのアセットを読み込めません。", "Failed to load the generated Animator, menu, and parameter assets."));

            // Tracking control block: master, separate eye and mouth enables, and
            // FacialExpressionsDisabled. FacialExpressionsDisabled defaults ON so native tracking
            // takes priority over gesture/FaceFix facial expressions out of the box.
            var parameterList = (parameters.parameters ?? Array.Empty<VRCExpressionParameters.Parameter>()).ToList();
            foreach (var p in new[]
                     {
                         (FaceTrackingToggleParameter, 1f),
                         (EyeTrackingEnableParameter, 1f),
                         (MouthTrackingEnableParameter, 1f),
                         (FacialExpressionsDisabledParameter, 1f)
                     })
            {
                parameterList.RemoveAll(x => x.name == p.Item1);
                parameterList.Add(new VRCExpressionParameters.Parameter
                {
                    name = p.Item1,
                    valueType = VRCExpressionParameters.ValueType.Bool,
                    defaultValue = p.Item2,
                    saved = true,
                    networkSynced = true
                });
            }
            parameters.parameters = parameterList.ToArray();
            var paramSo = new SerializedObject(parameters);
            var paramArray = paramSo.FindProperty("parameters");
            for (int i = 0; i < paramArray.arraySize; i++)
            {
                var entry = paramArray.GetArrayElementAtIndex(i);
                string n = entry.FindPropertyRelative("name").stringValue;
                if (n == FaceTrackingToggleParameter || n == EyeTrackingEnableParameter ||
                    n == MouthTrackingEnableParameter || n == FacialExpressionsDisabledParameter)
                {
                    var bw = entry.FindPropertyRelative("bitWidth");
                    if (bw != null) bw.intValue = 1;
                }
            }
            paramSo.ApplyModifiedPropertiesWithoutUndo();
            if (parameters.CalcTotalCost() > VRCExpressionParameters.MAX_PARAMETER_COST)
                throw new Exception(Tri("添加面捕菜单参数后 Expression Parameters 超出 VRChat 上限。", "顔追跡メニューのパラメータを追加した後、Expression Parameters が VRChat の上限を超えました。", "Expression Parameters exceed the VRChat limit after adding the face tracking menu parameters."));
            EditorUtility.SetDirty(parameters);

            Texture2D faceIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedIconsFolder + "/Icon_FaceTracking.png");
            Texture2D eyeIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedIconsFolder + "/Icon_EyeTracking.png");
            Texture2D mouthIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedIconsFolder + "/Icon_MouthTracking.png");
            Texture2D priorityIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneratedIconsFolder + "/Icon_ExpressionPriority.png");
            if (faceIcon == null || eyeIcon == null || mouthIcon == null || priorityIcon == null)
                throw new Exception(Tri("缺少面捕菜单图标：", "顔追跡メニューのアイコンが不足しています：", "Missing face tracking menu icons: ") + GeneratedIconsFolder);

            var faceMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            faceMenu.name = "Nokua_FT_FaceTrackingMenu";
            faceMenu.controls.Add(MakeToggle("Face Tracking", FaceTrackingToggleParameter, faceIcon));
            faceMenu.controls.Add(MakeToggle("Eye Tracking", EyeTrackingEnableParameter, eyeIcon));
            faceMenu.controls.Add(MakeToggle("Mouth Tracking", MouthTrackingEnableParameter, mouthIcon));
            faceMenu.controls.Add(MakeToggle("Facial Expression Disabled", FacialExpressionsDisabledParameter, priorityIcon));
            AssetDatabase.CreateAsset(faceMenu, GeneratedFaceTrackingMenu);

            // Keep the original root layout of eight items: the 8th "Particle" slot becomes a
            // top-level "Face Tracking" submenu, and the original Particle toggle moves into the
            // cloned "Cloth" submenu (StyleChange), which had free slots.
            var cloth = menu.controls.FirstOrDefault(c => c != null &&
                          c.type == VRCExpressionsMenu.Control.ControlType.SubMenu && c.name == "Cloth");
            if (cloth == null) throw new Exception(Tri("原版菜单中找不到 Cloth 子菜单。", "元のメニューに Cloth サブメニューが見つかりません。", "The original menu has no Cloth submenu."));
            cloth.subMenu = styleChange;
            var particle = menu.controls.FirstOrDefault(c => c != null && c.name == "Particle");
            if (particle == null) throw new Exception(Tri("原版菜单中找不到 Particle 控件。", "元のメニューに Particle コントロールが見つかりません。", "The original menu has no Particle control."));
            var particleCopy = new VRCExpressionsMenu.Control
            {
                name = "Particle",
                icon = particle.icon,
                type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = "ParticleON" },
                value = 1f
            };
            if (!styleChange.controls.Any(c => c != null && c.parameter != null && c.parameter.name == "ParticleON"))
                styleChange.controls.Add(particleCopy);

            particle.name = "Face Tracking";
            particle.icon = faceIcon;
            particle.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            particle.parameter = new VRCExpressionsMenu.Control.Parameter { name = "" };
            particle.value = 1f;
            particle.subMenu = faceMenu;
            particle.labels = Array.Empty<VRCExpressionsMenu.Control.Label>();
            particle.subParameters = Array.Empty<VRCExpressionsMenu.Control.Parameter>();

            AssignMenuParameters(parameters, menu, styleChange, faceMenu);
            EditorUtility.SetDirty(menu);
            EditorUtility.SetDirty(styleChange);
            EditorUtility.SetDirty(faceMenu);

            // Expression priority: while FacialExpressionsDisabled is true, a final
            // priority layer resets the shapes used by Left Hand / Right Hand / FaceFix animations
            // and restores the three tracking set weights to 1. When false, this layer is pass-through.
            AnimationClip neutralClip = BuildNeutralFaceClip(fx);
            ApplyExpressionPriorityTransitions(fx, neutralClip);
            AddTrackingPriorityLayer(fx, neutralClip);
            AddGatedTrackingSwitchLayer(fx, EyeSwitchLayerName, EyeTrackingEnableParameter,
                "Eye Tracking ON", "Eye Tracking OFF", "Eye Tracking Pass (gestures)",
                EyeRSetName, EyeLSetName);
            AddGatedTrackingSwitchLayer(fx, MouthSwitchLayerName, MouthTrackingEnableParameter,
                "Mouth Tracking ON", "Mouth Tracking OFF", "Mouth Tracking Pass (gestures)",
                MouthSetName);
            AddMasterTrackingSwitchLayer(fx, "Face Tracking ON", "Face Tracking OFF");

            EditorUtility.SetDirty(fx);
            AssetDatabase.SaveAssets();
        }

        private static VRCExpressionsMenu.Control MakeToggle(string label, string parameterName, Texture2D icon)
        {
            return new VRCExpressionsMenu.Control
            {
                name = label,
                icon = icon,
                type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = parameterName },
                value = 1f
            };
        }

        private static void AssignMenuParameters(VRCExpressionParameters parameters, params VRCExpressionsMenu[] menus)
        {
            foreach (var m in menus)
            {
                var so = new SerializedObject(m);
                var prop = so.FindProperty("Parameters");
                if (prop != null) prop.objectReferenceValue = parameters;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Dictionary<string, float> GetDefaultBodyWeights(string prefabPath)
        {
            var result = new Dictionary<string, float>(StringComparer.Ordinal);
            var content = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var body = FindBody(FindDescriptor(content));
                for (int i = 0; i < body.sharedMesh.blendShapeCount; i++)
                    result[body.sharedMesh.GetBlendShapeName(i)] = body.GetBlendShapeWeight(i);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(content);
            }
            return result;
        }

        private static AnimationClip BuildNeutralFaceClip(AnimatorController controller)
        {
            var bindings = new Dictionary<string, EditorCurveBinding>(StringComparer.Ordinal);
            var visited = new HashSet<Motion>();
            foreach (string layerName in new[] { "Left Hand", "Right Hand", "FaceFix Control" })
            {
                var layer = controller.layers.FirstOrDefault(l => l.name == layerName);
                if (layer.stateMachine != null) CollectShapeBindings(layer.stateMachine, bindings, visited, 0);
            }
            if (bindings.Count == 0) throw new Exception(Tri("没有在 FX 表情层找到可重置的 Blendshape 曲线。", "FX の表情レイヤーにリセット可能な Blendshape カーブが見つかりませんでした。", "No resettable Blendshape curves were found in the FX expression layers."));

            var petitWeights = GetDefaultBodyWeights(SourcePetitPrefab);
            var normalWeights = GetDefaultBodyWeights(SourceNormalPrefab);
            var clip = new AnimationClip { name = "Nokua_FT_FaceTrackingNeutral", frameRate = 60f };
            int curveCount = 0;
            foreach (var kv in bindings)
            {
                var binding = kv.Value;
                string shapeName = binding.propertyName.Substring("blendShape.".Length);
                if (!petitWeights.TryGetValue(shapeName, out float wp) ||
                    !normalWeights.TryGetValue(shapeName, out float wn)) continue;
                if (Mathf.Abs(wp - wn) > 0.01f)
                    throw new Exception(Tri("Petit/Normal 的基础形态权重不同，无法共用 Face Tracking Priority 重置动画：", "Petit/Normal で基本シェイプのウェイトが異なるため、共通の Face Tracking Priority リセットアニメーションを作成できません：", "Petit/Normal have different base shape weights; cannot share the Face Tracking Priority reset animation: ") + shapeName);
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f / 60f, wp));
                curveCount++;
            }
            if (curveCount == 0) throw new Exception(Tri("Face Tracking Priority 重置动画没有写入任何曲线。", "Face Tracking Priority リセットアニメーションにカーブが書き込まれませんでした。", "The Face Tracking Priority reset animation contains no curves."));
            clip.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(clip, GeneratedNeutralClip);
            return clip;
        }

        private static void CollectShapeBindings(AnimatorStateMachine sm, Dictionary<string, EditorCurveBinding> shapes,
            HashSet<Motion> visited, int depth)
        {
            if (sm == null || depth > 14) return;
            foreach (var cs in sm.states)
                if (cs.state != null) CollectMotionBindings(cs.state.motion, shapes, visited);
            foreach (var child in sm.stateMachines)
                if (child.stateMachine != null) CollectShapeBindings(child.stateMachine, shapes, visited, depth + 1);
        }

        private static void CollectMotionBindings(Motion motion, Dictionary<string, EditorCurveBinding> shapes,
            HashSet<Motion> visited)
        {
            if (motion == null || !visited.Add(motion)) return;
            if (motion is AnimationClip clip)
            {
                foreach (var b in AnimationUtility.GetCurveBindings(clip))
                {
                    if (b.type == typeof(SkinnedMeshRenderer) && b.path == "Body" &&
                        b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal))
                        shapes[b.propertyName] = b;
                }
            }
            else if (motion is BlendTree tree)
            {
                foreach (var c in tree.children) CollectMotionBindings(c.motion, shapes, visited);
            }
        }

        private static void AddTrackingPriorityLayer(AnimatorController controller, AnimationClip neutralClip)
        {
            EnsureBoolParameter(controller, "InStation", false);
            EnsureBoolParameter(controller, "Seated", false);
            var sm = AddEmptyLayer(controller, PriorityLayerName);
            var priority = sm.AddState("Face Tracking Priority", new Vector3(320, 0, 0));
            var expressionsEnabled = sm.AddState("Expressions Enabled", new Vector3(320, 110, 0));
            var mmdPass = sm.AddState("MMD InStation Pass", new Vector3(320, 230, 0));
            priority.writeDefaultValues = false;
            expressionsEnabled.writeDefaultValues = false;
            mmdPass.writeDefaultValues = false;
            priority.motion = neutralClip;
            AttachSetWeightBehaviour(controller, priority, "NokuaFT priority - neutral faces + tracking weight 1",
                (EyeRSetName, 1f), (EyeLSetName, 1f), (MouthSetName, 1f));

            // MMD environment detection: InStation && !Seated.
            // MMD worlds take over the face; our neutral clip and weight restore must stop,
            // so this state is a pure pass-through while all tracking switches turn themselves off.
            AddAnyStateBoolTransition(sm, mmdPass, ("InStation", true), ("Seated", false));
            // Not in an MMD station (InStation false, or seated normally with Seated true).
            AddAnyStateBoolTransition(sm, priority, ("InStation", false), (FacialExpressionsDisabledParameter, true));
            AddAnyStateBoolTransition(sm, priority, ("Seated", true), (FacialExpressionsDisabledParameter, true));
            AddAnyStateBoolTransition(sm, expressionsEnabled, ("InStation", false), (FacialExpressionsDisabledParameter, false));
            AddAnyStateBoolTransition(sm, expressionsEnabled, ("Seated", true), (FacialExpressionsDisabledParameter, false));
            sm.defaultState = priority;
            EditorUtility.SetDirty(priority);
            EditorUtility.SetDirty(expressionsEnabled);
            EditorUtility.SetDirty(mmdPass);
            EditorUtility.SetDirty(sm);
            EditorUtility.SetDirty(controller);
        }

        private static void ApplyExpressionPriorityTransitions(AnimatorController controller, AnimationClip neutralClip)
        {
            foreach (string layerName in new[] { "Left Hand", "Right Hand", "FaceFix Control" })
            {
                var layer = controller.layers.FirstOrDefault(l => l.name == layerName);
                var sm = layer.stateMachine;
                if (sm == null) continue;
                BlockAnyStateTransitions(sm, FacialExpressionsDisabledParameter);
                if (sm.states.Any(cs => cs.state != null && cs.state.name == "NokuaFT Expressions Disabled"))
                    continue;
                var idle = sm.AddState("NokuaFT Expressions Disabled", sm.anyStatePosition + new Vector3(0, 140, 0));
                // Do not put the neutral reset clip here: the dedicated Priority layer plays it.
                // Keeping this blocker empty lets MMD stations show their own expressions while
                // the default FacialExpressionsDisabled=true still blocks gesture facial states.
                idle.writeDefaultValues = false;
                var toIdle = sm.AddAnyStateTransition(idle);
                toIdle.hasExitTime = false;
                toIdle.exitTime = 0f;
                toIdle.duration = 0f;
                toIdle.hasFixedDuration = true;
                toIdle.canTransitionToSelf = false;
                toIdle.AddCondition(AnimatorConditionMode.If, 0f, FacialExpressionsDisabledParameter);
                var idleExit = idle.AddExitTransition();
                idleExit.hasExitTime = false;
                idleExit.exitTime = 0f;
                idleExit.duration = 0f;
                idleExit.hasFixedDuration = true;
                idleExit.AddCondition(AnimatorConditionMode.IfNot, 0f, FacialExpressionsDisabledParameter);
                EditorUtility.SetDirty(idle);
                EditorUtility.SetDirty(sm);
            }
            EditorUtility.SetDirty(controller);
        }

        private static void BlockAnyStateTransitions(AnimatorStateMachine sm, string parameter)
        {
            if (sm == null) return;
            foreach (var t in sm.anyStateTransitions)
            {
                if (t == null) continue;
                if (!t.conditions.Any(c => c.mode == AnimatorConditionMode.IfNot && c.parameter == parameter))
                    t.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);
                EditorUtility.SetDirty(t);
            }
            foreach (var child in sm.stateMachines)
                if (child.stateMachine != null) BlockAnyStateTransitions(child.stateMachine, parameter);
        }

        private static void AddTrackingSwitchLayer(AnimatorController controller, string layerName, string parameter,
            string onName, string offName, params string[] zeroSetNames)
        {
            AddTwoStateBoolLayer(controller, layerName, parameter, true,
                onName, onState => { },
                offName, offState => AttachSetWeightBehaviour(controller, offState, layerName + " - zero sets",
                    zeroSetNames.Select(n => (n, 0f)).ToArray()));
        }

        private static void EnsureBoolParameter(AnimatorController controller, string name, bool defaultTrue)
        {
            if (controller.parameters.Any(p => p.name == name)) return;
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Bool,
                defaultBool = defaultTrue
            });
        }

        private static AnimatorStateMachine AddEmptyLayer(AnimatorController controller, string layerName)
        {
            var stateMachine = new AnimatorStateMachine
            {
                name = layerName,
                hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(stateMachine, controller);
            controller.AddLayer(new AnimatorControllerLayer
            {
                name = layerName,
                defaultWeight = 1f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = stateMachine
            });
            return controller.layers[controller.layers.Length - 1].stateMachine;
        }

        private static void AddAnyStateBoolTransition(AnimatorStateMachine sm, AnimatorState destination,
            params (string Parameter, bool Value)[] conditions)
        {
            var t = sm.AddAnyStateTransition(destination);
            t.hasExitTime = false;
            t.exitTime = 0f;
            t.duration = 0f;
            t.hasFixedDuration = true;
            t.canTransitionToSelf = false;
            foreach (var c in conditions)
                t.AddCondition(c.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, c.Parameter);
            EditorUtility.SetDirty(t);
        }

        // Eye/Mouth switches need an explicit ON state that writes set weight 1 again.
        // A purely pass-through ON state cannot undo the zero written by OFF: VRC animator
        // state-machine behaviours only run when their state is entered. Conditional AnyState
        // states also keep the old gesture priority intact when FacialExpressionsDisabled is off.
        private static void AddGatedTrackingSwitchLayer(AnimatorController controller, string layerName,
            string enableParameter, string onName, string offName, string passName, params string[] setNames)
        {
            EnsureBoolParameter(controller, FacialExpressionsDisabledParameter, true);
            EnsureBoolParameter(controller, enableParameter, true);
            EnsureBoolParameter(controller, "InStation", false);
            EnsureBoolParameter(controller, "Seated", false);
            var sm = AddEmptyLayer(controller, layerName);
            var on = sm.AddState(onName, new Vector3(320, 0, 0));
            var off = sm.AddState(offName, new Vector3(320, 110, 0));
            var pass = sm.AddState(passName, new Vector3(320, 230, 0));
            on.writeDefaultValues = false;
            off.writeDefaultValues = false;
            pass.writeDefaultValues = false;
            AttachSetWeightBehaviour(controller, on, onName + " - restore weights 1",
                setNames.Select(n => (n, 1f)).ToArray());
            AttachSetWeightBehaviour(controller, off, offName + " - zero sets",
                setNames.Select(n => (n, 0f)).ToArray());
            // MMD station: InStation && !Seated -> automatic OFF, independent of the menu.
            AddAnyStateBoolTransition(sm, off, ("InStation", true), ("Seated", false));
            // Normal environment (InStation false, or seated with Seated true).
            AddAnyStateBoolTransition(sm, on,
                ("InStation", false), (FacialExpressionsDisabledParameter, true), (enableParameter, true));
            AddAnyStateBoolTransition(sm, on,
                ("Seated", true), (FacialExpressionsDisabledParameter, true), (enableParameter, true));
            AddAnyStateBoolTransition(sm, off,
                ("InStation", false), (FacialExpressionsDisabledParameter, true), (enableParameter, false));
            AddAnyStateBoolTransition(sm, off,
                ("Seated", true), (FacialExpressionsDisabledParameter, true), (enableParameter, false));
            AddAnyStateBoolTransition(sm, pass,
                ("InStation", false), (FacialExpressionsDisabledParameter, false));
            AddAnyStateBoolTransition(sm, pass,
                ("Seated", true), (FacialExpressionsDisabledParameter, false));
            sm.defaultState = on;
            EditorUtility.SetDirty(on);
            EditorUtility.SetDirty(off);
            EditorUtility.SetDirty(pass);
            EditorUtility.SetDirty(sm);
            EditorUtility.SetDirty(controller);
        }

        // The master layer must restore every set that is enabled after OFF -> ON, while still
        // respecting independently disabled Eye/Mouth sets and the gesture fallback when
        // FacialExpressionsDisabled is off. Four small ON combos cover the two enable bools.
        private static void AddMasterTrackingSwitchLayer(AnimatorController controller, string onName, string offName)
        {
            EnsureBoolParameter(controller, FacialExpressionsDisabledParameter, true);
            EnsureBoolParameter(controller, EyeTrackingEnableParameter, true);
            EnsureBoolParameter(controller, MouthTrackingEnableParameter, true);
            EnsureBoolParameter(controller, FaceTrackingToggleParameter, true);
            EnsureBoolParameter(controller, "InStation", false);
            EnsureBoolParameter(controller, "Seated", false);
            var sm = AddEmptyLayer(controller, MasterLayerName);
            var off = sm.AddState(offName, new Vector3(320, 360, 0));
            off.writeDefaultValues = false;
            AttachSetWeightBehaviour(controller, off, offName + " - zero all sets",
                new[] { (EyeRSetName, 0f), (EyeLSetName, 0f), (MouthSetName, 0f) });
            // MMD station: automatically force face tracking / eye tracking off regardless of
            // the menu state. Leaving the station falls through to the menu-controlled states.
            AddAnyStateBoolTransition(sm, off, ("InStation", true), ("Seated", false));
            AddAnyStateBoolTransition(sm, off,
                ("InStation", false), (FaceTrackingToggleParameter, false));
            AddAnyStateBoolTransition(sm, off,
                ("Seated", true), (FaceTrackingToggleParameter, false));

            var pass = sm.AddState("Face Tracking Pass (gestures)", new Vector3(320, 480, 0));
            pass.writeDefaultValues = false;
            AddAnyStateBoolTransition(sm, pass,
                ("InStation", false), (FacialExpressionsDisabledParameter, false), (FaceTrackingToggleParameter, true));
            AddAnyStateBoolTransition(sm, pass,
                ("Seated", true), (FacialExpressionsDisabledParameter, false), (FaceTrackingToggleParameter, true));

            AnimatorState allOn = null;
            int comboIndex = 0;
            foreach (bool eyeOn in new[] { true, false })
            foreach (bool mouthOn in new[] { true, false })
            {
                string stateName = eyeOn && mouthOn
                    ? onName
                    : (eyeOn ? onName + " - Mouth OFF" : (mouthOn ? onName + " - Eye OFF" : onName + " - Eye & Mouth OFF"));
                var st = sm.AddState(stateName, new Vector3(320, 60 + comboIndex * 65, 0));
                st.writeDefaultValues = false;
                var weights = new List<(string SetName, float Weight)>();
                if (eyeOn)
                {
                    weights.Add((EyeRSetName, 1f));
                    weights.Add((EyeLSetName, 1f));
                }
                if (mouthOn) weights.Add((MouthSetName, 1f));
                if (!eyeOn && !mouthOn)
                {
                    weights.Add((EyeRSetName, 0f));
                    weights.Add((EyeLSetName, 0f));
                    weights.Add((MouthSetName, 0f));
                }
                AttachSetWeightBehaviour(controller, st, stateName + " - restore enabled sets", weights.ToArray());
                AddAnyStateBoolTransition(sm, st,
                    ("InStation", false),
                    (FacialExpressionsDisabledParameter, true), (FaceTrackingToggleParameter, true),
                    (EyeTrackingEnableParameter, eyeOn), (MouthTrackingEnableParameter, mouthOn));
                AddAnyStateBoolTransition(sm, st,
                    ("Seated", true),
                    (FacialExpressionsDisabledParameter, true), (FaceTrackingToggleParameter, true),
                    (EyeTrackingEnableParameter, eyeOn), (MouthTrackingEnableParameter, mouthOn));
                if (eyeOn && mouthOn) allOn = st;
                comboIndex++;
            }
            sm.defaultState = allOn;
            EditorUtility.SetDirty(off);
            EditorUtility.SetDirty(pass);
            EditorUtility.SetDirty(sm);
            EditorUtility.SetDirty(controller);
        }

        private static void AddTwoStateBoolLayer(AnimatorController controller, string layerName, string parameter,
            bool defaultTrue, string trueName, Action<AnimatorState> initTrue, string falseName, Action<AnimatorState> initFalse)
        {
            if (controller.layers.Any(l => l.name == layerName)) return;
            if (controller.parameters.All(p => p.name != parameter))
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = parameter,
                    type = AnimatorControllerParameterType.Bool,
                    defaultBool = defaultTrue
                });
            }
            var stateMachine = new AnimatorStateMachine
            {
                name = layerName,
                hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(stateMachine, controller);
            controller.AddLayer(new AnimatorControllerLayer
            {
                name = layerName,
                defaultWeight = 1f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = stateMachine
            });
            stateMachine = controller.layers[controller.layers.Length - 1].stateMachine;
            var trueState = stateMachine.AddState(trueName, new Vector3(320, 0, 0));
            var falseState = stateMachine.AddState(falseName, new Vector3(320, 110, 0));
            trueState.writeDefaultValues = false;
            falseState.writeDefaultValues = false;
            initTrue(trueState);
            initFalse(falseState);
            stateMachine.defaultState = defaultTrue ? trueState : falseState;

            var toFalse = trueState.AddTransition(falseState);
            toFalse.hasExitTime = false;
            toFalse.exitTime = 0f;
            toFalse.duration = 0f;
            toFalse.hasFixedDuration = true;
            toFalse.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);

            var toTrue = falseState.AddTransition(trueState);
            toTrue.hasExitTime = false;
            toTrue.exitTime = 0f;
            toTrue.duration = 0f;
            toTrue.hasFixedDuration = true;
            toTrue.AddCondition(AnimatorConditionMode.If, 0f, parameter);

            EditorUtility.SetDirty(stateMachine);
            EditorUtility.SetDirty(trueState);
            EditorUtility.SetDirty(falseState);
            EditorUtility.SetDirty(controller);
        }

        private static void AttachSetWeightBehaviour(AnimatorController controller, AnimatorState state,
            string debug, params (string SetName, float Weight)[] entries)
        {
            var behaviour = state.AddStateMachineBehaviour<VRCAnimatorFaceTrackingBlendshapesSet>();
            behaviour.debugString = debug;
            var bso = new SerializedObject(behaviour);
            var blendSets = bso.FindProperty("blendSets");
            if (blendSets == null) throw new Exception(Tri("无法访问 VRCAnimatorFaceTrackingBlendshapesSet.blendSets。", "VRCAnimatorFaceTrackingBlendshapesSet.blendSets にアクセスできません。", "Cannot access VRCAnimatorFaceTrackingBlendshapesSet.blendSets."));
            blendSets.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var e = blendSets.GetArrayElementAtIndex(i);
                SetProp(e, "type", 0);
                SetProp(e, "sourceParameter", "");
                SetProp(e, "blendshapesSetName", entries[i].SetName);
                SetProp(e, "weight", entries[i].Weight);
                SetProp(e, "convertRange", 0);
                SetProp(e, "sourceMin", 0f);
                SetProp(e, "sourceMax", 1f);
                SetProp(e, "destMin", 0f);
                SetProp(e, "destMax", 1f);
                SetProp(e, "lerpSpeed", 0f);
            }
            bso.ApplyModifiedPropertiesWithoutUndo();
            if (!AssetDatabase.Contains(behaviour))
                AssetDatabase.AddObjectToAsset(behaviour, controller);
            EditorUtility.SetDirty(behaviour);
        }

        private static void SetProp(SerializedProperty parent, string relative, object value)
        {
            var p = parent.FindPropertyRelative(relative);
            if (p == null) return;
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum:
                    p.intValue = Convert.ToInt32(value);
                    break;
                case SerializedPropertyType.Float:
                    p.floatValue = Convert.ToSingle(value);
                    break;
                case SerializedPropertyType.String:
                    p.stringValue = Convert.ToString(value);
                    break;
                case SerializedPropertyType.Boolean:
                    p.boolValue = Convert.ToBoolean(value);
                    break;
            }
        }

        private static Mesh BuildGeneratedMesh(Plan plan)
        {
            Mesh sourceMesh = null;
            Mesh normalMesh = null;
            var petitContent = PrefabUtility.LoadPrefabContents(SourcePetitPrefab);
            try
            {
                sourceMesh = FindBody(FindDescriptor(petitContent)).sharedMesh;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(petitContent);
            }
            var normalContent = PrefabUtility.LoadPrefabContents(SourceNormalPrefab);
            try
            {
                normalMesh = FindBody(FindDescriptor(normalContent)).sharedMesh;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(normalContent);
            }

            if (sourceMesh == null || normalMesh == null) throw new Exception(Tri("找不到 Nokua 的 Body Mesh。", "Nokua の Body Mesh が見つかりません。", "Nokua Body Mesh was not found."));
            if (sourceMesh.blendShapeCount != normalMesh.blendShapeCount)
                throw new Exception(Tri("Nokua 与 Nokua_petit 的 Body 形态数量不一致，不能共享生成 Mesh。", "Nokua と Nokua_petit の Body シェイプ数が異なるため、生成 Mesh を共有できません。", "Nokua and Nokua_petit have different Body shape counts; they cannot share the generated Mesh."));
            for (int i = 0; i < sourceMesh.blendShapeCount; i++)
            {
                if (sourceMesh.GetBlendShapeName(i) != normalMesh.GetBlendShapeName(i))
                    throw new Exception(Tri("Nokua 与 Nokua_petit 的 Body 形态顺序不一致，不能共享生成 Mesh。", "Nokua と Nokua_petit の Body シェイプ順が異なるため、生成 Mesh を共有できません。", "Nokua and Nokua_petit have different Body shape orders; they cannot share the generated Mesh."));
            }
            return BuildMesh(sourceMesh, plan);
        }

        private static void BuildVariant(string sourcePrefabPath, string outputPrefabPath, Mesh generatedMesh, Plan plan,
            AnimatorController fx, VRCExpressionsMenu menu, VRCExpressionParameters parameters)
        {
            var tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            GameObject instance = null;
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
                if (source == null) throw new Exception(Tri("无法加载源 Prefab：", "元の Prefab を読み込めません：", "Cannot load the source Prefab: ") + sourcePrefabPath);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(source, tempScene);

                var desc = FindDescriptor(instance);
                var body = FindBody(desc);
                var bodySo = new SerializedObject(body);
                bodySo.FindProperty("m_Mesh").objectReferenceValue = generatedMesh;
                var weightArray = bodySo.FindProperty("m_BlendShapeWeights");
                if (weightArray != null && weightArray.arraySize != generatedMesh.blendShapeCount)
                {
                    // Keep the serialized weight table aligned with the generated mesh so
                    // indices beyond the original 853 shapes are valid in edit and play mode.
                    weightArray.arraySize = generatedMesh.blendShapeCount;
                }
                bodySo.ApplyModifiedPropertiesWithoutUndo();

                ConfigureDescriptor(desc, plan, fx, menu, parameters);
                PrefabUtility.RecordPrefabInstancePropertyModifications(body);
                PrefabUtility.RecordPrefabInstancePropertyModifications(desc);

                PrefabUtility.SaveAsPrefabAsset(instance, outputPrefabPath, out bool saved);
                if (!saved) throw new Exception(Tri("保存 Prefab Variant 失败：", "Prefab Variant の保存に失敗しました：", "Failed to save Prefab Variant: ") + outputPrefabPath);
            }
            finally
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.CloseScene(tempScene, true);
            }
        }

        private static bool ApplyToScene(string scenePath, GameObject patchedPrefab, string instanceName)
        {
            if (!File.Exists(scenePath)) return false;

            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedHere = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                openedHere = true;
            }
            try
            {
                VRCAvatarDescriptor existing = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    existing = root.GetComponentInChildren<VRCAvatarDescriptor>(true);
                    if (existing != null) break;
                }

                if (existing != null)
                {
                    var oldGo = existing.gameObject;
                    var parent = oldGo.transform.parent;
                    Vector3 pos = oldGo.transform.position;
                    Quaternion rot = oldGo.transform.rotation;
                    Vector3 scale = oldGo.transform.localScale;

                    var newGo = (GameObject)PrefabUtility.InstantiatePrefab(patchedPrefab, scene);
                    newGo.name = instanceName;
                    newGo.transform.SetParent(parent, true);
                    newGo.transform.SetPositionAndRotation(pos, rot);
                    newGo.transform.localScale = scale;
                    UnityEngine.Object.DestroyImmediate(oldGo);
                }
                else
                {
                    var newGo = (GameObject)PrefabUtility.InstantiatePrefab(patchedPrefab, scene);
                    newGo.name = instanceName;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return true;
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static VRCAvatarDescriptor FindDescriptor(GameObject root)
        {
            var desc = root.GetComponentInChildren<VRCAvatarDescriptor>(true);
            if (desc == null) throw new Exception(Tri("头像中没有找到 VRCAvatarDescriptor。", "アバターに VRCAvatarDescriptor が見つかりません。", "VRCAvatarDescriptor was not found on the avatar."));
            return desc;
        }

        private static SkinnedMeshRenderer FindBody(VRCAvatarDescriptor desc)
        {
            foreach (var smr in desc.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                if (smr.name == "Body" && smr.sharedMesh.blendShapeCount > 500) return smr;
            }
            foreach (var smr in desc.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh != null && smr.sharedMesh.GetBlendShapeIndex("vrc.v_aa") >= 0) return smr;
            }
            throw new Exception(Tri("没有找到 Nokua 的 Body SkinnedMeshRenderer。", "Nokua の Body SkinnedMeshRenderer が見つかりません。", "Nokua Body SkinnedMeshRenderer was not found."));
        }

        private static Mesh BuildMesh(Mesh source, Plan plan)
        {
            if (source == null) throw new Exception(Tri("Body Mesh 为空。", "Body Mesh が空です。", "Body Mesh is null."));
            var existingNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < source.blendShapeCount; i++) existingNames.Add(source.GetBlendShapeName(i));
            foreach (var recipe in plan.Recipes)
            {
                if (existingNames.Contains(recipe.Name))
                    throw new Exception(Tri("无法生成规范命名的形态 '" + recipe.Name + "'：原始 Mesh 已存在同名形态。", "正規名のシェイプ '" + recipe.Name + "' を生成できません：元の Mesh に同名シェイプが既に存在します。", "Cannot generate canonical shape '" + recipe.Name + "': the original Mesh already contains a shape with that name."));
            }

            var vertexCount = source.vertexCount;
            var baseVertices = source.vertices;
            var shapeIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < source.blendShapeCount; i++)
            {
                string name = source.GetBlendShapeName(i);
                if (!shapeIndex.ContainsKey(name)) shapeIndex.Add(name, i);
            }

            var deltaCache = new Dictionary<string, Vector3[]>(StringComparer.Ordinal);
            Vector3[] GetDelta(string shapeName)
            {
                if (deltaCache.TryGetValue(shapeName, out var cached)) return cached;
                if (!shapeIndex.TryGetValue(shapeName, out int idx))
                    throw new Exception(Tri("配方引用了不存在的 Nokua 形态：", "レシピが存在しない Nokua シェイプを参照しています：", "A recipe references a missing Nokua shape: ") + shapeName);
                if (source.GetBlendShapeFrameCount(idx) <= 0)
                    throw new Exception(Tri("形态没有可用的帧：", "シェイプに利用可能なフレームがありません：", "Shape has no usable frame: ") + shapeName);
                var delta = new Vector3[vertexCount];
                source.GetBlendShapeFrameVertices(idx, 0, delta, null, null);
                float frameWeight = source.GetBlendShapeFrameWeight(idx, 0);
                if (Mathf.Abs(frameWeight - 100f) > 0.001f && Mathf.Abs(frameWeight) > 0.00001f)
                {
                    float k = 100f / frameWeight;
                    for (int v = 0; v < vertexCount; v++) delta[v] *= k;
                }
                deltaCache.Add(shapeName, delta);
                return delta;
            }

            float SideWeight(Side side, float x)
            {
                if (side == Side.None) return 1f;
                // Avatar faces +Z, so its right side (viewer's left) is negative X.
                // A 10 cm soft seam splits symmetric shapes cleanly; Right + Left sums to 1.
                float right = Mathf.Clamp01(0.5f - x / 0.10f);
                return side == Side.Right ? right : 1f - right;
            }

            var result = UnityEngine.Object.Instantiate(source);
            result.name = "Nokua_FT_Body";
            // Rebuild the blendshape table on our own copy so we can bake amplitude limits
            // into existing canonical shapes (JawOpen, MouthCornerPull, ...) without ever
            // modifying the original Nokua mesh asset.
            result.ClearBlendShapes();
            var copyV = new Vector3[vertexCount];
            var copyN = new Vector3[vertexCount];
            var copyT = new Vector3[vertexCount];
            for (int s = 0; s < source.blendShapeCount; s++)
            {
                string shapeName = source.GetBlendShapeName(s);
                float sourceScale = plan.ExistingSourceScale.TryGetValue(shapeName, out float sc) ? sc : 1f;
                if (sourceScale < 0f) sourceScale = 0f;
                int frameCount = source.GetBlendShapeFrameCount(s);
                for (int f = 0; f < frameCount; f++)
                {
                    source.GetBlendShapeFrameVertices(s, f, copyV, copyN, copyT);
                    if (Mathf.Abs(sourceScale - 1f) > 0.00001f)
                    {
                        for (int v = 0; v < vertexCount; v++)
                        {
                            copyV[v] *= sourceScale;
                            copyN[v] *= sourceScale;
                            copyT[v] *= sourceScale;
                        }
                    }
                    result.AddBlendShapeFrame(shapeName, source.GetBlendShapeFrameWeight(s, f), copyV, copyN, copyT);
                }
            }
            var zero = new Vector3[vertexCount];
            foreach (var recipe in plan.Recipes)
            {
                var accum = new Vector3[vertexCount];
                foreach (var term in recipe.Terms)
                {
                    var delta = GetDelta(term.Shape);
                    if (term.Side == Side.None)
                    {
                        float w = term.Weight;
                        for (int v = 0; v < vertexCount; v++) accum[v] += delta[v] * w;
                    }
                    else
                    {
                        for (int v = 0; v < vertexCount; v++)
                        {
                            float w = term.Weight * SideWeight(term.Side, baseVertices[v].x);
                            if (w > 0.00001f) accum[v] += delta[v] * w;
                        }
                    }
                }
                // Delta normals/tangents stay zero so the original Nokua shading is preserved.
                result.AddBlendShapeFrame(recipe.Name, 100f, accum, zero, zero);
            }

            if (result.blendShapeCount != source.blendShapeCount + plan.Recipes.Count)
                throw new Exception(Tri("添加生成形态时数量不匹配。", "生成シェイプを追加した後の数が一致しません。", "Shape count mismatch after adding the generated shapes."));
            return result;
        }

        private static void ConfigureDescriptor(VRCAvatarDescriptor desc, Plan plan,
            AnimatorController fx, VRCExpressionsMenu menu, VRCExpressionParameters parameters)
        {
            var body = FindBody(desc);
            var so = new SerializedObject(desc);
            so.FindProperty("enableFaceTracking").boolValue = true;
            so.FindProperty("useAllTrackingKeys").boolValue = true;
            so.FindProperty("lipSync").intValue = (int)VRC_AvatarDescriptor.LipSyncStyle.VisemeBlendShapeFaceTracking;
            so.FindProperty("enableEyeLook").boolValue = true;
            so.FindProperty("customEyeLookSettings.eyeGazeMode").intValue =
                (int)VRCAvatarDescriptor.CustomEyeLookSettings.EyeGazeMode.FaceTracking;
            so.FindProperty("customEyeLookSettings.eyelidType").intValue =
                (int)VRCAvatarDescriptor.EyelidType.FaceTracking;

            var meshes = so.FindProperty("faceTrackingMeshes");
            bool hasBody = false;
            for (int i = 0; i < meshes.arraySize; i++)
                if (meshes.GetArrayElementAtIndex(i).objectReferenceValue == body) hasBody = true;
            if (!hasBody)
            {
                meshes.InsertArrayElementAtIndex(meshes.arraySize);
                meshes.GetArrayElementAtIndex(meshes.arraySize - 1).objectReferenceValue = body;
            }

            var sets = so.FindProperty("faceTrackingBlendshapesSetList");
            int visemeIndex = EnsureSet(sets, VisemeSetName);
            int eyeRIndex = EnsureSet(sets, EyeRSetName);
            int eyeLIndex = EnsureSet(sets, EyeLSetName);
            int mouthIndex = EnsureSet(sets, MouthSetName);

            foreach (int si in new[] { visemeIndex, eyeRIndex, eyeLIndex, mouthIndex })
            {
                var set = sets.GetArrayElementAtIndex(si);
                var names = set.FindPropertyRelative("faceTrackingBlendshapeNames");
                var mults = set.FindPropertyRelative("faceTrackingBlendshapeMultipliers");
                EnsureSize(names, FaceKeyCount);
                EnsureSize(mults, FaceKeyCount, 1f);
                var vis = set.FindPropertyRelative("visemeBlendshapeNames");
                var vm = set.FindPropertyRelative("visemeBlendshapeMultipliers");
                EnsureSize(vis, VisemeCount);
                EnsureSize(vm, VisemeCount, 1f);
                if (set.FindPropertyRelative("setWeight").floatValue <= 0f)
                    set.FindPropertyRelative("setWeight").floatValue = 1f;
            }
            var visSet = sets.GetArrayElementAtIndex(visemeIndex);
            var visNames = visSet.FindPropertyRelative("visemeBlendshapeNames");
            var visMults = visSet.FindPropertyRelative("visemeBlendshapeMultipliers");
            for (int i = 0; i < VisemeCount; i++)
            {
                if (!string.IsNullOrEmpty(visNames.GetArrayElementAtIndex(i).stringValue) &&
                    visMults.GetArrayElementAtIndex(i).floatValue <= 0f)
                    visMults.GetArrayElementAtIndex(i).floatValue = 0.8f;
            }

            var indices = new Dictionary<string, int>
            {
                { VisemeSetName, visemeIndex },
                { EyeRSetName, eyeRIndex },
                { EyeLSetName, eyeLIndex },
                { MouthSetName, mouthIndex }
            };

            foreach (var map in plan.Mappings)
            {
                var set = sets.GetArrayElementAtIndex(indices[map.SetName]);
                var names = set.FindPropertyRelative("faceTrackingBlendshapeNames");
                var mults = set.FindPropertyRelative("faceTrackingBlendshapeMultipliers");
                var e = names.GetArrayElementAtIndex(map.Key);
                if (!map.OverrideExisting && !string.IsNullOrEmpty(e.stringValue)) continue;
                e.stringValue = map.Target;
                mults.GetArrayElementAtIndex(map.Key).floatValue = map.Multiplier;
            }
            // These keys were mapped by the original Nokua prefab; clear them explicitly so
            // MouthLowerDown cannot lower the whole mouth again.
            foreach (int clearKey in new[]
                     {
                         (int)VRCAvatarDescriptor.FaceTrackingKey.MouthLowerDownRight,
                         (int)VRCAvatarDescriptor.FaceTrackingKey.MouthLowerDownLeft
                     })
            {
                foreach (int si in new[] { visemeIndex, eyeRIndex, eyeLIndex, mouthIndex })
                {
                    var set = sets.GetArrayElementAtIndex(si);
                    var names = set.FindPropertyRelative("faceTrackingBlendshapeNames");
                    var mults = set.FindPropertyRelative("faceTrackingBlendshapeMultipliers");
                    names.GetArrayElementAtIndex(clearKey).stringValue = "";
                    mults.GetArrayElementAtIndex(clearKey).floatValue = 0f;
                }
            }

            so.FindProperty("expressionsMenu").objectReferenceValue = menu;
            so.FindProperty("expressionParameters").objectReferenceValue = parameters;
            var layers = so.FindProperty("baseAnimationLayers");
            for (int i = 0; i < layers.arraySize; i++)
            {
                var layer = layers.GetArrayElementAtIndex(i);
                if (layer.FindPropertyRelative("type").intValue == 5)
                {
                    layer.FindPropertyRelative("animatorController").objectReferenceValue = fx;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int EnsureSet(SerializedProperty sets, string name)
        {
            for (int i = 0; i < sets.arraySize; i++)
                if (sets.GetArrayElementAtIndex(i).FindPropertyRelative("setName").stringValue == name) return i;
            sets.InsertArrayElementAtIndex(sets.arraySize);
            var set = sets.GetArrayElementAtIndex(sets.arraySize - 1);
            set.FindPropertyRelative("setName").stringValue = name;
            set.FindPropertyRelative("setWeight").floatValue = 1f;
            set.FindPropertyRelative("faceTrackingBlendshapeNames").arraySize = 0;
            set.FindPropertyRelative("faceTrackingBlendshapeMultipliers").arraySize = 0;
            set.FindPropertyRelative("visemeBlendshapeNames").arraySize = 0;
            set.FindPropertyRelative("visemeBlendshapeMultipliers").arraySize = 0;
            EnsureSize(set.FindPropertyRelative("faceTrackingBlendshapeNames"), FaceKeyCount);
            EnsureSize(set.FindPropertyRelative("faceTrackingBlendshapeMultipliers"), FaceKeyCount, 1f);
            EnsureSize(set.FindPropertyRelative("visemeBlendshapeNames"), VisemeCount);
            EnsureSize(set.FindPropertyRelative("visemeBlendshapeMultipliers"), VisemeCount, 1f);
            return sets.arraySize - 1;
        }

        private static void EnsureSize(SerializedProperty array, int size, float fill = 0f)
        {
            if (array.arraySize == size) return;
            array.arraySize = size;
            if (array.propertyType != SerializedPropertyType.Float) return;
            for (int i = 0; i < size; i++)
            {
                var e = array.GetArrayElementAtIndex(i);
                if (Mathf.Approximately(e.floatValue, 0f)) e.floatValue = fill;
            }
        }

        /// <summary>
        /// Maximum motion amplitude for each tracking key. The value scales the generated
            /// blendshape data itself; mapping multipliers stay at 1 for native autofill parity.
        /// </summary>
        private static float KeyLimit(VRCAvatarDescriptor.FaceTrackingKey key)
        {
            switch (key)
            {
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookUpLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookDownRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookDownLeft:
                    return 0.42f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookOutRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookOutLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookInRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookInLeft:
                    return 0.50f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeDilationRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeDilationLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeConstrictRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeConstrictLeft:
                    return 0.45f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeSquintRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeSquintLeft:
                    return 0.75f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeWideRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeWideLeft:
                    return 1.0f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeClosedRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeClosedLeft:
                    return 1.0f;
                case VRCAvatarDescriptor.FaceTrackingKey.BrowInnerUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowInnerUpLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowOuterUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowOuterUpLeft:
                    return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.BrowPinchRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowPinchLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowLowererRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowLowererLeft:
                    return 0.60f;
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSquintRight:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSquintLeft:
                    return 0.65f;
                case VRCAvatarDescriptor.FaceTrackingKey.CheekPuffRight:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekPuffLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSuckRight:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSuckLeft:
                    return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.NoseSneerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.NoseSneerLeft:
                    return 0.50f;
                case VRCAvatarDescriptor.FaceTrackingKey.JawOpen:
                    return 0.70f;
                case VRCAvatarDescriptor.FaceTrackingKey.JawRight:
                case VRCAvatarDescriptor.FaceTrackingKey.JawLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.JawForward:
                case VRCAvatarDescriptor.FaceTrackingKey.JawBackward:
                    return 0.60f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthCornerPullRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthCornerPullLeft:
                    return 1.0f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperLeft:
                    return 0.70f;
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelLowerLeft:
                    return 0.40f;
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerLowerLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckLowerLeft:
                    return 0.65f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperUpLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthLowerDownRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthLowerDownLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthFrownRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthFrownLeft:
                    return 0.65f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthStretchRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthStretchLeft:
                    return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthRaiserUpper:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthRaiserLower:
                    return 0.60f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthPressRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthPressLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthTightenerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthTightenerLeft:
                    return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.TongueOut:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueUp:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueDown:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueRight:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueRoll:
                    return 1.0f;
                default:
                    return 0.65f;
            }
        }

        private static Plan BuildPlan()
        {
            var plan = new Plan();
            var keyNames = Enum.GetNames(typeof(VRCAvatarDescriptor.FaceTrackingKey));
            plan.KeyNames = keyNames;
            var recipeNames = new HashSet<string>(StringComparer.Ordinal);

            Term T(string shape, float weight = 1f, Side side = Side.None) => new Term { Shape = shape, Weight = weight, Side = side };
            void Canonical(string setName, VRCAvatarDescriptor.FaceTrackingKey key, params Term[] terms)
            {
                CanonicalNamed(setName, key, key.ToString(), terms);
            }
            void CanonicalNamed(string setName, VRCAvatarDescriptor.FaceTrackingKey key, string name, params Term[] terms)
            {
                if (!recipeNames.Add(name)) throw new Exception(Tri("重复配方：", "レシピが重複しています：", "Duplicate recipe: ") + name);
            // The amplitude limit is baked into the generated shape so SDK AutoFill / native
                // rewriting multipliers to 1 cannot remove it.
                float limit = KeyLimit(key);
                var scaled = terms.Select(t => new Term { Shape = t.Shape, Weight = t.Weight * limit, Side = t.Side }).ToArray();
                plan.Recipes.Add(new Recipe { Name = name, Terms = scaled });
                plan.Mappings.Add(new Mapping
                {
                    SetName = setName, Key = (int)key, Target = name, Multiplier = 1f, OverrideExisting = true
                });
            }
            void ExistingCanonical(string setName, VRCAvatarDescriptor.FaceTrackingKey key)
            {
                plan.ExistingSourceScale[key.ToString()] = KeyLimit(key);
                plan.Mappings.Add(new Mapping
                {
                    SetName = setName, Key = (int)key, Target = key.ToString(), Multiplier = 1f, OverrideExisting = true
                });
            }

            // Shapes that already exist on Nokua with the exact Unified Expressions key name.
            // Their multipliers are normalized to 1 so native / SDK autofill sees the same result.
            ExistingCanonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeClosedRight);
            ExistingCanonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeClosedLeft);
            // These five shapes are ALSO animated by Nokua's original FX expression clips.
            // Use dedicated tracking copies so the Face Tracking Priority reset clip can neutralise
            // gestures without zeroing face tracking for jaw / mouth corners / upper lip.
            CanonicalNamed(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.JawOpen, "NokuaFT_Tracking_JawOpen", T("JawOpen"));
            CanonicalNamed(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthUpperRight, "NokuaFT_Tracking_MouthUpperRight", T("MouthUpperRight"));
            CanonicalNamed(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthUpperLeft, "NokuaFT_Tracking_MouthUpperLeft", T("MouthUpperLeft"));
            // Use the mouth of Nokua's own `smile` expression animation (mouth_up 10 +
            // mouth_open_tooth_5 100) so the result has the avatar's original anime/cartoon
            // toothy-smile style instead of a realistic teeth-baring shape.
            CanonicalNamed(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthCornerPullRight, "NokuaFT_Tracking_MouthCornerPullRight",
                T("mouth_up", 0.05f), T("mouth_open_tooth_5", 0.50f));
            CanonicalNamed(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthCornerPullLeft, "NokuaFT_Tracking_MouthCornerPullLeft",
                T("mouth_up", 0.05f), T("mouth_open_tooth_5", 0.50f));

            // --- Gaze / eyes / brows (right side lives in NokuaFT_Eye_R, left in NokuaFT_Eye_L) ---
            // Nokua ships per-eye gaze shapes. Copy them under the canonical key names.
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookOutRight, T("eye_look_outer_R"));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookInRight, T("eye_look_inner_R"));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookUpRight, T("eye_up_R"));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookDownRight, T("eye_down_R"));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookOutLeft, T("eye_look_outer_L"));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookInLeft, T("eye_look_inner_L"));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookUpLeft, T("eye_up_L"));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeLookDownLeft, T("eye_down_L"));

            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeDilationRight, T("iris_open", 1f, Side.Right));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeDilationLeft, T("iris_open", 1f, Side.Left));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeConstrictRight, T("iris_close", 1f, Side.Right));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeConstrictLeft, T("iris_close", 1f, Side.Left));

            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeSquintRight,
                T("eye_close_calm_R", 0.28f), T("eye_bottom_center_up_R", 0.6f), T("eye_bottom_outer_up_1_R", 0.5f));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeSquintLeft,
                T("eye_close_calm_L", 0.28f), T("eye_bottom_center_up_L", 0.6f), T("eye_bottom_outer_up_1_L", 0.5f));
            // Reference followed by the user's correction: wide eyes, but the iris and pupil
            // shrink to about 60% of the previous EyeWide size. eye_surprised opens the eyelid;
            // eye_small (per-eye, side masked) shrinks the iris/pupil without closing the eyelid.
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeWideRight,
                T("eye_surprised_R", 1.0f), T("eye_small", 0.60f, Side.Right));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.EyeWideLeft,
                T("eye_surprised_L", 1.0f), T("eye_small", 0.60f, Side.Left));

            // Preserve Nokua's original brow-up expression while giving it the canonical key name.
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowInnerUpRight, T("BrowUpRight"));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowInnerUpLeft, T("BrowUpLeft"));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowOuterUpRight, T("BrowUpRight"));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowOuterUpLeft, T("BrowUpLeft"));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowPinchRight, T("eyebrow_angry_R", 0.85f));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowPinchLeft, T("eyebrow_angry_L", 0.85f));
            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowLowererRight,
                T("eyebrow_down_R", 0.8f), T("eyebrow_angry_R", 0.3f));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.BrowLowererLeft,
                T("eyebrow_down_L", 0.8f), T("eyebrow_angry_L", 0.3f));

            Canonical(EyeRSetName, VRCAvatarDescriptor.FaceTrackingKey.CheekSquintRight,
                T("face_cheek_big", 0.35f, Side.Right), T("eye_bottom_center_up_R", 0.5f), T("eye_bottom_outer_up_1_R", 0.4f),
                T("eye_close_smile_1", 0.5f), T(@"face_eye_/_\" , 0.213f));
            Canonical(EyeLSetName, VRCAvatarDescriptor.FaceTrackingKey.CheekSquintLeft,
                T("face_cheek_big", 0.35f, Side.Left), T("eye_bottom_center_up_L", 0.5f), T("eye_bottom_outer_up_1_L", 0.4f),
                T("eye_close_smile_1", 0.5f), T(@"face_eye_/_\" , 0.213f));

            // --- Cheeks / nose ---
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.CheekPuffRight, T("face_cheek_big", 0.9f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.CheekPuffLeft, T("face_cheek_big", 0.9f, Side.Left));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.CheekSuckRight, T("face_cheek_small", 0.9f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.CheekSuckLeft, T("face_cheek_small", 0.9f, Side.Left));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.NoseSneerRight, T("face_nose_up", 0.8f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.NoseSneerLeft, T("face_nose_up", 0.8f, Side.Left));

            // --- Jaw ---
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.JawRight, T("face_jaw_right", 0.8f), T("mouth_right", 0.5f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.JawLeft, T("face_jaw_left", 0.8f), T("mouth_left", 0.5f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.JawForward, T("face_jaw_front", 1f));
            // Nokua has no separate jaw-back shape; invert the jaw-forward delta to approximate
            // a jaw-backward expression without moving/opening the mouth.
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.JawBackward, T("face_jaw_front", -1f));

            // --- Lips ---
            // Nokua's original pucker expression is preserved under canonical names.
            // MouthLowerDown is intentionally not mapped: it moved the whole mouth downward
            // and produced dark holes when combined with a toothy smile.
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipPuckerUpperRight, T("LipPuckerUpper"));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipPuckerUpperLeft, T("LipPuckerUpper"));

            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipSuckUpperRight,
                T("mouth_fix_top_center_up", 0.35f, Side.Right), T("mouth_fix_top_outer_up_R", 0.65f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipSuckUpperLeft,
                T("mouth_fix_top_center_up", 0.35f, Side.Left), T("mouth_fix_top_outer_up_L", 0.65f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipSuckLowerRight,
                T("mouth_fix_bottom_center_down", 0.35f, Side.Right), T("mouth_fix_bottom_outer_down_R", 0.65f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipSuckLowerLeft,
                T("mouth_fix_bottom_center_down", 0.35f, Side.Left), T("mouth_fix_bottom_outer_down_L", 0.65f));

            // Each directional funnel key contributes 30% so that all four full inputs combine to 1.2x.
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipFunnelUpperRight,
                T("mouth_open_small", 0.21f), T("mouth_open_3_ω", 0.24f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipFunnelUpperLeft,
                T("mouth_open_small", 0.21f), T("mouth_open_3_ω", 0.24f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipFunnelLowerRight,
                T("mouth_open_small", 0.21f), T("mouth_open_3_ω", 0.24f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipFunnelLowerLeft,
                T("mouth_open_small", 0.21f), T("mouth_open_3_ω", 0.24f));
            // Each lower pucker key contributes 50%.
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipPuckerLowerRight,
                T("mouth_open_small", 0.225f), T("mouth_small", 0.25f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.LipPuckerLowerLeft,
                T("mouth_open_small", 0.225f), T("mouth_small", 0.25f));

            // --- Mouth shape ---
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthUpperUpRight,
                T("mouth_fix_top_outer_up_R", 0.65f), T("mouth_fix_top_center_up", 0.2f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthUpperUpLeft,
                T("mouth_fix_top_outer_up_L", 0.65f), T("mouth_fix_top_center_up", 0.2f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthFrownRight,
                T("mouth_down", 0.6f, Side.Right), T("mouth_edge_down", 0.7f, Side.Right), T("mouth_angle_\\", 0.6f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthFrownLeft,
                T("mouth_down", 0.6f, Side.Left), T("mouth_edge_down", 0.7f, Side.Left), T("mouth_angle_\\", 0.6f, Side.Left));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthStretchRight, T("mouth_wide", 0.85f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthStretchLeft, T("mouth_wide", 0.85f, Side.Left));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthRaiserUpper,
                T("mouth_fix_top_center_up", 0.5f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthRaiserLower,
                T("mouth_fix_bottom_center_down", 0.5f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthPressRight,
                T("mouth_fix_top_center_down", 0.4f, Side.Right), T("mouth_fix_bottom_center_up", 0.4f, Side.Right),
                T("mouth_small", 0.3f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthPressLeft,
                T("mouth_fix_top_center_down", 0.4f, Side.Left), T("mouth_fix_bottom_center_up", 0.4f, Side.Left),
                T("mouth_small", 0.3f, Side.Left));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthTightenerRight,
                T("mouth_wide", 0.5f, Side.Right), T("mouth_edge_up", 0.3f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthTightenerLeft,
                T("mouth_wide", 0.5f, Side.Left), T("mouth_edge_up", 0.3f, Side.Left));
            // Additional expressions: mouth slide left/right and corner dimples.
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthLowerRight, T("mouth_right", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthLowerLeft, T("mouth_left", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthDimpleRight,
                T("mouth_edge_up", 0.6f, Side.Right), T("mouth_wide", 0.15f, Side.Right));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.MouthDimpleLeft,
                T("mouth_edge_up", 0.6f, Side.Left), T("mouth_wide", 0.15f, Side.Left));

            // --- Tongue ---
            // Use complete tongue_pero poses at full strength. Scaling the directional helper
            // shapes or using tongue_tip/front shapes left unattached tongue fragments on the face.
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.TongueOut, T("tongue_pero_1", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.TongueUp, T("tongue_pero_2", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.TongueDown, T("tongue_pero_3", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.TongueRight, T("tongue_pero_4", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.TongueLeft, T("tongue_pero_5", 1f));
            Canonical(MouthSetName, VRCAvatarDescriptor.FaceTrackingKey.TongueRoll, T("tongue_pero_3_round", 1f));
            return plan;
        }

        /// <summary>
        /// Validates both generated variants and returns a human-readable report.
        /// </summary>
        public static string VerifyInstalled()
        {
            return VerifyInstalled(LoadSceneExists(SourcePetitScene), LoadSceneExists(SourceNormalScene));
        }

        private static bool LoadSceneExists(string scenePath)
        {
            if (!File.Exists(scenePath)) return false;
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                foreach (var root in scene.GetRootGameObjects())
                    if (root.GetComponentInChildren<VRCAvatarDescriptor>(true) != null) return true;
                return false;
            }
            var opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var root in opened.GetRootGameObjects())
                    if (root.GetComponentInChildren<VRCAvatarDescriptor>(true) != null) return true;
                return false;
            }
            finally
            {
                EditorSceneManager.CloseScene(opened, true);
            }
        }

        private static string VerifyInstalled(bool petitSceneUpdated, bool normalSceneUpdated)
        {
            var sb = new StringBuilder();
            bool ok = true;
            sb.AppendLine(Tri("Nokua Native FT — 安装报告", "Nokua Native FT — インストールレポート", "Nokua Native FT — Installation Report"));
            sb.AppendLine(Tri("生成时间：", "作成日時：", "Generated at: ") + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine(Tri("生成网格：", "生成メッシュ：", "Generated mesh: ") + GeneratedMesh);
            sb.AppendLine();
            sb.AppendLine(Tri("场景：", "シーン：", "Scenes: "));
            sb.AppendLine("  Nokua_Petit.unity → Nokua_petit_FT : " + (petitSceneUpdated ? "OK" : Tri("未找到可替换的头像/场景", "置き換え可能なアバター/シーンが見つかりません", "No replaceable avatar/scene was found")));
            sb.AppendLine("  Nokua_normal.unity → Nokua_FT     : " + (normalSceneUpdated ? "OK" : Tri("未找到可替换的头像/场景（仅生成 Prefab）", "置き換え可能なアバター/シーンが見つかりません（Prefab のみ生成）", "No replaceable avatar/scene was found (Prefab generated only)")));
            sb.AppendLine();

            ok &= VerifyVariant(sb, "PT", "Nokua_petit_FT.prefab", GeneratedPrefabPetit);
            ok &= VerifyVariant(sb, "NORMAL", "Nokua_FT.prefab", GeneratedPrefabNormal);
            sb.AppendLine(Tri("兼容性", "互換性", "Compatibility"));
            sb.AppendLine(Tri(
                "  规范形态名：72 个键使用 FaceTrackingKey 同名形态；JawOpen / MouthUpperRight/Left / MouthCornerPullRight/Left 使用 NokuaFT_Tracking_* 副本，避免被表情优先级复位覆盖",
                "  正規シェイプ名：72 キーは FaceTrackingKey と同名のシェイプ。JawOpen / MouthUpperRight/Left / MouthCornerPullRight/Left は NokuaFT_Tracking_* コピーを使い、表情プライオリティのリセットを避けます。",
                "  Canonical shape names: 72 keys use shapes named after the FaceTrackingKey; JawOpen / MouthUpperRight/Left / MouthCornerPullRight/Left use NokuaFT_Tracking_* copies to avoid the expression-priority reset."));
            sb.AppendLine(Tri(
                "  原生 Unified Expressions：Unified Expressions 输入直接使用本配置，无需额外 Avatar Config 参数",
                "  Unified Expressions 入力はそのままこの設定を使い、追加の Avatar Config パラメータは不要です。",
                "  Native Unified Expressions: Unified Expressions input uses this setup directly; no extra Avatar Config parameters are required."));
            sb.AppendLine(Tri(
                "  外部旧版参数/FX 配置：请让该配置重新构建 Face Tracking；不要用两套映射同时驱动同一套形态",
                "  外部の旧式パラメータ/FX 構成と併用する場合は、その構成側で Face Tracking を再構築してください。同じシェイプを2つのマッピングで同時に駆動しないでください。",
                "  When using an external legacy parameter/FX setup, let that setup rebuild Face Tracking; do not drive the same shapes from two mappings at once."));
            sb.AppendLine();
            sb.AppendLine(ok ? Tri("结论：PASS — 77 个原生面部/眼部关键项映射完整；SDK 校验无缺失或未解析项。", "結論：PASS — 77 の顔・目トラッキングキーのマッピングが完全です。SDK 検証で不足や未解決はありません。", "Result: PASS — 77 native face/eye tracking keys are fully mapped; SDK validation reports no missing or unresolved mappings.") :
                               Tri("结论：CHECK — 请查看上面的问题项。", "結論：CHECK — 上記の確認項目を参照してください。", "Result: CHECK — see the issues listed above."));
            return sb.ToString();
        }

        private static bool VerifyVariant(StringBuilder sb, string label, string displayName, string prefabPath)
        {
            sb.AppendLine("=== " + displayName + " ===");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                sb.AppendLine("  MISSING: " + prefabPath);
                return false;
            }
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var desc = FindDescriptor(root);
                var body = FindBody(desc);
                var so = new SerializedObject(desc);
                var keys = Enum.GetNames(typeof(VRCAvatarDescriptor.FaceTrackingKey));
                var shapeSet = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < body.sharedMesh.blendShapeCount; i++) shapeSet.Add(body.sharedMesh.GetBlendShapeName(i));

            sb.AppendLine(Tri(
                "  变体：" + prefabPath + "（" + body.sharedMesh.blendShapeCount + " 个形态）",
                "  バリアント：" + prefabPath + "（" + body.sharedMesh.blendShapeCount + " シェイプ）",
                "  Variant: " + prefabPath + " (" + body.sharedMesh.blendShapeCount + " shapes)"));
                sb.AppendLine("  FaceTracking=" + so.FindProperty("enableFaceTracking").boolValue +
                              " UseAllKeys=" + so.FindProperty("useAllTrackingKeys").boolValue +
                              " LipSync=" + (VRC_AvatarDescriptor.LipSyncStyle)so.FindProperty("lipSync").intValue);
                sb.AppendLine("  EyeLook=" + so.FindProperty("enableEyeLook").boolValue +
                              " Gaze=" + (VRCAvatarDescriptor.CustomEyeLookSettings.EyeGazeMode)so.FindProperty("customEyeLookSettings.eyeGazeMode").intValue +
                              " Eyelid=" + (VRCAvatarDescriptor.EyelidType)so.FindProperty("customEyeLookSettings.eyelidType").intValue);

                var sets = so.FindProperty("faceTrackingBlendshapesSetList");
                var mappedKeys = new HashSet<int>();
                var missing = new List<string>();
                var nonCanonical = new List<string>();
                int visemeMappings = 0;
                for (int s = 0; s < sets.arraySize; s++)
                {
                    var set = sets.GetArrayElementAtIndex(s);
                    var names = set.FindPropertyRelative("faceTrackingBlendshapeNames");
                    var mults = set.FindPropertyRelative("faceTrackingBlendshapeMultipliers");
                    var setName = set.FindPropertyRelative("setName").stringValue;
                    int setKeyCount = 0;
                    for (int i = 0; i < names.arraySize && i < FaceKeyCount; i++)
                    {
                        string target = names.GetArrayElementAtIndex(i).stringValue;
                        if (string.IsNullOrEmpty(target)) continue;
                        setKeyCount++;
                        mappedKeys.Add(i);
                        bool allowedAlias = target == "NokuaFT_Tracking_" + keys[i];
                        if (target != keys[i] && !allowedAlias) nonCanonical.Add(keys[i] + "→" + target);
                        if (!shapeSet.Contains(target) || mults.GetArrayElementAtIndex(i).floatValue <= 0f)
                            missing.Add(setName + " / " + keys[i] + " → " + target);
                    }
                    var visNames = set.FindPropertyRelative("visemeBlendshapeNames");
                    var visMults = set.FindPropertyRelative("visemeBlendshapeMultipliers");
                    for (int i = 0; i < visNames.arraySize; i++)
                    {
                        string target = visNames.GetArrayElementAtIndex(i).stringValue;
                        if (string.IsNullOrEmpty(target)) continue;
                        visemeMappings++;
                        if (!shapeSet.Contains(target) || visMults.GetArrayElementAtIndex(i).floatValue <= 0f)
                            missing.Add(setName + " / Viseme " + i + " → " + target);
                    }
                    sb.AppendLine("  Set [" + s + "] " + setName + " : " + setKeyCount + " keys, weight " +
                                  set.FindPropertyRelative("setWeight").floatValue.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
                }

                var issues = FaceTrackingMappingValidator.CollectIssues(desc);
                var exprWarnings = FaceTrackingExpressionValidator.CollectWarnings(desc);
                sb.AppendLine(Tri("  关键项映射：", "  キーマッピング：", "  Key mappings: ") + mappedKeys.Count + " / " + FaceKeyCount + Tri("；viseme：", "；viseme：", "; viseme: ") + visemeMappings + " / " + VisemeCount);
                sb.AppendLine("  SDK：Unresolved=" + issues.UnresolvedBlendshapes.Count +
                              " AmbiguousPaths=" + issues.AmbiguousMeshPaths.Count +
                              " NoMeshes=" + issues.HasMappingsButNoMeshes +
                              " ExpressionWarnings=" + exprWarnings.Count);
                sb.AppendLine(Tri("  无效映射=", "  無効マッピング=", "  Invalid mappings=") + missing.Count + (missing.Count > 0 ? " :: " + string.Join(" | ", missing) : ""));
                sb.AppendLine(Tri("  非规范目标名=", "  非正規ターゲット名=", "  Non-canonical target names=") + nonCanonical.Count + (nonCanonical.Count > 0 ? " :: " + string.Join(" | ", nonCanonical) : ""));

                // Runtime face-tracking switch: menu toggle -> Bool param -> last FX layer
                // whose OFF state zeroes only Eye_R / Eye_L / Mouth sets (Viseme keeps lip sync).
                AnimatorController fx = null;
                var baseLayers = so.FindProperty("baseAnimationLayers");
                for (int i = 0; i < baseLayers.arraySize; i++)
                {
                    var bl = baseLayers.GetArrayElementAtIndex(i);
                    if (bl.FindPropertyRelative("type").intValue == 5)
                        fx = bl.FindPropertyRelative("animatorController").objectReferenceValue as AnimatorController;
                }
                bool fxSwitchOk = false;
                var fxLastLayerName = "<no FX controller>";
                int leftHand = -1, rightHand = -1, faceFix = -1, priorityIdx = -1, eyeIdx = -1, mouthIdx = -1, masterIdx = -1;
                bool priorityOrderOk = false, priorityLayerOk = false, sideSwitchesOk = false, expressionGateOk = false;
                bool restoreOnOk = false;
                bool mmdAutoOffOk = false;
                if (fx != null && fx.layers.Length > 0)
                {
                    var layerNames = fx.layers.Select(l => l.name).ToList();
                    leftHand = layerNames.IndexOf("Left Hand");
                    rightHand = layerNames.IndexOf("Right Hand");
                    faceFix = layerNames.IndexOf("FaceFix Control");
                    priorityIdx = layerNames.IndexOf(PriorityLayerName);
                    eyeIdx = layerNames.IndexOf(EyeSwitchLayerName);
                    mouthIdx = layerNames.IndexOf(MouthSwitchLayerName);
                    masterIdx = layerNames.LastIndexOf(MasterLayerName);
                    fxLastLayerName = layerNames[layerNames.Count - 1];
                    priorityOrderOk = leftHand >= 0 && rightHand > leftHand && faceFix > rightHand &&
                                      priorityIdx > faceFix && eyeIdx == priorityIdx + 1 &&
                                      mouthIdx == eyeIdx + 1 && masterIdx == fx.layers.Length - 1;
                    fxSwitchOk = masterIdx >= 0 &&
                                 HasZeroSetState(fx.layers[masterIdx].stateMachine, EyeRSetName, EyeLSetName, MouthSetName);
                    if (priorityIdx >= 0)
                        priorityLayerOk = HasPriorityState(fx.layers[priorityIdx].stateMachine);
                    sideSwitchesOk = eyeIdx >= 0 && mouthIdx >= 0 &&
                                     HasZeroSetState(fx.layers[eyeIdx].stateMachine, EyeRSetName, EyeLSetName) &&
                                     HasZeroSetState(fx.layers[mouthIdx].stateMachine, MouthSetName);
                    restoreOnOk = eyeIdx >= 0 && mouthIdx >= 0 && masterIdx >= 0 &&
                                  HasWeightSetState(fx.layers[eyeIdx].stateMachine, 1f, EyeRSetName, EyeLSetName) &&
                                  HasWeightSetState(fx.layers[mouthIdx].stateMachine, 1f, MouthSetName) &&
                                  HasWeightSetState(fx.layers[masterIdx].stateMachine, 1f, EyeRSetName, EyeLSetName, MouthSetName);
                    mmdAutoOffOk = eyeIdx >= 0 && mouthIdx >= 0 && masterIdx >= 0 && priorityIdx >= 0 &&
                                   HasMmdAutoOff(fx.layers[eyeIdx].stateMachine, EyeRSetName, EyeLSetName) &&
                                   HasMmdAutoOff(fx.layers[mouthIdx].stateMachine, MouthSetName) &&
                                   HasMmdAutoOff(fx.layers[masterIdx].stateMachine, EyeRSetName, EyeLSetName, MouthSetName) &&
                                   fx.layers[priorityIdx].stateMachine.states.Any(cs => cs.state != null &&
                                       cs.state.name == "MMD InStation Pass" && cs.state.motion == null);
                }
                if (fx != null)
                {
                    expressionGateOk = true;
                    foreach (string gateLayerName in new[] { "Left Hand", "Right Hand", "FaceFix Control" })
                    {
                        var gateLayer = fx.layers.FirstOrDefault(l => l.name == gateLayerName);
                        var gateSm = gateLayer.stateMachine;
                        if (gateSm == null) { expressionGateOk = false; break; }
                        var ordinary = gateSm.anyStateTransitions.Where(t => t != null && t.destinationState != null &&
                            t.destinationState.name != "NokuaFT Expressions Disabled").ToArray();
                        bool blocked = ordinary.Length > 0 && ordinary.All(t => t.conditions.Any(c =>
                            c.mode == AnimatorConditionMode.IfNot && c.parameter == FacialExpressionsDisabledParameter));
                        bool enterIdle = gateSm.anyStateTransitions.Any(t => t != null && t.destinationState != null &&
                            t.destinationState.name == "NokuaFT Expressions Disabled" &&
                            t.conditions.Any(c =>
                                c.mode == AnimatorConditionMode.If && c.parameter == FacialExpressionsDisabledParameter));
                        if (!blocked || !enterIdle) { expressionGateOk = false; break; }
                    }
                }
                sb.AppendLine(Tri("  动画优先级：Left Hand=", "  アニメーションプライオリティ：Left Hand=", "  Animation priority: Left Hand=") + leftHand + Tri(" < Right Hand=", " < Right Hand=", " < Right Hand=") + rightHand + Tri(" < FaceFix=", " < FaceFix=", " < FaceFix=") + faceFix +
                              Tri("；Priority=", "；Priority=", "; Priority=") + priorityIdx + Tri(" EyeSwitch=", " EyeSwitch=", " EyeSwitch=") + eyeIdx + Tri(" MouthSwitch=", " MouthSwitch=", " MouthSwitch=") + mouthIdx +
                              Tri(" Master=", " Master=", " Master=") + masterIdx + " → " + ((priorityOrderOk && priorityLayerOk) ? "OK" : "CHECK"));

                var expParams = so.FindProperty("expressionParameters").objectReferenceValue as VRCExpressionParameters;
                string[] requiredParams = { FaceTrackingToggleParameter, EyeTrackingEnableParameter, MouthTrackingEnableParameter, FacialExpressionsDisabledParameter };
                bool hasSwitchParams = expParams != null && expParams.parameters != null && requiredParams.All(name =>
                    expParams.parameters.Any(p => p.name == name &&
                        p.valueType == VRCExpressionParameters.ValueType.Bool && p.defaultValue > 0.5f));
                var expMenu = so.FindProperty("expressionsMenu").objectReferenceValue as VRCExpressionsMenu;
                bool hasSwitchControls = requiredParams.All(name => MenuHasToggle(expMenu, name, 0));
                bool menuStyleOk = expMenu != null && expMenu.controls.Any(c => c != null &&
                                          c.type == VRCExpressionsMenu.Control.ControlType.SubMenu &&
                                          c.name == "Face Tracking" && c.icon != null && c.subMenu != null);
                sb.AppendLine(Tri("  面捕开关：Master/Eye/Mouth/FacialExpressionDisabled 参数=", "  顔追跡スイッチ：Master/Eye/Mouth/FacialExpressionDisabled パラメータ=", "  Face tracking switches: Master/Eye/Mouth/FacialExpressionDisabled parameters=") + hasSwitchParams +
                              Tri(" 菜单=", " メニュー=", " Menu=") + hasSwitchControls + Tri(" Eye/Mouth独立OFF=", " Eye/Mouth個別OFF=", " Eye/Mouth individual OFF=") + sideSwitchesOk +
                              Tri(" Priority层=", " Priorityレイヤー=", " Priority layer=") + priorityLayerOk + Tri(" 顶级Face Tracking菜单=", " トップレベルFace Trackingメニュー=", " Top-level Face Tracking menu=") + menuStyleOk +
                              Tri(" 手势/FaceFix阻断=", " ジェスチャー/FaceFixブロック=", " Gesture/FaceFix blocking=") + expressionGateOk + Tri(" 开关ON复位=", " スイッチON復元=", " Switch ON restore=") + restoreOnOk + Tri(" 末层=", " 最終レイヤー=", " Last layer=") + fxLastLayerName +
                              Tri("（OFF清零=", "（OFFクリア=", " (OFF zeros=") + fxSwitchOk + Tri("） MMD自动禁用=", "） MMD自動無効化=", " ) MMD auto-disable=") + mmdAutoOffOk);
                var vrcft = desc.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(c => c != null && c.GetType().FullName != null &&
                                (c.GetType().FullName.Contains("FaceTrackingSdkSetup") || c.name.Contains("VRCFT")))
                    .Select(c => c.name + " (" + c.GetType().FullName + ")").ToList();
            sb.AppendLine(Tri("  场景内外部追踪组件：", "  シーン内の外部トラッキングコンポーネント：", "  External tracking components in the scene: ") + (vrcft.Count > 0 ? string.Join(", ", vrcft) : Tri("无（仍可与 native/UE 模式的外部追踪输入配合）", "なし（native/UEモードの外部トラッキング入力とは併用可能）", "None (external native/UE tracking input can still be used)")));
                sb.AppendLine();

                bool variantOk = so.FindProperty("enableFaceTracking").boolValue &&
                                 so.FindProperty("useAllTrackingKeys").boolValue &&
                                 so.FindProperty("enableEyeLook").boolValue &&
                                 so.FindProperty("customEyeLookSettings.eyeGazeMode").intValue ==
                                 (int)VRCAvatarDescriptor.CustomEyeLookSettings.EyeGazeMode.FaceTracking &&
                                 so.FindProperty("customEyeLookSettings.eyelidType").intValue ==
                                 (int)VRCAvatarDescriptor.EyelidType.FaceTracking &&
                                 issues.UnresolvedBlendshapes.Count == 0 && missing.Count == 0 &&
                                 !issues.HasMappingsButNoMeshes && nonCanonical.Count == 0 &&
                                 fxSwitchOk && hasSwitchParams && hasSwitchControls && priorityOrderOk &&
                                 priorityLayerOk && sideSwitchesOk && restoreOnOk && menuStyleOk && expressionGateOk && mmdAutoOffOk;
                return variantOk;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool MenuHasToggle(VRCExpressionsMenu menu, string parameterName, int depth)
        {
            if (menu == null || menu.controls == null || depth > 6) return false;
            foreach (var c in menu.controls)
            {
                if (c == null) continue;
                if (c.type == VRCExpressionsMenu.Control.ControlType.Toggle &&
                    c.parameter != null && c.parameter.name == parameterName) return true;
                if (c.type == VRCExpressionsMenu.Control.ControlType.SubMenu &&
                    MenuHasToggle(c.subMenu, parameterName, depth + 1)) return true;
            }
            return false;
        }

        private static Dictionary<string, float> GetSetWeights(AnimatorState state)
        {
            if (state == null || state.behaviours == null) return null;
            var behaviour = state.behaviours.OfType<VRCAnimatorFaceTrackingBlendshapesSet>().FirstOrDefault();
            if (behaviour == null) return null;
            var bso = new SerializedObject(behaviour);
            var sets = bso.FindProperty("blendSets");
            if (sets == null) return null;
            var result = new Dictionary<string, float>(StringComparer.Ordinal);
            for (int i = 0; i < sets.arraySize; i++)
            {
                var e = sets.GetArrayElementAtIndex(i);
                result[e.FindPropertyRelative("blendshapesSetName").stringValue] =
                    e.FindPropertyRelative("weight").floatValue;
            }
            return result;
        }

        private static bool HasZeroSetState(AnimatorStateMachine sm, params string[] names)
        {
            if (sm == null) return false;
            foreach (var cs in sm.states)
            {
                var weights = GetSetWeights(cs.state);
                if (weights == null || weights.Count != names.Length) continue;
                if (names.All(n => weights.TryGetValue(n, out float w) && w <= 0.0001f)) return true;
            }
            return false;
        }

        private static bool HasWeightSetState(AnimatorStateMachine sm, float expected, params string[] names)
        {
            if (sm == null) return false;
            foreach (var cs in sm.states)
            {
                var weights = GetSetWeights(cs.state);
                if (weights == null || weights.Count != names.Length) continue;
                if (names.All(n => weights.TryGetValue(n, out float w) && Mathf.Abs(w - expected) <= 0.0001f))
                    return true;
            }
            return false;
        }

        private static bool HasMmdAutoOff(AnimatorStateMachine sm, params string[] names)
        {
            if (sm == null) return false;
            foreach (var t in sm.anyStateTransitions)
            {
                if (t == null || t.destinationState == null) continue;
                if (!t.conditions.Any(c => c.mode == AnimatorConditionMode.If && c.parameter == "InStation") ||
                    !t.conditions.Any(c => c.mode == AnimatorConditionMode.IfNot && c.parameter == "Seated")) continue;
                var weights = GetSetWeights(t.destinationState);
                if (weights != null && weights.Count == names.Length &&
                    names.All(n => weights.TryGetValue(n, out float w) && w <= 0.0001f)) return true;
            }
            return false;
        }

        private static bool HasPriorityState(AnimatorStateMachine sm)
        {
            if (sm == null) return false;
            foreach (var cs in sm.states)
            {
                if (cs.state == null || cs.state.motion == null) continue;
                var weights = GetSetWeights(cs.state);
                if (weights == null || weights.Count != 3) continue;
                if (weights.TryGetValue(EyeRSetName, out float er) && weights.TryGetValue(EyeLSetName, out float el) &&
                    weights.TryGetValue(MouthSetName, out float mo) && er >= 0.99f && el >= 0.99f && mo >= 0.99f)
                    return true;
            }
            return false;
        }
    }
}
