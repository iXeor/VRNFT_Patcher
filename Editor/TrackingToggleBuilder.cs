using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VRNFT_Patcher
{
    /// <summary>Shared builder for the 4 legacy-style tracking switches on generic Profile patched avatars.</summary>
    public static class TrackingToggleBuilder
    {
        public const string EnableParam = "VRNFT_Enable";
        public const string EyeEnableParam = "VRNFT_EyeEnable";
        public const string MouthEnableParam = "VRNFT_MouthEnable";
        public const string PriorityDisableParam = "VRNFT_FacialExpressionsDisabled";
        public const string EyeRSetName = "NativeFT_Eye_R";
        public const string EyeLSetName = "NativeFT_Eye_L";
        public const string MouthSetName = "NativeFT_Mouth";
        public const string FaceMenuName = "Face Tracking";
        private const string MasterLayer = "VRNFT Face Tracking Switch";
        private const string EyeLayer = "VRNFT Eye Tracking Switch";
        private const string MouthLayer = "VRNFT Mouth Tracking Switch";
        private const string PriorityLayer = "VRNFT Face Tracking Priority";
        private const string TrackingCopyPrefix = "NativeFT_Tracking_";
        private static string Icon(string n) { return "Assets/39milli/VRNFT_Patcher/Editor/Common/Icons/" + n; }
        private static string IconRoot(string iconSet)
        {
            const string common = "Assets/39milli/VRNFT_Patcher/Editor/Common/Icons/";
            if (string.IsNullOrEmpty(iconSet)) return common;
            string dir = "Assets/39milli/VRNFT_Patcher/Editor/Characters/" + iconSet + "/Icons/";
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "Icon_FaceTracking.png") != null ? dir : common;
        }

        public static void Install(VRCAvatarDescriptor desc, SerializedObject so, string safe, string outDir, string iconSet = null)
        {
            Directory.CreateDirectory(outDir); AssetDatabase.Refresh();
            if (string.IsNullOrEmpty(safe)) throw new ArgumentException("safe name required");
            var baseLayers = so.FindProperty("baseAnimationLayers");
            AnimatorController srcFx = null;
            if (baseLayers != null) for (int i = 0; i < baseLayers.arraySize; i++)
            {
                var e = baseLayers.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("type").intValue == 5) { srcFx = e.FindPropertyRelative("animatorController").objectReferenceValue as AnimatorController; break; }
            }
            if (srcFx == null) throw new InvalidOperationException("No FX Animator Controller on the avatar; cannot add Face Tracking switches.");
            string srcFxPath = AssetDatabase.GetAssetPath(srcFx);
            string fxPath = outDir + "/" + safe + "_FT_FX.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(fxPath) != null) AssetDatabase.DeleteAsset(fxPath);
            if (!AssetDatabase.CopyAsset(srcFxPath, fxPath)) throw new InvalidOperationException("Could not copy avatar FX controller.");
            var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>(fxPath);
            EnableGesturePriority(fx, so, safe, outDir);
            AddGatedTrackingSwitchLayer(fx, EyeLayer, EyeEnableParam, EyeRSetName, EyeLSetName);
            AddGatedTrackingSwitchLayer(fx, MouthLayer, MouthEnableParam, MouthSetName);
            AddMasterTrackingSwitchLayer(fx);
            EditorUtility.SetDirty(fx);

            // Parameters copy
            var srcParams = so.FindProperty("expressionParameters").objectReferenceValue as VRCExpressionParameters;
            VRCExpressionParameters parameters;
            string paramPath = outDir + "/" + safe + "_Parameters.asset";
            if (srcParams != null)
            {
                string sp = AssetDatabase.GetAssetPath(srcParams);
                if (AssetDatabase.LoadAssetAtPath<VRCExpressionParameters>(paramPath) != null) AssetDatabase.DeleteAsset(paramPath);
                if (!AssetDatabase.CopyAsset(sp, paramPath)) throw new InvalidOperationException("Could not copy Expression Parameters.");
                parameters = AssetDatabase.LoadAssetAtPath<VRCExpressionParameters>(paramPath);
            }
            else { parameters = ScriptableObject.CreateInstance<VRCExpressionParameters>(); parameters.parameters = new VRCExpressionParameters.Parameter[0]; AssetDatabase.CreateAsset(parameters, paramPath); }
            var list = (parameters.parameters ?? new VRCExpressionParameters.Parameter[0]).ToList();
            foreach (var p in new[]{ EnableParam, EyeEnableParam, MouthEnableParam, PriorityDisableParam })
            {
                list.RemoveAll(x => x.name == p);
                list.Add(new VRCExpressionParameters.Parameter { name = p, valueType = VRCExpressionParameters.ValueType.Bool, defaultValue = 1f, saved = p != PriorityDisableParam, networkSynced = true });
            }
            parameters.parameters = list.ToArray();
            var pso = new SerializedObject(parameters); var arr = pso.FindProperty("parameters");
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i); string n = e.FindPropertyRelative("name").stringValue;
                if (n == EnableParam || n == EyeEnableParam || n == MouthEnableParam || n == PriorityDisableParam)
                { var bw = e.FindPropertyRelative("bitWidth"); if (bw != null) bw.intValue = 1; }
            }
            pso.ApplyModifiedPropertiesWithoutUndo();
            if (parameters.CalcTotalCost() > VRCExpressionParameters.MAX_PARAMETER_COST) throw new InvalidOperationException("Expression Parameters would exceed VRChat limit after adding Face Tracking switches.");
            EditorUtility.SetDirty(parameters);

            string iconRoot = IconRoot(iconSet);
            var faceIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconRoot + "Icon_FaceTracking.png");
            var eyeIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconRoot + "Icon_EyeTracking.png");
            var mouthIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconRoot + "Icon_MouthTracking.png");
            var priorityIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconRoot + "Icon_ExpressionPriority.png");
            if (!faceIcon || !eyeIcon || !mouthIcon || !priorityIcon) throw new InvalidOperationException("Missing VRNFT switch icons at " + iconRoot + "Icon_FaceTracking.png");
            string facePath = outDir + "/" + safe + "_FaceTrackingMenu.asset";
            if (AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(facePath) != null) AssetDatabase.DeleteAsset(facePath);
            var faceMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); faceMenu.name = safe + "_FaceTrackingMenu";
            faceMenu.controls.Add(Toggle("Face Tracking", EnableParam, faceIcon));
            faceMenu.controls.Add(Toggle("Eye Tracking", EyeEnableParam, eyeIcon));
            faceMenu.controls.Add(Toggle("Mouth Tracking", MouthEnableParam, mouthIcon));
            faceMenu.controls.Add(Toggle("Facial Expression Disabled", PriorityDisableParam, priorityIcon));
            AssetDatabase.CreateAsset(faceMenu, facePath);

            var srcMenu = so.FindProperty("expressionsMenu").objectReferenceValue as VRCExpressionsMenu;
            VRCExpressionsMenu root = null;
            string menuPath = outDir + "/" + safe + "_Menu.asset";
            if (srcMenu != null)
            {
                string smp = AssetDatabase.GetAssetPath(srcMenu);
                if (AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(menuPath) != null) AssetDatabase.DeleteAsset(menuPath);
                if (!AssetDatabase.CopyAsset(smp, menuPath)) throw new InvalidOperationException("Could not copy Expressions Menu.");
                root = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(menuPath);
            }
            var faceControl = new VRCExpressionsMenu.Control { name = FaceMenuName, icon = faceIcon, type = VRCExpressionsMenu.Control.ControlType.SubMenu, parameter = new VRCExpressionsMenu.Control.Parameter { name = "" }, value = 1f, subMenu = faceMenu };
            VRCExpressionsMenu descriptorMenu;
            if (root == null) { descriptorMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); descriptorMenu.controls.Add(faceControl); AssetDatabase.CreateAsset(descriptorMenu, menuPath); }
            else if (root.controls.Count < 8) { root.controls.Add(faceControl); descriptorMenu = root; }
            else
            {
                string wrapPath = outDir + "/" + safe + "_MenuRoot.asset";
                if (AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(wrapPath) != null) AssetDatabase.DeleteAsset(wrapPath);
                var wrap = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); wrap.name = safe + "_MenuRoot";
                wrap.controls.Add(new VRCExpressionsMenu.Control { name = "Avatar Menus", icon = faceIcon, type = VRCExpressionsMenu.Control.ControlType.SubMenu, parameter = new VRCExpressionsMenu.Control.Parameter { name = "" }, value = 1f, subMenu = root });
                wrap.controls.Add(faceControl);
                AssetDatabase.CreateAsset(wrap, wrapPath); descriptorMenu = wrap;
            }
            so.FindProperty("expressionsMenu").objectReferenceValue = descriptorMenu;
            so.FindProperty("expressionParameters").objectReferenceValue = parameters;
            var mso = new SerializedObject(descriptorMenu); var mp = mso.FindProperty("Parameters"); if (mp != null) mp.objectReferenceValue = parameters; mso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(descriptorMenu); EditorUtility.SetDirty(faceMenu);
            for (int i = 0; i < baseLayers.arraySize; i++) { var e = baseLayers.GetArrayElementAtIndex(i); if (e.FindPropertyRelative("type").intValue == 5) { e.FindPropertyRelative("animatorController").objectReferenceValue = fx; break; } }
            Debug.Log("[VRNFT_Patcher] Added Face Tracking switches to " + safe);
        }

        private static VRCExpressionsMenu.Control Toggle(string label, string param, Texture2D icon)
        { return new VRCExpressionsMenu.Control { name = label, icon = icon, type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = new VRCExpressionsMenu.Control.Parameter { name = param }, value = 1f }; }

        private static void EnsureBool(AnimatorController c, string n, bool d) { if (c.parameters.Any(p => p.name == n)) return; c.AddParameter(new AnimatorControllerParameter { name = n, type = AnimatorControllerParameterType.Bool, defaultBool = d }); }
        private static AnimatorStateMachine EmptyLayer(AnimatorController c, string n) { var sm = new AnimatorStateMachine { name = n, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(sm, c); c.AddLayer(new AnimatorControllerLayer { name = n, defaultWeight = 1f, blendingMode = AnimatorLayerBlendingMode.Override, stateMachine = sm }); return c.layers[c.layers.Length - 1].stateMachine; }
        private static void AnyTransition(AnimatorStateMachine sm, AnimatorState dest, params (string P, bool V)[] cs) { var t = sm.AddAnyStateTransition(dest); t.hasExitTime = false; t.exitTime = 0f; t.duration = 0f; t.hasFixedDuration = true; t.canTransitionToSelf = false; foreach (var c in cs) t.AddCondition(c.V ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, c.P); EditorUtility.SetDirty(t); }
        // Keep native Face Tracking above the original gesture / expression layers.
        // A final priority layer resets the original gesture-driven shapes to their default
        // weights while VRNFT_FacialExpressionsDisabled is ON. Faces driven by gesture clips
        // are copied to dedicated NativeFT_Tracking_* shapes so the reset cannot cancel the
        // native Face Tracking output that uses those copies.
        private static void EnableGesturePriority(AnimatorController fx, SerializedObject so, string safe, string outDir)
        {
            ForceFaceTrackingControls(fx, so);
            var bindings = new Dictionary<string, EditorCurveBinding>(StringComparer.Ordinal);
            foreach (var layer in fx.layers)
            {
                if (layer.name.StartsWith("VRNFT ", StringComparison.Ordinal)) continue;
                if (layer.stateMachine != null) CollectGestureBindings(layer.stateMachine, bindings, new HashSet<Motion>(), 0);
            }
            // Some avatars put their hand-gesture facial expressions in the Gesture/Action
            // playable controllers instead of FX. Collect those shape curves too, so the final
            // priority reset (and the NativeFT_Tracking_* copy protection) covers them as well.
            var baseLayers = so.FindProperty("baseAnimationLayers");
            if (baseLayers != null) for (int bi = 0; bi < baseLayers.arraySize; bi++)
            {
                var baseLayer = baseLayers.GetArrayElementAtIndex(bi);
                var controller = baseLayer.FindPropertyRelative("animatorController").objectReferenceValue as AnimatorController;
                if (controller == null || controller == fx) continue;
                foreach (var layer in controller.layers)
                {
                    if (layer.name.StartsWith("VRNFT ", StringComparison.Ordinal)) continue;
                    if (layer.stateMachine != null) CollectGestureBindings(layer.stateMachine, bindings, new HashSet<Motion>(), 0);
                }
            }
            if (bindings.Count == 0) return;

            var meshProp = so.FindProperty("faceTrackingMeshes");
            if (meshProp == null || meshProp.arraySize == 0) throw new InvalidOperationException("No Face Tracking mesh assigned.");
            var body = meshProp.GetArrayElementAtIndex(0).objectReferenceValue as SkinnedMeshRenderer;
            if (body == null || body.sharedMesh == null) throw new InvalidOperationException("No Face Tracking mesh renderer assigned.");
            var mesh = body.sharedMesh;

            // Base weights are captured before any tracking copies are appended.
            var defaultWeights = new Dictionary<string, float>(StringComparer.Ordinal);
            for (int i = 0; i < mesh.blendShapeCount; i++) defaultWeights[mesh.GetBlendShapeName(i)] = body.GetBlendShapeWeight(i);

            var gestureShapes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var b in bindings.Values)
                if (b.type == typeof(SkinnedMeshRenderer) && b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal))
                    gestureShapes.Add(b.propertyName.Substring("blendShape.".Length));

            var sets = so.FindProperty("faceTrackingBlendshapesSetList");
            var mapped = new HashSet<string>(StringComparer.Ordinal);
            if (sets != null) for (int si = 0; si < sets.arraySize; si++)
            {
                var arr = sets.GetArrayElementAtIndex(si).FindPropertyRelative("faceTrackingBlendshapeNames");
                if (arr == null) continue;
                for (int i = 0; i < arr.arraySize; i++) { var n = arr.GetArrayElementAtIndex(i).stringValue; if (!string.IsNullOrEmpty(n)) mapped.Add(n); }
            }
            var copyMap = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string orig in mapped.OrderBy(x => x, StringComparer.Ordinal))
            {
                if (!gestureShapes.Contains(orig) || !defaultWeights.ContainsKey(orig)) continue;
                int src = mesh.GetBlendShapeIndex(orig); if (src < 0) continue;
                string copy = TrackingCopyPrefix + orig;
                if (mesh.GetBlendShapeIndex(copy) < 0)
                {
                    int frames = mesh.GetBlendShapeFrameCount(src);
                    for (int f = 0; f < frames; f++)
                    {
                        var dv = new Vector3[mesh.vertexCount]; var dn = new Vector3[mesh.vertexCount]; var dt = new Vector3[mesh.vertexCount];
                        mesh.GetBlendShapeFrameVertices(src, f, dv, dn, dt);
                        mesh.AddBlendShapeFrame(copy, mesh.GetBlendShapeFrameWeight(src, f), dv, dn, dt);
                    }
                }
                copyMap[orig] = copy;
            }
            if (copyMap.Count > 0)
            {
                if (sets != null) for (int si = 0; si < sets.arraySize; si++)
                {
                    var arr = sets.GetArrayElementAtIndex(si).FindPropertyRelative("faceTrackingBlendshapeNames");
                    if (arr == null) continue;
                    for (int i = 0; i < arr.arraySize; i++)
                    {
                        var sp = arr.GetArrayElementAtIndex(i); string cp;
                        if (copyMap.TryGetValue(sp.stringValue, out cp)) sp.stringValue = cp;
                    }
                }
                EditorUtility.SetDirty(mesh);
            }

            var clip = new AnimationClip { name = safe + "_FT_GestureNeutral", frameRate = 60f };
            int curves = 0;
            foreach (var b in bindings.Values)
            {
                if (b.type != typeof(SkinnedMeshRenderer) || !b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal)) continue;
                string shape = b.propertyName.Substring("blendShape.".Length); float w;
                if (!defaultWeights.TryGetValue(shape, out w)) continue;
                AnimationUtility.SetEditorCurve(clip, b, AnimationCurve.Constant(0f, 1f / 60f, w)); curves++;
            }
            if (curves == 0) return;
            string clipPath = outDir + "/" + safe + "_FT_GestureNeutral.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null) AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            // Add only transition conditions (no blocking state), so gestures resume immediately when enabled.
            BlockGestureTransitions(fx);
            AddTrackingPriorityLayer(fx, clip);
            Debug.Log("[VRNFT_Patcher] Expression priority for " + safe + ": reset " + curves + " gesture curves, tracking copies " + copyMap.Count);
        }

        private static void ForceFaceTrackingControls(AnimatorController fx, SerializedObject descriptorSo)
        {
            // VRChat's gesture/emote animations may carry VRCAnimatorTrackingControl states with
            // trackingEyes / trackingMouth set to Animation. While such a state is active the
            // native face-tracking stream stops updating and the face appears frozen at the last
            // pose. Keep eyes/mouth tracking in Tracking mode in every original controller layer.
            // Modify only the patched FX controller copy. Original base Animation Layer
            // controllers may be shared with the unpatched avatar and must not be edited in place.
            foreach (var layer in fx.layers)
            {
                if (string.IsNullOrEmpty(layer.name) || layer.name.StartsWith("VRNFT ", StringComparison.Ordinal)) continue;
                ForceTrackingControlsIn(layer.stateMachine);
            }
            EditorUtility.SetDirty(fx);
        }

        private static void ForceTrackingControlsIn(AnimatorStateMachine sm)
        {
            if (sm == null) return;
            foreach (var cs in sm.states)
            {
                if (cs.state == null || cs.state.behaviours == null) continue;
                foreach (var b in cs.state.behaviours)
                {
                    if (b == null || b.GetType().FullName != "VRC.SDK3.Avatars.Components.VRCAnimatorTrackingControl") continue;
                    var bso = new SerializedObject(b);
                    var eyes = bso.FindProperty("trackingEyes"); if (eyes != null) eyes.intValue = 1;
                    var mouth = bso.FindProperty("trackingMouth"); if (mouth != null) mouth.intValue = 1;
                    bso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(b);
                }
            }
            foreach (var ch in sm.stateMachines) if (ch.stateMachine != null) ForceTrackingControlsIn(ch.stateMachine);
        }

        private static void CollectGestureBindings(AnimatorStateMachine sm, Dictionary<string, EditorCurveBinding> bindings, HashSet<Motion> visited, int depth)
        {
            if (sm == null || depth > 14) return;
            foreach (var cs in sm.states) if (cs.state != null) CollectGestureMotion(cs.state.motion, bindings, visited);
            foreach (var child in sm.stateMachines) if (child.stateMachine != null) CollectGestureBindings(child.stateMachine, bindings, visited, depth + 1);
        }

        private static void CollectGestureMotion(Motion motion, Dictionary<string, EditorCurveBinding> bindings, HashSet<Motion> visited)
        {
            if (motion == null || !visited.Add(motion)) return;
            if (motion is AnimationClip clip)
            {
                foreach (var b in AnimationUtility.GetCurveBindings(clip))
                {
                    if (b.type != typeof(SkinnedMeshRenderer) || !b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal)) continue;
                    string key = b.path + "|" + b.propertyName;
                    if (!bindings.ContainsKey(key)) bindings[key] = b;
                }
            }
            else if (motion is BlendTree tree)
            {
                foreach (var c in tree.children) CollectGestureMotion(c.motion, bindings, visited);
            }
        }

        private static bool IsGestureExpressionLayer(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n == "left hand" || n == "right hand" || n.Contains("facefix") || n.Contains("face fix") || n.Contains("facial") ||
                   n.Contains("face emote") || n.Contains("emote") || n.Contains("blink") || n.Contains("mouth morph");
        }

        private static void BlockGestureTransitions(AnimatorController fx)
        {
            foreach (var layer in fx.layers)
            {
                if (string.IsNullOrEmpty(layer.name) || layer.name.StartsWith("VRNFT ", StringComparison.Ordinal)) continue;
                if (!IsGestureExpressionLayer(layer.name)) continue;
                var sm = layer.stateMachine; if (sm == null) continue;
                foreach (var t in sm.anyStateTransitions)
                {
                    if (t == null) continue;
                    if (!t.conditions.Any(c => c.mode == AnimatorConditionMode.IfNot && c.parameter == PriorityDisableParam))
                        t.AddCondition(AnimatorConditionMode.IfNot, 0f, PriorityDisableParam);
                    EditorUtility.SetDirty(t);
                }
                EditorUtility.SetDirty(sm);
            }
        }

        private static void AddTrackingPriorityLayer(AnimatorController c, AnimationClip neutralClip)
        {
            EnsureBool(c, PriorityDisableParam, true); EnsureBool(c, "InStation", false); EnsureBool(c, "Seated", false);
            var sm = EmptyLayer(c, PriorityLayer);
            var priority = sm.AddState("Face Tracking Priority", new Vector3(320, 0, 0));
            priority.writeDefaultValues = false;
            priority.motion = neutralClip;
            sm.defaultState = priority;
            // This final layer is intentionally always active. Gesture states may still run
            // (or be gated by the menu), but their shape curves are reset every frame, so they
            // can never override native Face Tracking. No state transitions means no toggle-cycle bug.
            EditorUtility.SetDirty(priority); EditorUtility.SetDirty(sm); EditorUtility.SetDirty(c);
        }

        private static void AttachWeights(AnimatorController c, AnimatorState st, string dbg, params (string Set, float Weight)[] entries)
        {
            var b = st.AddStateMachineBehaviour<VRC.SDK3.Avatars.Components.VRCAnimatorFaceTrackingBlendshapesSet>(); b.debugString = dbg;
            var so = new SerializedObject(b); var arr = so.FindProperty("blendSets"); if (arr == null) throw new InvalidOperationException("Cannot access blendSets");
            arr.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++) { var e = arr.GetArrayElementAtIndex(i); Set(e,"type",0); Set(e,"sourceParameter",""); Set(e,"blendshapesSetName",entries[i].Set); Set(e,"weight",entries[i].Weight); Set(e,"convertRange",0); Set(e,"sourceMin",0f); Set(e,"sourceMax",1f); Set(e,"destMin",0f); Set(e,"destMax",1f); Set(e,"lerpSpeed",0f); }
            so.ApplyModifiedPropertiesWithoutUndo(); if (!AssetDatabase.Contains(b)) AssetDatabase.AddObjectToAsset(b, c); EditorUtility.SetDirty(b);
        }
        private static void Set(SerializedProperty p, string n, object v) { var q = p.FindPropertyRelative(n); if (q == null) return; if (v is int) q.intValue = (int)v; else if (v is float) q.floatValue = (float)v; else q.stringValue = (string)v; }
        private static void Gated(AnimatorController c, string layer, string enable, params string[] sets)
        {
            EnsureBool(c, PriorityDisableParam, true); EnsureBool(c, enable, true); EnsureBool(c, "InStation", false); EnsureBool(c, "Seated", false);
            var sm = EmptyLayer(c, layer); var on = sm.AddState("ON", new Vector3(320,0,0)); var off = sm.AddState("OFF", new Vector3(320,110,0));
            on.writeDefaultValues = false; off.writeDefaultValues = false;
            AttachWeights(c, on, layer + " ON", sets.Select(n => (n, 1f)).ToArray()); AttachWeights(c, off, layer + " OFF", sets.Select(n => (n, 0f)).ToArray());
            AnyTransition(sm, off, ("InStation", true), ("Seated", false));
            AnyTransition(sm, on, ("InStation", false), (enable, true)); AnyTransition(sm, on, ("Seated", true), (enable, true));
            AnyTransition(sm, off, ("InStation", false), (enable, false)); AnyTransition(sm, off, ("Seated", true), (enable, false));
            sm.defaultState = on; EditorUtility.SetDirty(on); EditorUtility.SetDirty(off); EditorUtility.SetDirty(sm); EditorUtility.SetDirty(c);
        }
        private static void AddGatedTrackingSwitchLayer(AnimatorController c, string layer, string enable, params string[] sets) { Gated(c, layer, enable, sets); }
        private static void AddMasterTrackingSwitchLayer(AnimatorController c)
        {
            EnsureBool(c, PriorityDisableParam, true); EnsureBool(c, EyeEnableParam, true); EnsureBool(c, MouthEnableParam, true); EnsureBool(c, EnableParam, true); EnsureBool(c, "InStation", false); EnsureBool(c, "Seated", false);
            var sm = EmptyLayer(c, MasterLayer); var off = sm.AddState("OFF", new Vector3(320,360,0)); off.writeDefaultValues = false; AttachWeights(c, off, "Master OFF", (EyeRSetName,0f),(EyeLSetName,0f),(MouthSetName,0f));
            AnyTransition(sm, off, ("InStation", true), ("Seated", false)); AnyTransition(sm, off, ("InStation", false), (EnableParam, false)); AnyTransition(sm, off, ("Seated", true), (EnableParam, false));
            AnimatorState allOn = null; int idx = 0;
            foreach (bool eye in new[]{true,false}) foreach (bool mouth in new[]{true,false})
            {
                string nm = eye && mouth ? "ON" : (eye ? "ON - Mouth OFF" : (mouth ? "ON - Eye OFF" : "ON - Eye & Mouth OFF"));
                var st = sm.AddState(nm, new Vector3(320,60 + idx*65, 0)); st.writeDefaultValues = false;
                var w = new List<(string Set,float Weight)>(); if (eye) { w.Add((EyeRSetName,1f)); w.Add((EyeLSetName,1f)); } if (mouth) w.Add((MouthSetName,1f)); if (!eye && !mouth) { w.Add((EyeRSetName,0f)); w.Add((EyeLSetName,0f)); w.Add((MouthSetName,0f)); }
                AttachWeights(c, st, nm, w.ToArray());
                AnyTransition(sm, st, ("InStation", false), (EnableParam, true), (EyeEnableParam, eye), (MouthEnableParam, mouth));
                AnyTransition(sm, st, ("Seated", true), (EnableParam, true), (EyeEnableParam, eye), (MouthEnableParam, mouth));
                if (eye && mouth) allOn = st; idx++;
            }
            sm.defaultState = allOn; EditorUtility.SetDirty(off); EditorUtility.SetDirty(sm); EditorUtility.SetDirty(c);
        }
    }
}
