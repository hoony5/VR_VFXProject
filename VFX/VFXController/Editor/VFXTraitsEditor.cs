using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

namespace Salmeun.VFX.Editor
{
    [CustomEditor(typeof(VFXTraits), true)]
    public sealed class VFXTraitsEditor : UnityEditor.Editor
    {
        private readonly List<VFXExposedProperty> _exposed = new();
        private string _message;
        private bool _success;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var traits = (VFXTraits)target;
            using (new EditorGUI.DisabledScope(Application.isPlaying ||
                traits.controller == null || traits.localVFX == null || traits.valueInfo == null))
            {
                if (GUILayout.Button("Check graph bindings")) Check(traits, false);
                if (GUILayout.Button("Cache graph bindings (preserve authored values)")) Check(traits, true);
            }
            if (!string.IsNullOrEmpty(_message))
                EditorGUILayout.HelpBox(_message, _success ? MessageType.Info : MessageType.Warning);
        }

        private void Check(VFXTraits traits, bool apply)
        {
            _success = VFXControllerInitializer.TryPlanMigration(traits.localVFX, _exposed,
                traits.valueInfo, out var plan, out _message);
            if (!_success) return;
            var previous = traits.valueInfo.propertyValues?.Length ?? 0;
            _message = $"{previous} authored bindings retained; {plan.Length - previous} new bindings. Unsupported graph types are not imported.";
            if (!apply || plan.Length == previous) return;
            Undo.RecordObject(traits.valueInfo, "Cache VFX graph bindings");
            _success = traits.controller.TryMigrateVFXPropertiesDatas(traits.localVFX, traits.valueInfo, out var reason);
            if (!_success) { _message = reason; return; }
            EditorUtility.SetDirty(traits.valueInfo);
            PrefabUtility.RecordPrefabInstancePropertyModifications(traits.valueInfo);
            _message += " Changes recorded with Undo.";
        }
    }
}
