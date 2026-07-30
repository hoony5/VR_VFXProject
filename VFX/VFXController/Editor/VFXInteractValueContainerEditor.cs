using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.VFX.Utility;

namespace Salmeun.VFX.Editor
{
    [CustomEditor(typeof(VFXInteractValueContainer))]
    public sealed class VFXInteractValueContainerEditor : UnityEditor.Editor
    {
        private VFXInteractValueContainer _container;

        private readonly List<VFXExposedProperty> _exposedProperties = new();
        private string[] _exposedPropertyNames = Array.Empty<string>();
        private Type[] _exposedPropertyTypes = Array.Empty<Type>();

        private int _selectVFXPropertyIndex;
        private string _selectVFXPropertyName;
        private Type _selectVFXPropertyType;

        private SerializedProperty _vfxProperty;
        private SerializedProperty _interactItemsProperty;
        private SerializedProperty _vfxProgressScenarioProperty;
        private SerializedProperty _scenarioKeyProperty;

        private static readonly GUIContent VfxContent = new("VFX");
        private static readonly GUIContent ProgressScenarioContent = new("Progress Scenario");
        private static readonly GUIContent ScenarioKeyContent = new("Key for Add Scenario Item");
        private static readonly GUIContent InteractItemsContent = new("Interactable Items");
        private static readonly GUIContent WantedVFXProperty = new("Selecting VFX Property is added to Array : interactItems");

        private void OnEnable()
        {
            _container = (VFXInteractValueContainer)target;
            _vfxProperty = serializedObject.FindProperty("vfx");
            _interactItemsProperty = serializedObject.FindProperty("interactItems");
            _vfxProgressScenarioProperty = serializedObject.FindProperty("vfxProgressScenario");
            _scenarioKeyProperty = serializedObject.FindProperty("scenarioKey");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space(10);
            if (_vfxProperty is not null)
                EditorGUILayout.PropertyField(_vfxProperty, VfxContent);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("For Add VFX Interaction Item Area");

            if (GUILayout.Button("Get Exposed Properties"))
                _container.loadSuccess = GetExposedPropertiesInfo();

            if (_container.loadSuccess)
            {
                if (_exposedPropertyNames.Length == 0)
                    _ = GetExposedPropertiesInfo();

                DrawVFXValueContainer();
                EditorGUILayout.Space(10);
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.PropertyField(_interactItemsProperty, InteractItemsContent);

            var horizontalLine = EditorGUILayout.BeginVertical();
            EditorGUI.DrawRect(new Rect(horizontalLine.x, horizontalLine.y, horizontalLine.width, 2), Color.green);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("For Add Progress Scenario Item Area");

            if (_vfxProgressScenarioProperty is not null)
                EditorGUILayout.PropertyField(_vfxProgressScenarioProperty, ProgressScenarioContent);

            EditorGUILayout.Space(10);

            if (_scenarioKeyProperty is not null)
                EditorGUILayout.PropertyField(_scenarioKeyProperty, ScenarioKeyContent);

            EditorGUILayout.Space(10);
            AddScenarioProperty();

            serializedObject.ApplyModifiedProperties();
        }

        private bool GetExposedPropertiesInfo()
        {
            if (_container.vfx is null)
            {
                Debug.Log("There is no VFX");
                return false;
            }

            _container.vfx.visualEffectAsset.GetExposedProperties(_exposedProperties);

            if (_exposedProperties.Count is 0)
            {
                Debug.Log("There is no Exposed Properties.");
                return false;
            }

            _exposedPropertyNames = new string[_exposedProperties.Count];
            _exposedPropertyTypes = new Type[_exposedProperties.Count];

            for (var i = 0; i < _exposedProperties.Count; i++)
            {
                var current = _exposedProperties[i];
                _exposedPropertyNames[i] = current.name;
                _exposedPropertyTypes[i] = current.type;
            }

            return true;
        }

        private void DrawVFXValueContainer()
        {
            EditorGUILayout.Space(10);
            _selectVFXPropertyIndex = EditorGUILayout.Popup(WantedVFXProperty, _selectVFXPropertyIndex,
                _exposedPropertyNames);

            if (_exposedPropertyNames.Length <= _selectVFXPropertyIndex) return;
            if (_exposedPropertyTypes.Length <= _selectVFXPropertyIndex) return;

            _selectVFXPropertyName = _exposedPropertyNames?[_selectVFXPropertyIndex];
            _selectVFXPropertyType = _exposedPropertyTypes?[_selectVFXPropertyIndex];

            EditorGUILayout.BeginHorizontal();
            AddInteractionProperty();
            EditorGUILayout.Space(10);

            if (GUILayout.Button("Remove Interaction All Values"))
                _container.interactItems.Clear();

            EditorGUILayout.EndHorizontal();
        }

        private VFXInteractValue CreateInteractValue()
        {
            ExposedProperty exposedProperty = _selectVFXPropertyName;
            var interactValue = new VFXInteractValue { displayName = _selectVFXPropertyName };

            if (_selectVFXPropertyType == typeof(int))
            {
                interactValue.vfxValue = new VFXInt(exposedProperty, 0);
                interactValue.propertyType = VFXPropertyType.Int;
            }
            else if (_selectVFXPropertyType == typeof(float))
            {
                interactValue.vfxValue = new VFXFloat(exposedProperty, 0);
                interactValue.propertyType = VFXPropertyType.Float;
            }
            else if (_selectVFXPropertyType == typeof(AnimationCurve))
            {
                interactValue.vfxValue = new VFXCurve(exposedProperty, null);
                interactValue.propertyType = VFXPropertyType.Curve;
            }
            else if (_selectVFXPropertyType == typeof(Vector2))
            {
                interactValue.vfxValue = new VFXVector2(exposedProperty, Vector2.zero);
                interactValue.propertyType = VFXPropertyType.Vector2;
            }
            else if (_selectVFXPropertyType == typeof(Vector3))
            {
                interactValue.vfxValue = new VFXVector3(exposedProperty, Vector3.zero);
                interactValue.propertyType = VFXPropertyType.Vector3;
            }
            else if (_selectVFXPropertyType == typeof(bool))
            {
                interactValue.vfxValue = new VFXBool(exposedProperty, false);
                interactValue.propertyType = VFXPropertyType.Bool;
            }
            else if (_selectVFXPropertyType == typeof(Gradient))
            {
                interactValue.vfxValue = new VFXGradient(exposedProperty, null);
                interactValue.propertyType = VFXPropertyType.Gradient;
            }

            return interactValue;
        }

        private void AddInteractionProperty()
        {
            if (!GUILayout.Button("Add VFX Property")) return;

            var interactValue = CreateInteractValue();

            if (_container.interactItems.Contains(interactValue))
                _container.interactItems.Remove(interactValue);

            _container.interactItems.Add(interactValue);
        }

        private void AddScenarioProperty()
        {
            if (!GUILayout.Button("Add Scenario Property")) return;
            if (_vfxProgressScenarioProperty is null || !_vfxProgressScenarioProperty.objectReferenceValue) return;

            var interactValue = CreateInteractValue();
            var scenario = (VFXProgressScenario)_vfxProgressScenarioProperty.objectReferenceValue;
            var item = scenario.progressItems.Find(i => i.index == _container.scenarioKey);

            if (item is null)
            {
                scenario.progressItems.Add(new VFXProgressItem
                {
                    index = _container.scenarioKey,
                    interactValues = new List<VFXInteractValue> { interactValue }
                });
                return;
            }

            var list = item.interactValues;
            if (list is not null && list.Contains(interactValue))
                list.Remove(interactValue);

            list?.Add(interactValue);
        }
    }
}
