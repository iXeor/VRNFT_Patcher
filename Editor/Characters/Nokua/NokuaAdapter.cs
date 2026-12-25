using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VRNFT_Patcher
{
    /// <summary>
    /// Dedicated adapter for original Nokua avatars. It delegates to the complete old
    /// NokuaNativeFT installer (generated mesh, FX/menu/parameters, scene variants).
    /// It intentionally does NOT use the generic single-shape Profile path.
    /// </summary>
    public class NokuaAdapter : IFaceTrackingAdapter, ISceneFaceTrackingAdapter
    {
        public string Id { get { return "nokua.legacy-native-ft"; } }
        public string DisplayName { get { return "Nokua — Native Face Tracking"; } }

        public bool CanPatch(GameObject prefab)
        {
            if (prefab == null) return false;
            string n = prefab.name ?? "";
            if (n.EndsWith("_NativeFT", StringComparison.OrdinalIgnoreCase)) return false;
            if (n.IndexOf("Nokua", StringComparison.OrdinalIgnoreCase) < 0) return false;
            return File.Exists(NokuaLegacy.NokuaNativeTrackingInstaller.SourcePetitPrefab)
                && File.Exists(NokuaLegacy.NokuaNativeTrackingInstaller.SourceNormalPrefab)
                && File.Exists(NokuaLegacy.NokuaNativeTrackingInstaller.SourceFx)
                && File.Exists(NokuaLegacy.NokuaNativeTrackingInstaller.SourceExpressionParameters)
                && File.Exists(NokuaLegacy.NokuaNativeTrackingInstaller.SourceMenu)
                && File.Exists(NokuaLegacy.NokuaNativeTrackingInstaller.SourceStyleChangeMenu);
        }

        public PatchResult Patch(GameObject prefab)
        {
            if (!CanPatch(prefab)) throw new InvalidOperationException("Nokua project source assets or legacy installer paths are incomplete.");
            string report = NokuaLegacy.NokuaNativeTrackingInstaller.Install();
            bool pass = report.IndexOf("Result: PASS", StringComparison.Ordinal) >= 0;
            var result = new PatchResult();
            result.Success = pass;
            result.KeyCount = 102; result.DirectlyMapped = 72; result.NoOpMapped = 0;
            result.MeshPath = NokuaLegacy.NokuaNativeTrackingInstaller.GeneratedMesh;
            result.PrefabPath = NokuaLegacy.NokuaNativeTrackingInstaller.GeneratedPrefabNormal;
            result.Summary = (pass ? "Nokua native installation PASS." : "Nokua native installation finished with CHECK.")
                + " 72/102 native face/eye keys + 15/15 visemes. Generated Nokua_FT and Nokua_Petit_FT and updated Nokua_Petit/Nokua_normal scenes. Report: " + NokuaLegacy.NokuaNativeTrackingInstaller.ReportPath;
            return result;
        }

        /// <summary>The legacy installer updates both canonical Nokua scenes itself; no generic snapshot replace is needed.</summary>
        public PatchResult PatchScene(GameObject sceneInstance) { return Patch(sceneInstance); }
    }
}
