using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

namespace Salmeun.VFX
{
    public sealed class VFXValueContainer : MonoBehaviour
    {
        [SerializeReference] public VFXValueInfo[] propertyValues = Array.Empty<VFXValueInfo>();
        private Dictionary<string, VFXValueInfo> _propertyValueDictionary = new(StringComparer.Ordinal);
        private VFXValueInfo[] _indexedValues;
        private bool _indexValid;
        private VisualEffect _boundEffect;
        private VisualEffectAsset _boundGraph;
        public VisualEffect BoundEffect => _boundEffect;

        public bool MatchesTarget(VisualEffect target) =>
            target != null && (_boundEffect == null || _boundEffect == target);

        public bool TryBindTarget(VisualEffect target)
        {
            if (!MatchesTarget(target)) return false;
            if (_boundEffect == target && _boundGraph != target.visualEffectAsset) return false;
            return TryBindBaseline(target);
        }

        internal bool TryBindBaseline(VisualEffect target)
        {
            if (!MatchesTarget(target)) return false;
            _boundEffect = target;
            _boundGraph = target.visualEffectAsset;
            return true;
        }

        private void OnEnable() => RebuildIndex();

        private void OnValidate()
        {
            // Inspector edits (including Undo) may keep the same array
            // instance while changing a serialized property name.
            _indexedValues = null;
            _indexValid = false;
        }

        // Rebuild explicitly after in-place authoring edits; replacing the
        // public legacy array is detected automatically at lookup.
        public bool RebuildIndex()
        {
            _indexedValues = propertyValues;
            _indexValid = TryBuildIndex(propertyValues, out _propertyValueDictionary);
            return _indexValid;
        }

        internal bool ReplaceProperties(VFXValueInfo[] values)
        {
            if (!TryBuildIndex(values, out var index)) return false;
            propertyValues = _indexedValues = values;
            _propertyValueDictionary = index;
            _indexValid = true;
            return true;
        }

        private static bool TryBuildIndex(VFXValueInfo[] values, out Dictionary<string, VFXValueInfo> index)
        {
            index = new Dictionary<string, VFXValueInfo>(StringComparer.Ordinal);
            foreach (var value in values ?? Array.Empty<VFXValueInfo>())
            {
                if (value == null) { index.Clear(); return false; }
                var name = value.PropertyName;
                if (string.IsNullOrWhiteSpace(name) ||
                    (value is not VFXStringInfo && value.GetExposedPropertyID() == null) ||
                    !index.TryAdd(name, value))
                {
                    index.Clear();
                    return false;
                }
            }
            return true;
        }

        internal bool TryGetBinding(string name, out VFXValueInfo value)
        {
            value = null;
            if (!ReferenceEquals(_indexedValues, propertyValues)) RebuildIndex();
            return _indexValid && !string.IsNullOrWhiteSpace(name) &&
                _propertyValueDictionary.TryGetValue(name, out value);
        }

        private void OnDisable()
        {
            _indexedValues = null;
            _indexValid = false;
            _propertyValueDictionary.Clear();
        }

        public bool TryGetString(string exposedProperty, out VFXStringInfo value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetFloat(string exposedProperty, out VFXFloatInfo value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetInt(string exposedProperty, out VFXIntInfo value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetVector2(string exposedProperty, out VFXVector2Info value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetVector3(string exposedProperty, out VFXVector3Info value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetCurve(string exposedProperty, out VFXCurveInfo value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetBool(string exposedProperty, out VFXBoolInfo value)
            => TryGetCast(exposedProperty, out value);
        public bool TryGetGradient(string exposedProperty, out VFXGradientInfo value)
            => TryGetCast(exposedProperty, out value);

        private bool TryGetCast<T>(string exposedProperty, out T value) where T : VFXValueInfo
        {
            if (TryGetBinding(exposedProperty, out var property) && property is T typed)
            {
                value = typed;
                return true;
            }
            value = null;
            return false;
        }
    }
}
