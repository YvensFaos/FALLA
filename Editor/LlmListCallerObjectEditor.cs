using UnityEditor;
using UnityEngine;

namespace FALLA.Editor
{
    [CustomEditor(typeof(LlmListCallerObject))]
    public class LlmListCallerObjectEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var llmListCallerObject = (LlmListCallerObject)target;

            EditorGUILayout.Space(10);
            if (GUILayout.Button("Reload Model"))
            {
                llmListCallerObject.ReloadModel();
            }
        }
    }
}