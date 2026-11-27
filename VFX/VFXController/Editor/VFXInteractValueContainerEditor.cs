using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

namespace Salmeun.VFX.Editor
{
    [CustomEditor(typeof(VFXInteractValueContainer))]
    public sealed class VFXInteractValueContainerEditor : UnityEditor.Editor
    {
        private readonly List<VFXExposedProperty> _exposed = new();
        private readonly List<VFXExposedProperty> _supported = new();
        private string[] _labels = Array.Empty<string>();
        private VisualEffectAsset _graph;
        private int _selected;
        private string _message;
        private SerializedProperty _effect, _items, _scenario, _key;

        private void OnEnable()
        {
            _effect = serializedObject.FindProperty("vfx");
            _items = serializedObject.FindProperty("interactItems");
            _scenario = serializedObject.FindProperty("vfxProgressScenario");
            _key = serializedObject.FindProperty("scenarioKey");
            Undo.undoRedoPerformed += OnUndo;
        }

        private void OnDisable() => Undo.undoRedoPerformed -= OnUndo;

        private void OnUndo()
        {
            _message = null;
            RefreshGraph();
            Repaint();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(_effect);
            EditorGUILayout.PropertyField(_items, true);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_scenario);
            EditorGUILayout.PropertyField(_key);
            // Apply pending fields first; actions must read the displayed graph,
            // scenario and key, not their previous serialized values.
            serializedObject.ApplyModifiedProperties();
            var container = (VFXInteractValueContainer)target;
            var graph = container.vfx != null ? container.vfx.visualEffectAsset : null;
            if (_graph != graph) RefreshGraph();
            if (GUILayout.Button("Refresh exposed properties")) RefreshGraph();
            if (_graph == null) EditorGUILayout.HelpBox("Assign a VisualEffect with a graph.", MessageType.Info);
            else if (_supported.Count == 0) EditorGUILayout.HelpBox("No supported exposed properties.", MessageType.Info);
            if (_exposed.Count != _supported.Count)
                EditorGUILayout.HelpBox($"{_exposed.Count - _supported.Count} unsupported or ambiguous graph properties are excluded.", MessageType.Info);

            if (_supported.Count > 0)
                _selected = EditorGUILayout.Popup("Graph property", Mathf.Clamp(_selected, 0, _supported.Count - 1), _labels);

            using (new EditorGUI.DisabledScope(Application.isPlaying || _supported.Count == 0))
            {
                if (GUILayout.Button("Add interaction binding")) AddInteraction(container);
                using (new EditorGUI.DisabledScope(_scenario.objectReferenceValue == null))
                    if (GUILayout.Button("Add scenario binding")) AddScenario(container);
            }
            using (new EditorGUI.DisabledScope(Application.isPlaying || container.interactItems == null || container.interactItems.Count == 0))
                if (GUILayout.Button("Remove all interaction bindings") &&
                    EditorUtility.DisplayDialog("Remove bindings", "Remove all interaction bindings from this component? Undo is available.", "Remove", "Cancel"))
                {
                    Undo.RecordObject(container, "Remove VFX interaction bindings");
                    container.interactItems.Clear();
                    Save(container);
                    _message = null;
                }
            if (!string.IsNullOrEmpty(_message)) EditorGUILayout.HelpBox(_message, MessageType.Warning);
        }

        private void RefreshGraph()
        {
            var container = target as VFXInteractValueContainer;
            var selectedName = _selected >= 0 && _selected < _supported.Count ? _supported[_selected].name : null;
            _graph = container != null && container.vfx != null ? container.vfx.visualEffectAsset : null;
            _exposed.Clear();
            _supported.Clear();
            _selected = 0;
            _message = null;
            if (_graph != null)
            {
                _graph.GetExposedProperties(_exposed);
                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var property in _exposed)
                    if (!string.IsNullOrWhiteSpace(property.name))
                        counts[property.name] = counts.TryGetValue(property.name, out var count) ? count + 1 : 1;
                foreach (var property in _exposed)
                    if (!string.IsNullOrWhiteSpace(property.name) && counts[property.name] == 1 &&
                        VFXPropertySchema.KindOf(property.type) != VFXPropertyType.None)
                        _supported.Add(property);
                _supported.Sort((a, b) => StringComparer.Ordinal.Compare(a.name, b.name));
            }
            _labels = new string[_supported.Count];
            for (var i = 0; i < _supported.Count; i++)
            {
                var property = _supported[i];
                _labels[i] = $"{property.name} ({property.type.Name})";
                if (property.name == selectedName) _selected = i;
            }
        }

        private VFXInteractValue SelectedValue(VFXInteractValueContainer container)
        {
            // Graph may have been edited in place since the previous GUI call.
            var name = _selected >= 0 && _selected < _supported.Count ? _supported[_selected].name : null;
            var type = _selected >= 0 && _selected < _supported.Count ? _supported[_selected].type : null;
            RefreshGraph();
            if (container.vfx == null || name == null || type == null) return null;
            foreach (var property in _supported)
                if (property.name == name && property.type == type)
                    return VFXPropertySchema.CreateInteraction(name, type);
            return null;
        }

        private void AddInteraction(VFXInteractValueContainer container)
        {
            var value = SelectedValue(container);
            Undo.RecordObject(container, "Add VFX interaction binding");
            if (!VFXPropertySchema.TryAppendInteraction(container.interactItems, value, out _message)) return;
            Save(container);
        }

        private void AddScenario(VFXInteractValueContainer container)
        {
            var scenario = _scenario.objectReferenceValue as VFXProgressScenario;
            if (scenario == null || string.IsNullOrWhiteSpace(container.scenarioKey) ||
                scenario.progressItems == null)
            {
                _message = "Assign a scenario and a nonempty item key.";
                return;
            }
            if (scenario.vfxTraits == null || scenario.vfxTraits.localVFX != container.vfx)
            {
                _message = "Scenario must target the selected VisualEffect.";
                return;
            }
            var value = SelectedValue(container);
            if (value == null) { _message = "Selected property is no longer supported."; return; }
            VFXProgressItem existing = null;
            foreach (var item in scenario.progressItems)
            {
                if (item == null || item.index != container.scenarioKey) continue;
                if (existing != null) { _message = "Resolve duplicate scenario keys first."; return; }
                existing = item;
            }
            Undo.RecordObject(scenario, "Add VFX scenario binding");
            if (existing == null)
            {
                var item = new VFXProgressItem { index = container.scenarioKey };
                if (!VFXPropertySchema.TryAppendInteraction(item.interactValues, value, out _message)) return;
                scenario.progressItems.Add(item);
            }
            else if (!VFXPropertySchema.TryAppendInteraction(existing.interactValues, value, out _message)) return;
            Save(scenario);
        }

        private static void Save(UnityEngine.Object component)
        {
            EditorUtility.SetDirty(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
    }
}
