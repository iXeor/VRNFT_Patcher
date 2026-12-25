using UnityEditor;
using UnityEngine;

namespace VRNFT_Patcher
{
    /// <summary>Shared UI language for the VRNFT Editor tools (中文 / 日本語 / English).</summary>
    public static class VrntfUiLanguage
    {
        private const string PrefKey = "VRNFT_Patcher.UiLanguage";
        public static int Current
        {
            get { return EditorPrefs.GetInt(PrefKey, 0); }
            set { EditorPrefs.SetInt(PrefKey, value); }
        }
        public static string T(string zh, string ja, string en)
        {
            return Current == 1 ? ja : (Current == 2 ? en : zh);
        }
        public static void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(new GUIContent(T("语言", "言語", "Language")), GUILayout.Width(64));
            int next = GUILayout.Toolbar(Current, new[] { "中文", "日本語", "English" }, GUILayout.Width(250));
            if (next != Current) { Current = next; GUI.FocusControl(null); }
            EditorGUILayout.EndHorizontal();
        }
    }
}
