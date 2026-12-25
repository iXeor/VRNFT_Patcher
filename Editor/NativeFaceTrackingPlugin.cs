using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace VRNFT_Patcher
{
    [Serializable]
    public class PatchResult
    {
        public bool Success;
        public string Summary;
        public string PrefabPath;
        public string MeshPath;
        public int KeyCount;
        public int DirectlyMapped;
        public int NoOpMapped;
        public List<string> Missing = new List<string>();
        [NonSerialized] public GameObject SceneInstance;
    }

    /// <summary>Implement this interface and add a default constructor to add a custom avatar adapter.</summary>
    public interface IFaceTrackingAdapter
    {
        string Id { get; }
        string DisplayName { get; }
        bool CanPatch(GameObject prefab);
        PatchResult Patch(GameObject prefab);
    }

    /// <summary>Optional: adapters that can patch an avatar instance already placed in a scene and replace it in place.</summary>
    public interface ISceneFaceTrackingAdapter : IFaceTrackingAdapter
    {
        PatchResult PatchScene(GameObject sceneInstance);
    }

    /// <summary>Optional provider layer for professionals who want to choose source shapes per FaceTrackingKey.</summary>
    public interface IFaceTrackingShapeProfile
    {
        string Id { get; }
        bool CanHandle(string prefabName, string[] shapeNames);
        string Choose(string faceTrackingKey, string[] shapeNames);
    }

    public static class FaceTrackingAdapters
    {
        /// <summary>Pick the most specific adapter for the dropped avatar. Dedicated character adapters take precedence over the generic one.</summary>
        public static IFaceTrackingAdapter Resolve(GameObject target)
        {
            if (target == null) return null;
            var all = All;
            return all.FirstOrDefault(a => !(a is GenericFaceTrackingAdapter) && a.CanPatch(target)) ?? all.FirstOrDefault(a => a.CanPatch(target));
        }

        public static List<IFaceTrackingAdapter> All
        {
            get
            {
                return TypeCache.GetTypesDerivedFrom<IFaceTrackingAdapter>()
                    .Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
                    .Select(t => { try { return (IFaceTrackingAdapter)Activator.CreateInstance(t); } catch { return null; } })
                    .Where(a => a != null).OrderBy(a => a.DisplayName).ToList();
            }
        }
    }

    public static class FaceTrackingProfiles
    {
        public static List<IFaceTrackingShapeProfile> All
        {
            get
            {
                var list = TypeCache.GetTypesDerivedFrom<IFaceTrackingShapeProfile>()
                    .Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null && t != typeof(NameHeuristicProfile) && t != typeof(JsonFileShapeProfile))
                    .Select(t => { try { return (IFaceTrackingShapeProfile)Activator.CreateInstance(t); } catch { return null; } })
                    .Where(a => a != null).Select(a => (IFaceTrackingShapeProfile)a).ToList();
                // Per-model profiles are plain JSON data: Assets/39milli/VRNFT_Patcher/Profiles/*.json
                string dir = Path.Combine(Application.dataPath, "39milli", "VRNFT_Patcher", "Profiles");
                if (Directory.Exists(dir))
                    foreach (string file in Directory.GetFiles(dir, "*.json").OrderBy(f => f))
                        try { list.Add(JsonFileShapeProfile.Load(file)); }
                        catch (Exception ex) { Debug.LogWarning("VRNFT_Patcher profile " + file + ": " + ex.Message); }
                list.Add(new NameHeuristicProfile());
                return list;
            }
        }
    }

    /// <summary>Data-driven per-model mapping. Schema: {id,displayName,match:[...],mappings:{Key:ShapeOrNull}}.</summary>
    public class JsonFileShapeProfile : IFaceTrackingShapeProfile
    {
        public string Id { get; set; } = "json"; public string DisplayName { get; set; } = "JSON profile"; public string IconSet { get; set; } = "";
        public string[] Match = new string[0]; public Dictionary<string, string> Mappings = new Dictionary<string, string>();
        public Dictionary<string, string> Recipes = new Dictionary<string, string>();
        public Dictionary<string, float> Amplitude = new Dictionary<string, float>();
        private readonly NameHeuristicProfile fallback = new NameHeuristicProfile();
        public bool CanHandle(string prefabName, string[] shapeNames)
        {
            if (Match.Length == 0) return false;
            foreach (var token in Match) if (!string.IsNullOrEmpty(token) && prefabName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
        public string Choose(string key, string[] names)
        {
            string value;
            if (Mappings.TryGetValue(key, out value) && !string.IsNullOrEmpty(value) && Array.IndexOf(names, value) >= 0) return value;
            return fallback.Choose(key, names);
        }
        public static JsonFileShapeProfile Load(string file)
        {
            string s = File.ReadAllText(file);
            var p = new JsonFileShapeProfile();
            var idm = System.Text.RegularExpressions.Regex.Match(s, "\\\"id\\\"\\s*:\\s*\\\"([^\\\"]*)\\\"");
            if (idm.Success) p.Id = idm.Groups[1].Value;
            var dnm = System.Text.RegularExpressions.Regex.Match(s, "\\\"displayName\\\"\\s*:\\s*\\\"([^\\\"]*)\\\"");
            if (dnm.Success) p.DisplayName = dnm.Groups[1].Value;
            var ism = System.Text.RegularExpressions.Regex.Match(s, "\\\"iconSet\\\"\\s*:\\s*\\\"([^\\\"]*)\\\"");
            if (ism.Success) p.IconSet = ism.Groups[1].Value;
            var mm = System.Text.RegularExpressions.Regex.Match(s, "\\\"match\\\"\\s*:\\s*\\[(.*?)\\]", System.Text.RegularExpressions.RegexOptions.Singleline);
            if (mm.Success) p.Match = System.Text.RegularExpressions.Regex.Matches(mm.Groups[1].Value, "\\\"([^\\\"]+)\\\"").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).ToArray();
            int mi = s.IndexOf("\"mappings\"", StringComparison.Ordinal);
            if (mi >= 0)
            {
                int open = s.IndexOf('{', mi); int depth = 0; bool inString = false; int end = -1;
                for (int i = open; i < s.Length; i++)
                {
                    char c = s[i];
                    if (c == '\"' && (i == 0 || s[i - 1] != '\\')) inString = !inString;
                    if (inString) continue;
                    if (c == '{') depth++; else if (c == '}') { depth--; if (depth == 0) { end = i; break; } }
                }
                string body = end > open ? s.Substring(open + 1, end - open - 1) : "";
                var rx = new System.Text.RegularExpressions.Regex("\\\"([^\\\"]+)\\\"\\s*:\\s*(?:\\\"([^\\\"]*)\\\"|null)");
                foreach (System.Text.RegularExpressions.Match m in rx.Matches(body))
                    p.Mappings[m.Groups[1].Value] = m.Groups[2].Success ? m.Groups[2].Value : null;
            }
            int rmi = s.IndexOf("\"recipes\"", StringComparison.Ordinal);
            if (rmi >= 0)
            {
                int open = s.IndexOf('{', rmi); int depth = 0; bool inString = false; int end = -1;
                for (int i = open; i < s.Length; i++)
                {
                    char c = s[i];
                    if (c == '\"' && (i == 0 || s[i - 1] != '\\')) inString = !inString;
                    if (inString) continue;
                    if (c == '{') depth++; else if (c == '}') { depth--; if (depth == 0) { end = i; break; } }
                }
                string body = end > open ? s.Substring(open + 1, end - open - 1) : "";
                foreach (System.Text.RegularExpressions.Match m in new System.Text.RegularExpressions.Regex("\\\"([^\\\"]+)\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"").Matches(body))
                    p.Recipes[m.Groups[1].Value] = m.Groups[2].Value;
            }
            int ami = s.IndexOf("\"amplitude\"", StringComparison.Ordinal);
            if (ami >= 0)
            {
                int open = s.IndexOf('{', ami); int depth = 0; bool inString = false; int end = -1;
                for (int i = open; i < s.Length; i++)
                {
                    char c = s[i];
                    if (c == '\"' && (i == 0 || s[i - 1] != '\\')) inString = !inString;
                    if (inString) continue;
                    if (c == '{') depth++; else if (c == '}') { depth--; if (depth == 0) { end = i; break; } }
                }
                string body = end > open ? s.Substring(open + 1, end - open - 1) : "";
                foreach (System.Text.RegularExpressions.Match m in new System.Text.RegularExpressions.Regex("\\\"([^\\\"]+)\\\"\\s*:\\s*([0-9]*\\.?[0-9]+)").Matches(body))
                {
                    float value;
                    if (float.TryParse(m.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value)) p.Amplitude[m.Groups[1].Value] = value;
                }
            }
            return p;
        }

        /// <summary>Recipe expression: "shapeA*0.6+shapeB*0.4" built as a dedicated generated blend shape.</summary>
        public static string BuildCompositeShape(Mesh mesh, Mesh baseMesh, string key, string expression)
        {
            string name = "NativeFT_Composite_" + key;
            if (mesh.GetBlendShapeIndex(name) >= 0) return name;
            var dv = new Vector3[mesh.vertexCount]; var dn = new Vector3[mesh.vertexCount]; var dt = new Vector3[mesh.vertexCount];
            bool any = false;
            foreach (var raw in expression.Split('+'))
            {
                string term = raw.Trim(); if (term.Length == 0) continue;
                string[] parts = term.Split('*'); string shape = parts[0].Trim(); if (shape.Length == 0) continue;
                float weight = 1f; if (parts.Length > 1) float.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out weight);
                int idx = baseMesh.GetBlendShapeIndex(shape); if (idx < 0) throw new InvalidOperationException("VRNFT composite recipe missing shape: " + shape);
                var td = new Vector3[mesh.vertexCount]; var tn = new Vector3[mesh.vertexCount]; var tt = new Vector3[mesh.vertexCount];
                baseMesh.GetBlendShapeFrameVertices(idx, 0, td, tn, tt);
                for (int v = 0; v < td.Length; v++) { dv[v] += td[v] * weight; dn[v] += tn[v] * weight; dt[v] += tt[v] * weight; }
                any = true;
            }
            if (!any) throw new InvalidOperationException("VRNFT composite recipe is empty: " + key);
            mesh.AddBlendShapeFrame(name, 100f, dv, dn, dt); EditorUtility.SetDirty(mesh);
            return name;
        }
    }

    /// <summary>Name-based fallback profile. Every key gets a target; unsupported keys use a zero-delta NoOp shape.</summary>
    public class NameHeuristicProfile : IFaceTrackingShapeProfile
    {
        public string Id { get { return "nativeft.name-heuristics"; } }
        public bool CanHandle(string prefabName, string[] shapeNames) { return true; }

        private static readonly Dictionary<string, string[]> Hints = new Dictionary<string, string[]>
        {
            {"EyeClosed", new[]{"eye_blink","eye_close","eyeclosed","blink"}},
            {"EyeWide", new[]{"eye_surprised","eye_wide","eyewide"}},
            {"EyeSquint", new[]{"eye_smile","eye_happy","eye_squint","eyecheek"}},
            {"EyeDilation", new[]{"eye_pupil_big","eye_pupil","mt_pup_big","pupil_big"}},
            {"EyeConstrict", new[]{"eye_pupil_small","eye_pupil","mt_pup_small","pupil_small"}},
            {"EyeLookUp", new[]{"eye_look_up","looking_up","lookup","look_up"}},
            {"EyeLookDown", new[]{"eye_look_down","looking_down","lookdown","look_down"}},
            {"EyeLookIn", new[]{"eye_look_left","eye_look_right","lookleft","lookright","eye_look"}},
            {"EyeLookOut", new[]{"eye_look_left","eye_look_right","lookleft","lookright","eye_look"}},
            {"BrowInnerUp", new[]{"eyebrow_up","brow_up","mt_brw_up"}},
            {"BrowOuterUp", new[]{"eyebrow_up","brow_up","mt_brw_up"}},
            {"BrowLowerer", new[]{"eyebrow_angry","eyebrow_down","brow_down","mt_brw_down"}},
            {"BrowPinch", new[]{"eyebrow_seriously","eyebrow_frown","mt_brw_angry"}},
            {"CheekPuff", new[]{"cheek_puff","cheek"}},
            {"CheekSuck", new[]{"cheek_suck","cheek_slim"}},
            {"CheekSquint", new[]{"eye_smile","cheek_smile","cheek_up"}},
            {"NoseSneer", new[]{"nose_up","nose_sneer"}},
            {"JawOpen", new[]{"mouth_a","mouth_o","mt_head_mth_aa","jaw_open"}},
            {"JawLeft", new[]{"jaw_left","mouth_left"}},
            {"JawRight", new[]{"jaw_right","mouth_right"}},
            {"JawForward", new[]{"jaw_forward","mouth_front","position_front"}},
            {"JawBackward", new[]{"jaw_backward","mouth_back","position_back"}},
            {"MouthCornerPull", new[]{"mouth_smile","mouth_niya","cornerup","corner_up"}},
            {"MouthCornerDepress", new[]{"mouth_angry","mouth_down","cornerdown","corner_down"}},
            {"MouthUpperUp", new[]{"mouth_up","upper_lip"}},
            {"MouthLowerDown", new[]{"mouth_down","lower_lip"}},
            {"MouthRaiserUpper", new[]{"mouth_up","upper_lip"}},
            {"MouthRaiserLower", new[]{"mouth_down","mouth_chin"}},
            {"MouthFrown", new[]{"mouth_angry","mouth_down","mouth_frown"}},
            {"MouthStretch", new[]{"mouth_wide","mouth_stretch"}},
            {"MouthTightener", new[]{"mouth_narrow","mouth_straight"}},
            {"MouthPress", new[]{"mouth_straight","mouth_narrow","mouth_musu"}},
            {"MouthDimple", new[]{"mouth_smile","mouth_niya"}},
            {"MouthSmile", new[]{"mouth_smile","mouth_up"}},
            {"LipPucker", new[]{"mouth_o_small","mouth_o","pucker"}},
            {"LipFunnel", new[]{"mouth_o","mouth_w","funnel"}},
            {"LipSuck", new[]{"mouth_narrow","mouth_suck"}},
            {"Tongue", new[]{"tongue"}},
            {"TongueOut", new[]{"tongue_1","tongue_tehepero","tongue"}},
            {"TongueUp", new[]{"tongue_position_up","tongue_up"}},
            {"TongueDown", new[]{"tongue_position_down","tongue_down"}},
            {"TongueLeft", new[]{"tongue_3_L","tongue_left"}},
            {"TongueRight", new[]{"tongue_3_R","tongue_right"}},
            {"TongueRoll", new[]{"tongue_3","tongue_long","tongue"}},
        };

        public string Choose(string key, string[] names)
        {
            var exact = names.FirstOrDefault(n => string.Equals(n, key, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(exact)) return exact;
            bool right = key.EndsWith("Right"); bool left = key.EndsWith("Left");
            string stem = key.EndsWith("Right") || key.EndsWith("Left") ? key.Substring(0, key.Length - 5) : key;
            if (stem.EndsWith("Inner")) stem = stem.Substring(0, stem.Length - 5);
            if (stem.EndsWith("Outer")) stem = stem.Substring(0, stem.Length - 5);
            if (stem.EndsWith("Raise")) stem = stem.Substring(0, stem.Length - 5) + "Raiser";
            string[] hints;
            if (!Hints.TryGetValue(stem, out hints))
            {
                string alt = stem.Replace("MouthCornerPull", "MouthCornerPull").Replace("MouthSmile", "MouthCornerPull").Replace("MouthFrown", "MouthCornerDepress").Replace("MouthTightener", "MouthPress");
                Hints.TryGetValue(alt, out hints);
            }
            if (hints == null) return null;
            var lowered = names.Select((n, i) => new { n, i, l = n.ToLowerInvariant() }).ToArray();
            foreach (var hint in hints)
            {
                var found = lowered.FirstOrDefault(x => x.l.Contains(hint) && (!right || !x.l.Contains("_l") && !x.l.Contains(".l") || x.l.Contains("_l")));
                if (found == null) continue;
                var side = lowered.Where(x => x.l.Contains(hint) && ((right && (x.l.EndsWith("_r") || x.l.EndsWith(".r") || x.l.EndsWith("right"))) || (left && (x.l.EndsWith("_l") || x.l.EndsWith(".l") || x.l.EndsWith("left"))))).FirstOrDefault();
                return side != null ? side.n : found.n;
            }
            return null;
        }
    }

    /// <summary>Default shared adapter. Patches a copy; the source prefab is never modified.</summary>
    /// <summary>Global amplitude limits so native tracking never drives a single source shape at extreme strength.</summary>
    public static class TrackingLimits
    {
        public static float For(VRCAvatarDescriptor.FaceTrackingKey key)
        {
            switch (key)
            {
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookUpLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookDownRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookDownLeft: return 0.42f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookOutRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookInRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookOutLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeLookInLeft: return 0.50f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeDilationRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeDilationLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeConstrictRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeConstrictLeft: return 0.45f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeSquintRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeSquintLeft: return 0.65f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeWideRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeWideLeft: return 0.80f;
                case VRCAvatarDescriptor.FaceTrackingKey.EyeClosedRight:
                case VRCAvatarDescriptor.FaceTrackingKey.EyeClosedLeft: return 1.0f;
                case VRCAvatarDescriptor.FaceTrackingKey.BrowInnerUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowInnerUpLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowOuterUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowOuterUpLeft: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.BrowPinchRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowPinchLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowLowererRight:
                case VRCAvatarDescriptor.FaceTrackingKey.BrowLowererLeft: return 0.60f;
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSquintRight:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSquintLeft: return 0.65f;
                case VRCAvatarDescriptor.FaceTrackingKey.CheekPuffRight:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekPuffLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSuckRight:
                case VRCAvatarDescriptor.FaceTrackingKey.CheekSuckLeft: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.NasalDilationRight:
                case VRCAvatarDescriptor.FaceTrackingKey.NasalDilationLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.NasalConstrictRight:
                case VRCAvatarDescriptor.FaceTrackingKey.NasalConstrictLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.NoseSneerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.NoseSneerLeft: return 0.50f;
                case VRCAvatarDescriptor.FaceTrackingKey.JawOpen: return 0.60f;
                case VRCAvatarDescriptor.FaceTrackingKey.JawRight:
                case VRCAvatarDescriptor.FaceTrackingKey.JawLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.JawForward:
                case VRCAvatarDescriptor.FaceTrackingKey.JawBackward: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.JawClench:
                case VRCAvatarDescriptor.FaceTrackingKey.JawMandibleRaise: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthClosed: return 0.90f;
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckLowerLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckCornerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipSuckCornerLeft: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipFunnelLowerLeft: return 0.40f;
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.LipPuckerLowerLeft: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperUpRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperUpLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperDeepenRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperDeepenLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthLowerDownRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthLowerDownLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthUpperLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthLowerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthLowerLeft: return 0.60f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthCornerPullRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthCornerPullLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthCornerSlantRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthCornerSlantLeft: return 0.65f;
                case VRCAvatarDescriptor.FaceTrackingKey.MouthFrownRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthFrownLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthStretchRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthStretchLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthDimpleRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthDimpleLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthRaiserUpper:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthRaiserLower:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthPressRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthPressLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthTightenerRight:
                case VRCAvatarDescriptor.FaceTrackingKey.MouthTightenerLeft: return 0.55f;
                case VRCAvatarDescriptor.FaceTrackingKey.TongueOut:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueUp:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueDown:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueRight:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueLeft:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueRoll: return 0.70f;
                case VRCAvatarDescriptor.FaceTrackingKey.TongueBendDown:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueCurlUp:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueSquish:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueFlat:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueTwistRight:
                case VRCAvatarDescriptor.FaceTrackingKey.TongueTwistLeft: return 0.45f;
                case VRCAvatarDescriptor.FaceTrackingKey.SoftPalateClose:
                case VRCAvatarDescriptor.FaceTrackingKey.ThroatSwallow:
                case VRCAvatarDescriptor.FaceTrackingKey.NeckFlexRight:
                case VRCAvatarDescriptor.FaceTrackingKey.NeckFlexLeft: return 0.20f;
                default: return 0.60f;
            }
        }
    }

    public class GenericFaceTrackingAdapter : IFaceTrackingAdapter, ISceneFaceTrackingAdapter
    {
        public string Id { get { return "nativeft.generic"; } }
        public string DisplayName { get { return "Native Face Tracking (generic 102-key baseline)"; } }
        public bool CanPatch(GameObject prefab)
        {
            return prefab != null && prefab.GetComponentInChildren<VRCAvatarDescriptor>(true) != null
                && prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.sharedMesh != null && s.sharedMesh.blendShapeCount > 0);
        }

        public PatchResult Patch(GameObject prefab) { return PatchCore(prefab, null); }

        /// <summary>Patch an avatar instance in the open scene and replace that instance with the patched prefab.</summary>
        public PatchResult PatchScene(GameObject sceneInstance)
        {
            if (sceneInstance == null) throw new ArgumentNullException("sceneInstance");
            if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(sceneInstance))) return Patch(sceneInstance);
            if (!sceneInstance.scene.IsValid() || !sceneInstance.scene.isLoaded) throw new InvalidOperationException("Drag an avatar from an open scene, or drag a Prefab asset from the Project window.");
            var tr = sceneInstance.transform;
            Transform parent = tr.parent; int sibling = tr.GetSiblingIndex();
            Vector3 localPos = tr.localPosition; Quaternion localRot = tr.localRotation; Vector3 localScale = tr.localScale;
            string originalName = sceneInstance.name; bool wasActive = sceneInstance.activeSelf;
            string safe = MakeSafeFileName(originalName);
            string outDir = "Assets/39milli/VRNFT_Patcher/Patched";
            Directory.CreateDirectory(outDir); AssetDatabase.Refresh();
            string snapshotPath = outDir + "/" + safe + "_VRNFT_SceneSnapshot.prefab";
            int removedMissing = 0;
            foreach (var t in sceneInstance.GetComponentsInChildren<Transform>(true)) removedMissing += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (removedMissing > 0) Debug.LogWarning("VRNFT_Patcher removed " + removedMissing + " missing-script component(s) from the scene avatar before snapshotting " + safe + ".");
            var snapshot = PrefabUtility.SaveAsPrefabAsset(sceneInstance, snapshotPath);
            if (snapshot == null) throw new InvalidOperationException("Could not snapshot the scene avatar. Ensure it is not a missing prefab and is saved in an open scene.");
            PatchResult result;
            try { result = PatchCore(snapshot, safe); }
            finally { AssetDatabase.DeleteAsset(snapshotPath); }
            var patchedAsset = AssetDatabase.LoadAssetAtPath<GameObject>(result.PrefabPath);
            var replacement = (GameObject)PrefabUtility.InstantiatePrefab(patchedAsset, parent);
            if (replacement == null) throw new InvalidOperationException("Patched prefab was created but could not be instantiated into the scene.");
            replacement.transform.SetSiblingIndex(sibling);
            replacement.transform.localPosition = localPos; replacement.transform.localRotation = localRot; replacement.transform.localScale = localScale;
            replacement.name = originalName;
            replacement.SetActive(wasActive);
            Undo.RegisterCreatedObjectUndo(replacement, "VRNFT_Patcher Replace Scene Avatar");
            Undo.DestroyObjectImmediate(sceneInstance);
            EditorSceneManager.MarkSceneDirty(replacement.scene);
            result.SceneInstance = replacement;
            result.Summary += "\nScene instance replaced in place; its existing components and children were captured in the snapshot and preserved.";
            return result;
        }

        private static string MakeSafeFileName(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in string.IsNullOrEmpty(name) ? "Avatar" : name)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' ? c : '_');
            return sb.Length == 0 ? "Avatar" : sb.ToString();
        }

        private PatchResult PatchCore(GameObject prefab, string nameOverride)
        {
            var res = new PatchResult();
            string sourcePath = AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(sourcePath) || !sourcePath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Drag a Prefab asset from the Project window.");
            var root = PrefabUtility.LoadPrefabContents(sourcePath);
            try
            {
                var desc = root.GetComponentInChildren<VRCAvatarDescriptor>(true);
                var so = new SerializedObject(desc);
                if (so.FindProperty("enableFaceTracking") == null) throw new InvalidOperationException("VRChat SDK Avatars 3.10.6+ is required for native Face Tracking.");
                var body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh != null).OrderByDescending(s => s.sharedMesh.blendShapeCount).First();
                if (!body.name.Equals("Body", StringComparison.OrdinalIgnoreCase) && body.sharedMesh.blendShapeCount < 30) throw new InvalidOperationException("No suitable facial blendshape mesh was found.");
                var baseMesh = body.sharedMesh;
                string safe = string.IsNullOrEmpty(nameOverride) ? Path.GetFileNameWithoutExtension(sourcePath) : nameOverride;
                string outDir = "Assets/39milli/VRNFT_Patcher/Patched";
                Directory.CreateDirectory(outDir); AssetDatabase.Refresh();
                string meshPath = outDir + "/" + safe + "_NativeFT_Mesh.asset";
                string prefabPath = outDir + "/" + safe + "_NativeFT.prefab";
                var mesh = UnityEngine.Object.Instantiate(baseMesh);
                mesh.name = baseMesh.name + "_NativeFT";
                const string noopName = "NativeFT_NoOp";
                mesh.AddBlendShapeFrame(noopName, 100f, new Vector3[mesh.vertexCount], new Vector3[mesh.vertexCount], new Vector3[mesh.vertexCount]);
                var oldShapes = Enumerable.Range(0, baseMesh.blendShapeCount).Select(baseMesh.GetBlendShapeName).ToArray();
                var allShapes = oldShapes.Concat(new[]{noopName}).ToArray();
                if (File.Exists(meshPath)) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);
                body.sharedMesh = mesh;
                var profiles = FaceTrackingProfiles.All;
                IFaceTrackingShapeProfile profile = profiles.FirstOrDefault(p => !(p is NameHeuristicProfile) && p.CanHandle(safe, oldShapes));
                if (profile == null)
                {
                    // Renamed scene avatars do not necessarily contain the profile's name token.
                    // Match by the model's shape vocabulary instead.
                    var shapeSet = new HashSet<string>(oldShapes);
                    JsonFileShapeProfile best = null; int bestScore = 0;
                    foreach (var candidate in profiles.OfType<JsonFileShapeProfile>())
                    {
                        int score = candidate.Mappings.Values.Where(v => !string.IsNullOrEmpty(v) && shapeSet.Contains(v)).Distinct().Count();
                        if (score > bestScore) { bestScore = score; best = candidate; }
                    }
                    profile = bestScore >= 5 ? (IFaceTrackingShapeProfile)best : new NameHeuristicProfile();
                }
                if (profile == null) profile = new NameHeuristicProfile();
                int keyCount = (int)VRCAvatarDescriptor.FaceTrackingKey.Max;
                var names = new string[keyCount]; var mults = new float[keyCount];
                for (int i = 0; i < keyCount; i++)
                {
                    var choice = profile.Choose(((VRCAvatarDescriptor.FaceTrackingKey)i).ToString(), oldShapes);
                    if (string.IsNullOrEmpty(choice) || Array.IndexOf(allShapes, choice) < 0) { choice = noopName; res.NoOpMapped++; res.Missing.Add(((VRCAvatarDescriptor.FaceTrackingKey)i).ToString()); }
                    else res.DirectlyMapped++;
                    names[i] = choice;
                    float amplitude = TrackingLimits.For((VRCAvatarDescriptor.FaceTrackingKey)i);
                    if (profile is JsonFileShapeProfile amplitudeProfile) { float overrideAmplitude; if (amplitudeProfile.Amplitude.TryGetValue(((VRCAvatarDescriptor.FaceTrackingKey)i).ToString(), out overrideAmplitude)) amplitude = overrideAmplitude; }
                    mults[i] = amplitude;
                }
                if (profile is JsonFileShapeProfile recipeProfile && recipeProfile.Recipes.Count > 0)
                {
                    foreach (var rp in recipeProfile.Recipes)
                    {
                        int ki;
                        try { ki = (int)Enum.Parse(typeof(VRCAvatarDescriptor.FaceTrackingKey), rp.Key); } catch { continue; }
                        if (ki >= 0 && ki < names.Length) names[ki] = JsonFileShapeProfile.BuildCompositeShape(mesh, baseMesh, rp.Key, rp.Value);
                    }
                }
                res.KeyCount = keyCount;
                so.FindProperty("enableFaceTracking").boolValue = true;
                so.FindProperty("useAllTrackingKeys").boolValue = true;
                so.FindProperty("enableEyeLook").boolValue = true;
                so.FindProperty("customEyeLookSettings.eyeGazeMode").intValue = (int)VRCAvatarDescriptor.CustomEyeLookSettings.EyeGazeMode.FaceTracking;
                so.FindProperty("customEyeLookSettings.eyelidType").intValue = (int)VRCAvatarDescriptor.EyelidType.FaceTracking;
                var meshes = so.FindProperty("faceTrackingMeshes");
                meshes.arraySize = 1; meshes.GetArrayElementAtIndex(0).objectReferenceValue = body;
                // Three mapping sets so the Eye / Mouth switches can gate them independently.
                var sets = so.FindProperty("faceTrackingBlendshapesSetList");
                string[] setNames = { TrackingToggleBuilder.EyeRSetName, TrackingToggleBuilder.EyeLSetName, TrackingToggleBuilder.MouthSetName };
                sets.arraySize = setNames.Length;
                for (int si = 0; si < setNames.Length; si++)
                {
                    var st = sets.GetArrayElementAtIndex(si);
                    st.FindPropertyRelative("setName").stringValue = setNames[si];
                    st.FindPropertyRelative("setWeight").floatValue = 1f;
                    var ns = st.FindPropertyRelative("faceTrackingBlendshapeNames"); ns.arraySize = names.Length;
                    var ms = st.FindPropertyRelative("faceTrackingBlendshapeMultipliers"); ms.arraySize = names.Length;
                    for (int i = 0; i < names.Length; i++) { ns.GetArrayElementAtIndex(i).stringValue = ""; ms.GetArrayElementAtIndex(i).floatValue = 0f; }
                }
                for (int i = 0; i < names.Length; i++)
                {
                    string keyName = ((VRCAvatarDescriptor.FaceTrackingKey)i).ToString();
                    int si = i < 18 ? (keyName.EndsWith("Right") ? 0 : 1) : 2;
                    var st = sets.GetArrayElementAtIndex(si);
                    st.FindPropertyRelative("faceTrackingBlendshapeNames").GetArrayElementAtIndex(i).stringValue = names[i];
                    st.FindPropertyRelative("faceTrackingBlendshapeMultipliers").GetArrayElementAtIndex(i).floatValue = mults[i];
                }
                string iconSet = profile is JsonFileShapeProfile jsonProfile ? jsonProfile.IconSet : null;
                TrackingToggleBuilder.Install(desc, so, safe, outDir, iconSet);
                so.ApplyModifiedPropertiesWithoutUndo();
                int removedMissing = 0;
                foreach (var tr in root.GetComponentsInChildren<Transform>(true)) removedMissing += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
                if (removedMissing > 0) Debug.LogWarning("VRNFT_Patcher removed " + removedMissing + " missing-script component(s) from the patched copy of " + safe + ".");
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                res.Success = true; res.PrefabPath = prefabPath; res.MeshPath = meshPath;
                res.Summary = "Patched " + safe + ": " + (keyCount - res.NoOpMapped) + "/" + keyCount + " direct shape mappings, " + res.NoOpMapped + " no-op. Output: " + prefabPath;
                Directory.CreateDirectory(outDir);
                File.WriteAllText(outDir + "/" + safe + "_NativeFT_Report.txt", res.Summary + "\nNo-op keys: " + string.Join(", ", res.Missing), new UTF8Encoding(false));
                return res;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    public class VRNFT_PatcherWindow : EditorWindow
    {
        GameObject target;
        private static string L(string zh, string ja, string en) { return VrntfUiLanguage.T(zh, ja, en); }
        [MenuItem("39milli/VRNFT_Patcher/Patch Avatar...")]
        public static void Open() { GetWindow<VRNFT_PatcherWindow>("VRNFT_Patcher"); }
        void OnGUI()
        {
            VrntfUiLanguage.DrawToolbar();
            EditorGUILayout.LabelField(L("VRNFT_Patcher — Patch Avatar", "VRNFT_Patcher — Avatar Patch", "VRNFT_Patcher — Patch Avatar"), EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(L("将 Project 窗口中的 Avatar Prefab 资产或当前场景 Hierarchy 中的 Avatar 实例拖入，然后点击 Patch。\nPrefab 资产：不会修改原 Prefab，补丁副本保存到 Assets/39milli/VRNFT_Patcher/Patched/。\n场景实例：会先快照，生成补丁 Prefab，并在保持父物体、同级顺序、局部 Transform、组件与子物体的情况下原地替换。请保存场景。\nAdapter 会根据拖入对象自动选择。高级扩展：实现 IFaceTrackingAdapter / ISceneFaceTrackingAdapter 或添加 JSON Profile。", "Project ウィンドウの Avatar Prefab アセット、または開いているシーンの Hierarchy にある Avatar インスタンスをドラッグしてから Patch をクリックします。\nPrefab アセット：元の Prefab は変更せず、パッチ済みコピーを Assets/39milli/VRNFT_Patcher/Patched/ に保存します。\nシーンインスタンス：まずスナップショットを作成してパッチ済み Prefab を生成し、親・兄弟順・ローカル Transform・既存コンポーネント・子オブジェクトを保持したままその場で置換します。シーンを保存してください。\nAdapter はドロップしたアバターから自動選択されます。拡張：IFaceTrackingAdapter / ISceneFaceTrackingAdapter を実装するか、JSON Profile を追加してください。", "Drag an avatar Prefab asset from the Project window, or an avatar instance from the open scene, then click Patch.\nProject asset: the source prefab is not modified; a patched copy is saved under Assets/39milli/VRNFT_Patcher/Patched/.\nScene instance: the patched prefab is created and the scene instance is replaced in place, preserving its existing components and children. Save the scene.\nThe adapter is selected automatically for the dropped avatar. Advanced extensions: implement IFaceTrackingAdapter / ISceneFaceTrackingAdapter or add a JSON Profile."), MessageType.Info);
            target = (GameObject)EditorGUILayout.ObjectField(L("Avatar（Prefab 或场景对象）", "Avatar（Prefab またはシーンオブジェクト）", "Avatar (Prefab or Scene Object)"), target, typeof(GameObject), true);
            if (target == null) { EditorGUILayout.HelpBox(L("等待拖入 Avatar 的 Prefab 资产或场景实例...", "Avatar の Prefab アセットまたはシーンインスタンスをドラッグしてください...", "Waiting for an avatar Prefab asset or scene instance..."), MessageType.None); return; }
            string path = AssetDatabase.GetAssetPath(target);
            bool isPrefabAsset = !string.IsNullOrEmpty(path) && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
            bool isSceneInstance = !isPrefabAsset && target.scene.IsValid() && target.scene.isLoaded;
            var adapter = FaceTrackingAdapters.Resolve(target);
            if (adapter == null) { EditorGUILayout.HelpBox(L("没有适用于该对象的 Adapter。", "このオブジェクトに一致する Adapter がありません。", "No matching adapter for this object."), MessageType.Warning); return; }
            EditorGUILayout.LabelField(L("支持", "サポート", "Support"), adapter.DisplayName);
            bool sceneAdapter = adapter is ISceneFaceTrackingAdapter;
            string sourceText = isPrefabAsset ? path : (isSceneInstance ? L("场景实例: ", "シーンインスタンス: ", "Scene instance: ") + target.name + L("（将原地替换）", "（その場で置換されます）", " (will be replaced in place)") : L("（不支持的对象）", "（未対応のオブジェクト）", "(unsupported object)"));
            EditorGUILayout.LabelField(L("来源", "ソース", "Source"), sourceText);
            bool can = adapter.CanPatch(target) && (isPrefabAsset || (isSceneInstance && sceneAdapter));
            EditorGUILayout.HelpBox(can ? (isSceneInstance ? L("将捕获此场景 Avatar（包括已添加的组件和子物体），生成补丁 Prefab，并原地替换该实例。", "このシーン Avatar（追加済みコンポーネントと子オブジェクトを含む）をキャプチャし、パッチ済み Prefab を生成して、このインスタンスをその場で置換します。", "Patch will capture this scene avatar (including added components and children), create a patched prefab, and replace this instance in place.") : L("此 Prefab 资产可进行 Patch；原 Prefab 不会被修改。", "この Prefab アセットはパッチ可能です。元の Prefab は変更されません。", "This prefab asset can be patched; the original prefab is left unchanged.")) : L("请选择受支持的 Prefab 资产，或选择实现了 ISceneFaceTrackingAdapter 的 Adapter 对应的场景 Avatar。", "対応 Prefab アセット、または ISceneFaceTrackingAdapter を実装する Adapter でサポートされるシーン Avatar を選択してください。", "Select a supported Prefab asset, or a scene avatar for an adapter that implements ISceneFaceTrackingAdapter."), can ? MessageType.Info : MessageType.Warning);
            using (new EditorGUI.DisabledScope(!can))
                if (GUILayout.Button(L("执行 Patch", "Patch 実行", "Patch"), GUILayout.Height(32)))
                {
                    try
                    {
                        var result = isSceneInstance ? ((ISceneFaceTrackingAdapter)adapter).PatchScene(target) : adapter.Patch(target);
                        EditorUtility.DisplayDialog("VRNFT_Patcher", result.Summary + "\n\nReport: " + Path.GetDirectoryName(result.PrefabPath) + "/" + Path.GetFileNameWithoutExtension(result.PrefabPath) + "_Report.txt", "OK");
                        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(result.PrefabPath));
                        if (isSceneInstance)
                        {
                            Selection.activeGameObject = result.SceneInstance;
                            target = null;
                        }
                    }
                    catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("VRNFT_Patcher", L("Patch 失败:\n", "Patch に失敗しました:\n", "Patch failed:\n") + ex.Message, "OK"); }
                }
        }
    }
}
